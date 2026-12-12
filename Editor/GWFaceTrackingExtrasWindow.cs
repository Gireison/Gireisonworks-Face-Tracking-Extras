using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using static Gireisonworks.FaceTrackingExtras.GWLoc;

namespace Gireisonworks.FaceTrackingExtras
{
    /// <summary>
    /// Editor for the Gireisonworks face tracking extras controller (ears + optional tail, new VRChat face tracking).
    ///
    /// Generated animator – one layer per body part ("GW FT Ears", optionally "GW FT Tail"):
    ///   "Disabled" state (default): dummy clip on a non-existent object, Write Defaults OFF
    ///       → the layer animates nothing, other layers (visemes etc.) keep control.
    ///   "Active" state: one Direct BlendTree, Write Defaults ON:
    ///     1. Smoothing (inertia) per entry via animated animator parameters (AAP):
    ///          S = Σ Curve(source) * weight * strength * (1-k)  +  S * k
    ///     2. Sum of all smoothed values per channel (left ear / right ear / tail), from it
    ///          Norm = 1 / max(1, Sum)   and   Rest = max(0, 1 - Sum)
    ///     3. Weight per entry  W = S * Norm   (bilinear product via nested 1D trees, always full weight)
    ///     4. Pose tree per channel: rest clip (weight Rest) + target clips (weight W).
    ///   The weights of one channel always add up to 1 – required because the clips contain absolute
    ///   positions/rotations that would otherwise accumulate.
    ///   Active ⇄ Disabled: synced enable bool per layer and (optionally) VRChat's eye tracking built-in.
    /// </summary>
    public class GWFaceTrackingExtrasWindow : EditorWindow
    {
        // GUID from "Gireisonworks - Face Trackign Ears.controller.meta" – the .meta is never touched,
        // the controller is only refilled. Prefab references stay intact.
        const string ControllerGuid = "306991dbbb919e14aa23d5412e7b9cfb";
        const string Prefix = "GWFTE/";
        const string OneParam = Prefix + "One";
        const string IdlePhaseParam = Prefix + "TailIdlePhase";
        const string DummyPath = "__GWFTE_Disabled_Dummy__";
        const string SettingsFileName = "GWFTE - Settings.asset";
        const string VersionLabel = "v1.2";
        const float MaxStrength = 2f;
        const int MenuMaxControls = 8;   // VRChat limit per menu page
        // The VRCFury prefab (Full Controller) merges this controller into the FX layer; VRCFury fixes the layer indices.
        const string LayerControlPlayable = "FX";

        enum Channel { Left, Right, Tail }
        enum Role { Rest, Up, Down, In, Out, Left, Right }
        enum Group { Look, Closed, Smile, Surprised, Tail }

        class Def
        {
            public string id; public Channel ch; public Role role; public Group group; public string labelKey;
            public float strength, deadzone, curve;
            public (string param, float weight)[] sources;
            public Def(string id, Channel ch, Role role, Group g, string label, float str, float dz, float c, params (string, float)[] src)
            {
                this.id = id; this.ch = ch; this.role = role; group = g; labelKey = label;
                strength = str; deadzone = dz; curve = c;
                sources = src.Length > 0 ? src : new[] { (id, 1f) };
            }
        }

        // Ear entries = parameters from keynames.txt (all float 0..1). Tail entries combine both eyes.
        static readonly Def[] Defs =
        {
            new Def("EyeLookOutRight",      Channel.Right, Role.Out,  Group.Look,      "lblLookOut",   0.8f, 0.10f, 1.0f),
            new Def("EyeLookInRight",       Channel.Right, Role.In,   Group.Look,      "lblLookIn",    0.8f, 0.10f, 1.0f),
            new Def("EyeLookUpRight",       Channel.Right, Role.Up,   Group.Look,      "lblLookUp",    0.8f, 0.10f, 1.0f),
            new Def("EyeLookDownRight",     Channel.Right, Role.Down, Group.Look,      "lblLookDown",  0.8f, 0.10f, 1.0f),
            new Def("EyeLookOutLeft",       Channel.Left,  Role.Out,  Group.Look,      "lblLookOut",   0.8f, 0.10f, 1.0f),
            new Def("EyeLookInLeft",        Channel.Left,  Role.In,   Group.Look,      "lblLookIn",    0.8f, 0.10f, 1.0f),
            new Def("EyeLookUpLeft",        Channel.Left,  Role.Up,   Group.Look,      "lblLookUp",    0.8f, 0.10f, 1.0f),
            new Def("EyeLookDownLeft",      Channel.Left,  Role.Down, Group.Look,      "lblLookDown",  0.8f, 0.10f, 1.0f),
            new Def("EyeClosedRight",       Channel.Right, Role.Down, Group.Closed,    "lblClosed",    0.5f, 0.30f, 1.5f),
            new Def("EyeClosedLeft",        Channel.Left,  Role.Down, Group.Closed,    "lblClosed",    0.5f, 0.30f, 1.5f),
            new Def("MouthCornerPullRight", Channel.Right, Role.Up,   Group.Smile,     "lblSmile",     0.5f, 0.15f, 1.0f),
            new Def("MouthCornerPullLeft",  Channel.Left,  Role.Up,   Group.Smile,     "lblSmile",     0.5f, 0.15f, 1.0f),
            new Def("EyeWideLeft",          Channel.Left,  Role.Up,   Group.Surprised, "lblSurprised", 1.6f, 0.15f, 0.8f),
            new Def("EyeWideRight",         Channel.Right, Role.Up,   Group.Surprised, "lblSurprised", 1.6f, 0.15f, 0.8f),

            // Tail: gaze of both eyes (avatar's left/right)
            new Def("Tail/Left",  Channel.Tail, Role.Left,  Group.Tail, "lblTailLeft",  0.8f, 0.10f, 1.0f, ("EyeLookOutLeft", 0.5f), ("EyeLookInRight", 0.5f)),
            new Def("Tail/Right", Channel.Tail, Role.Right, Group.Tail, "lblTailRight", 0.8f, 0.10f, 1.0f, ("EyeLookOutRight", 0.5f), ("EyeLookInLeft", 0.5f)),
            new Def("Tail/Up",    Channel.Tail, Role.Up,    Group.Tail, "lblTailUp",    0.8f, 0.10f, 1.0f, ("EyeLookUpLeft", 0.5f), ("EyeLookUpRight", 0.5f)),
            new Def("Tail/Down",  Channel.Tail, Role.Down,  Group.Tail, "lblTailDown",  0.8f, 0.10f, 1.0f, ("EyeLookDownLeft", 0.5f), ("EyeLookDownRight", 0.5f)),
        };

        static IEnumerable<(string param, float weight)> Sources(Def d, GWFaceTrackingExtrasSettings s)
        {
            foreach (var src in d.sources) yield return src;
            if (d.id == "Tail/Up" && s.tailUseSurprised)
            { yield return ("EyeWideLeft", 0.5f); yield return ("EyeWideRight", 0.5f); }
            if (d.id == "Tail/Down" && s.tailUseEyeClosed)
            { yield return ("EyeClosedLeft", 0.5f); yield return ("EyeClosedRight", 0.5f); }
        }

        AnimatorController controller;
        GWFaceTrackingExtrasSettings settings;
        Vector2 scroll;
        readonly Dictionary<string, bool> foldouts = new Dictionary<string, bool>();
        string lastMessage;
        int backupIndex = -1;
        const string BackupFolderName = "GWFTE Backups";
        // Default menu icons (Icons/icon-cat-ears.png, Icons/icon-cat-tail.png), found by GUID first, then by name
        const string EarIconGuid = "936f17357de35bcaa9c06bba89234d8c", EarIconName = "icon-cat-ears";
        const string TailIconGuid = "585d8c41d421e811abc154a085fac636", TailIconName = "icon-cat-tail";
        MessageType lastMessageType;

        [MenuItem("Tools/Gireisonworks/Face Tracking Extras")]
        static void Open() => GetWindow<GWFaceTrackingExtrasWindow>("FT Extras");

        void OnEnable()
        {
            if (controller == null)
            {
                string p = AssetDatabase.GUIDToAssetPath(ControllerGuid);
                if (!string.IsNullOrEmpty(p)) controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(p);
            }
            LoadSettings();
        }

        static bool GroupEnabled(GWFaceTrackingExtrasSettings s, Group g)
        {
            switch (g)
            {
                case Group.Look: return s.useEyeLook;
                case Group.Closed: return s.useEyeClosed;
                case Group.Smile: return s.useSmile;
                case Group.Surprised: return s.useSurprised;
                case Group.Tail: return s.useTail;
            }
            return true;
        }

        static AnimationClip RestClip(GWFaceTrackingExtrasSettings s, Channel ch) =>
            ch == Channel.Left ? s.restLeft : ch == Channel.Right ? s.restRight : s.restTail;

        string ControllerFolder() => Path.GetDirectoryName(AssetDatabase.GetAssetPath(controller))?.Replace('\\', '/');

        // ------------------------------------------------------------------ Settings

        void LoadSettings()
        {
            settings = null;
            if (controller == null) return;
            string sp = ControllerFolder() + "/" + SettingsFileName;
            settings = AssetDatabase.LoadAssetAtPath<GWFaceTrackingExtrasSettings>(sp);
            bool fresh = false;
            if (settings == null)
            {
                settings = CreateInstance<GWFaceTrackingExtrasSettings>();
                AssetDatabase.CreateAsset(settings, sp);
                fresh = true;
            }
            EnsureEntries(fresh);
            if (settings.expressionsMenu == null) settings.expressionsMenu = FindAssetWithArray("controls", "Menu");
            if (settings.expressionParameters == null)
                settings.expressionParameters = MenuParametersRef() ?? FindAssetWithArray("parameters", "Parameters");
            if (settings.earMenuIcon == null) settings.earMenuIcon = FindIcon(EarIconGuid, EarIconName);
            if (settings.tailMenuIcon == null) settings.tailMenuIcon = FindIcon(TailIconGuid, TailIconName);
            if (fresh) AutoAssign(overwrite: true);
        }

        static Texture2D FindIcon(string guid, string name)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var tex = string.IsNullOrEmpty(p) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (tex != null) return tex;
            return AssetDatabase.FindAssets(name + " t:Texture2D")
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Where(x => Path.GetFileNameWithoutExtension(x) == name)
                .Select(x => AssetDatabase.LoadAssetAtPath<Texture2D>(x))
                .FirstOrDefault(t => t != null);
        }

        void EnsureEntries(bool applyDefaults)
        {
            foreach (var d in Defs)
            {
                var e = settings.entries.FirstOrDefault(x => x.parameter == d.id);
                if (e == null)
                {
                    e = new GWFaceTrackingExtrasSettings.Entry { parameter = d.id };
                    settings.entries.Add(e);
                    ApplyDefaults(e, d);
                }
                else if (applyDefaults) ApplyDefaults(e, d);
            }
            settings.entries = settings.entries.Where(e => Defs.Any(d => d.id == e.parameter))
                .OrderBy(e => Array.FindIndex(Defs, d => d.id == e.parameter)).ToList();
            EditorUtility.SetDirty(settings);
        }

        static void ApplyDefaults(GWFaceTrackingExtrasSettings.Entry e, Def d)
        {
            e.enabled = true; e.strength = d.strength; e.deadzone = d.deadzone; e.curve = d.curve;
            e.overrideInertia = false;
        }

        GWFaceTrackingExtrasSettings.Entry EntryOf(Def d) => settings.entries.First(x => x.parameter == d.id);

        // ------------------------------------------------------------------ VRChat assets (via SerializedObject, no SDK dependency)

        static SerializedProperty ArrayProp(ScriptableObject asset, string arrayName, out SerializedObject so)
        {
            so = null;
            if (asset == null) return null;
            so = new SerializedObject(asset);
            var arr = so.FindProperty(arrayName);
            return arr != null && arr.isArray ? arr : null;
        }

        /// <summary>Bool parameter names of a VRCExpressionParameters asset, or null if it is not one.</summary>
        static List<string> BoolParams(ScriptableObject asset)
        {
            var arr = ArrayProp(asset, "parameters", out _);
            if (arr == null) return null;
            var list = new List<string>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                var n = el.FindPropertyRelative("name");
                var t = el.FindPropertyRelative("valueType");
                if (n == null || t == null) return null;
                if (t.intValue == 2 && !string.IsNullOrEmpty(n.stringValue)) list.Add(n.stringValue); // 2 = Bool
            }
            return list;
        }

        static bool IsMenu(ScriptableObject a) => ArrayProp(a, "controls", out _) != null;
        static bool IsParams(ScriptableObject a) => BoolParams(a) != null;

        ScriptableObject FindAssetWithArray(string arrayName, string nameHint)
        {
            string folder = ControllerFolder();
            if (string.IsNullOrEmpty(folder)) return null;
            var candidates = AssetDatabase.FindAssets("t:ScriptableObject", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null && !(a is GWFaceTrackingExtrasSettings) && ArrayProp(a, arrayName, out _) != null)
                .ToList();
            return candidates.FirstOrDefault(a => a.name.IndexOf(nameHint, StringComparison.OrdinalIgnoreCase) >= 0)
                   ?? candidates.FirstOrDefault();
        }

        ScriptableObject MenuParametersRef()
        {
            if (settings.expressionsMenu == null) return null;
            var so = new SerializedObject(settings.expressionsMenu);
            var p = so.FindProperty("Parameters");
            return p != null ? p.objectReferenceValue as ScriptableObject : null;
        }

        static void SetIf(SerializedProperty el, string name, Action<SerializedProperty> set)
        {
            var p = el.FindPropertyRelative(name);
            if (p != null) set(p);
        }

        /// Adds/removes a synced, saved bool (default true) in the expression parameters.
        static string SyncParameter(ScriptableObject asset, string name, bool present)
        {
            var arr = ArrayProp(asset, "parameters", out var so);
            if (arr == null || string.IsNullOrEmpty(name)) return null;
            int idx = -1;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("name")?.stringValue == name) { idx = i; break; }

            string result = null;
            if (present && idx < 0)
            {
                arr.arraySize++;
                var el = arr.GetArrayElementAtIndex(arr.arraySize - 1); // copy of the last element → set every field
                SetIf(el, "name", p => p.stringValue = name);
                SetIf(el, "valueType", p => p.intValue = 2);
                SetIf(el, "saved", p => p.boolValue = true);
                SetIf(el, "defaultValue", p => p.floatValue = 1f);
                SetIf(el, "networkSynced", p => p.boolValue = true);
                SetIf(el, "bitWidth", p => p.intValue = 1);
                SetIf(el, "useCustomLerpDuration", p => p.boolValue = false);
                SetIf(el, "customLerpDuration", p => p.floatValue = 0f);
                SetIf(el, "flippedRepresentation", p => p.boolValue = false);
                result = T("syncParamAdded", name);
            }
            else if (present)
            {
                var vt = arr.GetArrayElementAtIndex(idx).FindPropertyRelative("valueType");
                if (vt != null && vt.intValue != 2) { vt.intValue = 2; result = T("syncParamFixed", name); }
            }
            else if (idx >= 0)
            {
                arr.DeleteArrayElementAtIndex(idx);
                result = T("syncParamRemoved", name);
            }
            if (result != null)
            {
                so.FindProperty("isEmpty")?.Let(p => p.boolValue = arr.arraySize == 0);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(asset);
            }
            return result;
        }

        /// Adds/removes a toggle (type 102) bound to the given parameter in the expressions menu.
        static string SyncMenuToggle(ScriptableObject menu, string param, string label, bool present, Texture2D icon = null)
        {
            var arr = ArrayProp(menu, "controls", out var so);
            if (arr == null || string.IsNullOrEmpty(param)) return null;
            int idx = -1;
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).FindPropertyRelative("parameter")?.FindPropertyRelative("name")?.stringValue == param) { idx = i; break; }

            string result = null;
            if (present && idx < 0)
            {
                if (arr.arraySize >= MenuMaxControls) return T("syncMenuFull", label);
                arr.arraySize++;
                var el = arr.GetArrayElementAtIndex(arr.arraySize - 1); // copy of the last element → set every field
                SetIf(el, "name", p => p.stringValue = label);
                SetIf(el, "icon", p => p.objectReferenceValue = icon);
                SetIf(el, "type", p => p.intValue = 102); // Toggle
                el.FindPropertyRelative("parameter")?.FindPropertyRelative("name")?.Let(p => p.stringValue = param);
                SetIf(el, "value", p => p.floatValue = 1f);
                SetIf(el, "style", p => p.intValue = 0);
                SetIf(el, "subMenu", p => p.objectReferenceValue = null);
                SetIf(el, "subParameters", p => p.arraySize = 0);
                SetIf(el, "labels", p => p.arraySize = 0);
                result = T("syncMenuAdded", label);
            }
            else if (present && icon != null)
            {
                // existing entry: keep name/position, only update the icon if it changed
                var ip = arr.GetArrayElementAtIndex(idx).FindPropertyRelative("icon");
                if (ip != null && ip.objectReferenceValue != icon)
                {
                    ip.objectReferenceValue = icon;
                    result = T("syncMenuIcon", label);
                }
            }
            else if (!present && idx >= 0)
            {
                arr.DeleteArrayElementAtIndex(idx);
                result = T("syncMenuRemoved", param);
            }
            if (result != null)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(menu);
            }
            return result;
        }

        List<string> SyncVrcAssets()
        {
            var log = new List<string>();
            void Add(string m) { if (m != null) log.Add(m); }
            var s = settings;
            bool tail = TailWillBuild();

            // Ears: make sure the toggle exists
            Add(SyncParameter(s.expressionParameters, s.enableParameter, true));
            Add(SyncMenuToggle(s.expressionsMenu, s.enableParameter, s.earMenuName, true, s.earMenuIcon));

            // Tail: present only when selected. Also remove a previously synced, since renamed tail parameter.
            if (!string.IsNullOrEmpty(s.syncedTailParameter) && s.syncedTailParameter != s.tailEnableParameter
                && s.syncedTailParameter != s.enableParameter)
            {
                Add(SyncParameter(s.expressionParameters, s.syncedTailParameter, false));
                Add(SyncMenuToggle(s.expressionsMenu, s.syncedTailParameter, s.tailMenuName, false));
            }
            Add(SyncParameter(s.expressionParameters, s.tailEnableParameter, tail));
            Add(SyncMenuToggle(s.expressionsMenu, s.tailEnableParameter, s.tailMenuName, tail, s.tailMenuIcon));
            s.syncedTailParameter = tail ? s.tailEnableParameter : null;
            EditorUtility.SetDirty(s);
            return log;
        }

        // ------------------------------------------------------------------ GUI

        void OnGUI()
        {
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(T("title"), EditorStyles.boldLabel);
                EditorGUILayout.LabelField(VersionLabel, EditorStyles.miniLabel, GUILayout.Width(50));
                GUILayout.FlexibleSpace();
                EditorGUI.BeginChangeCheck();
                int lang = EditorGUILayout.Popup((int)Language, LanguageNames, GUILayout.Width(100));
                if (EditorGUI.EndChangeCheck()) { Language = (GWLanguage)lang; lastMessage = null; }
            }

            EditorGUI.BeginChangeCheck();
            controller = (AnimatorController)EditorGUILayout.ObjectField(T("controller"), controller, typeof(AnimatorController), false);
            if (EditorGUI.EndChangeCheck()) LoadSettings();

            if (controller == null)
            {
                EditorGUILayout.HelpBox(T("ctrlMissing"), MessageType.Warning);
                return;
            }
            if (AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(controller)) != ControllerGuid)
                EditorGUILayout.HelpBox(T("guidWarn"), MessageType.Info);
            if (settings == null) { LoadSettings(); if (settings == null) return; }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            Undo.RecordObject(settings, "FT Extras Settings");
            EditorGUI.BeginChangeCheck();

            DrawFeatures();
            DrawToggleSection();

            // --- Ears
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("earsSection"), EditorStyles.largeLabel);
            settings.inertia = EditorGUILayout.Slider(new GUIContent(T("globalInertia"), T("globalInertiaTip")), settings.inertia, 0f, 0.99f);
            EditorGUILayout.LabelField(" ", HalfLifeText(settings.inertia), EditorStyles.miniLabel);
            settings.restLeft = (AnimationClip)EditorGUILayout.ObjectField(T("restLeft"), settings.restLeft, typeof(AnimationClip), false);
            settings.restRight = (AnimationClip)EditorGUILayout.ObjectField(T("restRight"), settings.restRight, typeof(AnimationClip), false);
            DrawChannel(Channel.Left, T("leftEar"));
            DrawChannel(Channel.Right, T("rightEar"));

            // --- Tail
            if (settings.useTail) DrawTailSection();

            if (EditorGUI.EndChangeCheck()) EditorUtility.SetDirty(settings);
            EditorGUILayout.EndScrollView();

            // --- Actions
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(T("btnFill"))) AutoAssign(false);
                if (GUILayout.Button(T("btnAll")))
                    if (EditorUtility.DisplayDialog(T("dlgAllTitle"), T("dlgAllMsg"), T("ok"), T("cancel")))
                        AutoAssign(true);
                if (GUILayout.Button(T("btnDefaults")))
                    if (EditorUtility.DisplayDialog(T("dlgDefTitle"), T("dlgDefMsg"), T("ok"), T("cancel")))
                    {
                        Undo.RecordObject(settings, "FT Extras Defaults");
                        settings.inertia = 0.93f;
                        settings.tailInertia = 0.96f;
                        foreach (var d in Defs) ApplyDefaults(EntryOf(d), d);
                        EditorUtility.SetDirty(settings);
                    }
            }

            DrawPositionTools();

            var problems = Validate();
            foreach (var p in problems) EditorGUILayout.HelpBox(p, MessageType.Error);
            using (new EditorGUI.DisabledScope(problems.Count > 0))
                if (GUILayout.Button(T("btnBuild"), GUILayout.Height(32))) Build();

            if (!string.IsNullOrEmpty(lastMessage)) EditorGUILayout.HelpBox(lastMessage, lastMessageType);
        }

        void DrawFeatures()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(new GUIContent(T("features"), T("featTip")), EditorStyles.boldLabel);
            bool look = EditorGUILayout.ToggleLeft(T("featLook"), settings.useEyeLook);
            bool closed = EditorGUILayout.ToggleLeft(T("featClosed"), settings.useEyeClosed);
            bool smile = EditorGUILayout.ToggleLeft(T("featSmile"), settings.useSmile);
            bool surprised = EditorGUILayout.ToggleLeft(T("featSurprised"), settings.useSurprised);
            bool tail = EditorGUILayout.ToggleLeft(new GUIContent(T("featTail"), T("featTailTip")), settings.useTail);
            settings.combineEyeLook = EditorGUILayout.ToggleLeft(new GUIContent(T("featCombine"), T("featCombineTip")), settings.combineEyeLook);
            bool newlyEnabled = (look && !settings.useEyeLook) || (closed && !settings.useEyeClosed)
                                || (smile && !settings.useSmile) || (surprised && !settings.useSurprised)
                                || (tail && !settings.useTail);
            settings.useEyeLook = look; settings.useEyeClosed = closed; settings.useSmile = smile;
            settings.useSurprised = surprised; settings.useTail = tail;
            if (newlyEnabled) AutoAssign(false); // fill empty slots of a group that was just switched on
        }

        void DrawToggleSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("toggleSection"), EditorStyles.boldLabel);

            settings.expressionParameters = (ScriptableObject)EditorGUILayout.ObjectField(
                new GUIContent(T("paramsAsset"), T("paramsAssetTip")), settings.expressionParameters, typeof(ScriptableObject), false);
            if (settings.expressionParameters != null && !IsParams(settings.expressionParameters))
                EditorGUILayout.HelpBox(T("notParamsAsset"), MessageType.Warning);
            settings.expressionsMenu = (ScriptableObject)EditorGUILayout.ObjectField(
                new GUIContent(T("menuAsset"), T("menuAssetTip")), settings.expressionsMenu, typeof(ScriptableObject), false);
            if (settings.expressionsMenu != null && !IsMenu(settings.expressionsMenu))
                EditorGUILayout.HelpBox(T("notMenuAsset"), MessageType.Warning);

            settings.enableParameter = ParamField(new GUIContent(T("enableParam"), T("enableParamTip")), settings.enableParameter);
            settings.earMenuName = EditorGUILayout.TextField(T("earMenuName"), settings.earMenuName);
            settings.earMenuIcon = (Texture2D)EditorGUILayout.ObjectField(new GUIContent(T("earMenuIcon"), T("menuIconTip")),
                settings.earMenuIcon, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            settings.requireEyeTracking = EditorGUILayout.Toggle(new GUIContent(T("requireET"), T("requireETTip")), settings.requireEyeTracking);
            using (new EditorGUI.DisabledScope(!settings.requireEyeTracking))
                settings.eyeTrackingParameter = EditorGUILayout.TextField(T("etParam"), settings.eyeTrackingParameter);

            settings.transitionTime = EditorGUILayout.Slider(new GUIContent(T("transTime"), T("transTimeTip")), settings.transitionTime, 0f, 1f);

            settings.useLayerControl = EditorGUILayout.Toggle(new GUIContent(T("layerControl"), T("layerControlTip")), settings.useLayerControl);
            if (settings.useLayerControl && Builder.SdkAvailable == false)
                EditorGUILayout.HelpBox(T("sdkMissing"), MessageType.Warning);
            EditorGUILayout.HelpBox((settings.useLayerControl ? T("layerControlInfo") : T("offInfo")) + "\n" + T("syncInfo"), MessageType.None);
        }

        /// Popup of the bools in the expression parameters (plus the current value), or a text field.
        string ParamField(GUIContent label, string value)
        {
            var bools = BoolParams(settings.expressionParameters);
            if (bools == null || bools.Count == 0) return EditorGUILayout.TextField(label, value);
            using (new EditorGUILayout.HorizontalScope())
            {
                value = EditorGUILayout.TextField(label, value);
                int idx = EditorGUILayout.Popup(-1, bools.ToArray(), GUILayout.Width(20));
                if (idx >= 0) value = bools[idx];
            }
            return value;
        }

        void DrawTailSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("tailSection"), EditorStyles.largeLabel);
            settings.tailEnableParameter = EditorGUILayout.TextField(new GUIContent(T("tailParam"), T("tailParamTip")), settings.tailEnableParameter);
            settings.tailMenuName = EditorGUILayout.TextField(T("tailMenuName"), settings.tailMenuName);
            settings.tailMenuIcon = (Texture2D)EditorGUILayout.ObjectField(new GUIContent(T("tailMenuIcon"), T("menuIconTip")),
                settings.tailMenuIcon, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            settings.tailInertia = EditorGUILayout.Slider(new GUIContent(T("tailInertia"), T("globalInertiaTip")), settings.tailInertia, 0f, 0.99f);
            EditorGUILayout.LabelField(" ", HalfLifeText(settings.tailInertia), EditorStyles.miniLabel);
            settings.tailUseSurprised = EditorGUILayout.ToggleLeft(T("tailSurprised"), settings.tailUseSurprised);
            settings.tailUseEyeClosed = EditorGUILayout.ToggleLeft(T("tailClosed"), settings.tailUseEyeClosed);
            settings.restTail = (AnimationClip)EditorGUILayout.ObjectField(T("restTail"), settings.restTail, typeof(AnimationClip), false);
            settings.useTailIdle = EditorGUILayout.ToggleLeft(new GUIContent(T("useTailIdle"), T("useTailIdleTip")), settings.useTailIdle);
            if (settings.useTailIdle)
                settings.tailIdle = (AnimationClip)EditorGUILayout.ObjectField(new GUIContent(T("tailIdle"), T("useTailIdleTip")), settings.tailIdle, typeof(AnimationClip), false);
            DrawChannel(Channel.Tail, null);
        }

        void DrawChannel(Channel ch, string title)
        {
            if (title != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            }
            foreach (var d in Defs.Where(x => x.ch == ch))
            {
                var e = EntryOf(d);
                bool groupOn = GroupEnabled(settings, d.group);
                using (new EditorGUI.DisabledScope(!groupOn))
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        e.enabled = EditorGUILayout.Toggle(e.enabled, GUILayout.Width(16));
                        foldouts.TryGetValue(d.id, out bool open);
                        open = EditorGUILayout.Foldout(open, d.id, true, EditorStyles.foldout);
                        foldouts[d.id] = open;
                        GUILayout.FlexibleSpace();
                        EditorGUILayout.LabelField(groupOn ? T(d.labelKey) : T("groupOff"), EditorStyles.miniLabel, GUILayout.MaxWidth(260));
                    }
                    if (!groupOn) continue;
                    using (new EditorGUI.DisabledScope(!e.enabled))
                    {
                        e.clip = (AnimationClip)EditorGUILayout.ObjectField(T("animation"), e.clip, typeof(AnimationClip), false);
                        if (foldouts[d.id])
                        {
                            EditorGUI.indentLevel++;
                            if (ch == Channel.Tail)
                                EditorGUILayout.LabelField(T("sources"), string.Join(" + ", Sources(d, settings).Select(x => x.param)), EditorStyles.miniLabel);
                            e.strength = EditorGUILayout.Slider(new GUIContent(T("strength"), T("strengthTip")), e.strength, 0f, MaxStrength);
                            e.deadzone = EditorGUILayout.Slider(new GUIContent(T("deadzone"), T("deadzoneTip")), e.deadzone, 0f, 0.9f);
                            e.curve = EditorGUILayout.Slider(new GUIContent(T("curve"), T("curveTip")), e.curve, 0.3f, 3f);
                            e.overrideInertia = EditorGUILayout.Toggle(T("ownInertia"), e.overrideInertia);
                            if (e.overrideInertia)
                            {
                                e.inertia = EditorGUILayout.Slider(T("inertia"), e.inertia, 0f, 0.99f);
                                EditorGUILayout.LabelField(" ", HalfLifeText(e.inertia), EditorStyles.miniLabel);
                            }
                            EditorGUI.indentLevel--;
                        }
                    }
                }
            }
        }

        static string HalfLifeText(float k)
        {
            if (k <= 0.0001f) return T("instant");
            double frames = Math.Log(0.5) / Math.Log(k);
            return T("halfLife", frames / 60.0 * 1000.0, frames / 90.0 * 1000.0);
        }

        IEnumerable<(Def def, GWFaceTrackingExtrasSettings.Entry e)> ActiveEntries(GWFaceTrackingExtrasSettings s, Channel ch) =>
            Defs.Where(d => d.ch == ch && GroupEnabled(s, d.group))
                .Select(d => (def: d, e: s.entries.First(x => x.parameter == d.id)))
                .Where(x => x.e.enabled && x.e.clip != null && x.e.strength > 0f);

        bool TailWillBuild() => settings.useTail && ActiveEntries(settings, Channel.Tail).Any();

        List<string> Validate()
        {
            var list = new List<string>();
            bool anyLeft = ActiveEntries(settings, Channel.Left).Any();
            bool anyRight = ActiveEntries(settings, Channel.Right).Any();
            bool anyTail = TailWillBuild();
            if (anyLeft && settings.restLeft == null) list.Add(T("errRestL"));
            if (anyRight && settings.restRight == null) list.Add(T("errRestR"));
            if (anyTail && settings.restTail == null) list.Add(T("errRestTail"));
            if (anyTail && settings.useTailIdle && settings.tailIdle == null) list.Add(T("errTailIdle"));
            if (settings.useTail && !anyTail) list.Add(T("errTailNone"));
            if (!anyLeft && !anyRight && !anyTail) list.Add(T("errNone"));
            if (string.IsNullOrWhiteSpace(settings.enableParameter)) list.Add(T("errEnableParam"));
            if (settings.useTail && string.IsNullOrWhiteSpace(settings.tailEnableParameter)) list.Add(T("errTailParam"));
            if (settings.useTail && settings.tailEnableParameter == settings.enableParameter) list.Add(T("errSameParam"));
            if (settings.requireEyeTracking && string.IsNullOrWhiteSpace(settings.eyeTrackingParameter)) list.Add(T("errETParam"));
            return list;
        }

        // ------------------------------------------------------------------ Auto assignment

        static readonly Dictionary<Role, string[]> RoleWords = new Dictionary<Role, string[]>
        {
            { Role.Rest,  new[] { "rest", "idle", "neutral", "default", "base", "ruhe", "normal" } },
            { Role.Up,    new[] { "up", "raise", "raised", "perk", "perked", "hoch", "oben", "surprise", "surprised" } },
            { Role.Down,  new[] { "down", "droop", "drooped", "low", "lower", "runter", "unten", "sad" } },
            { Role.In,    new[] { "in", "inward", "inner", "innen", "forward" } },
            { Role.Out,   new[] { "out", "outward", "outer", "aussen", "außen", "back" } },
            { Role.Left,  new[] { "left", "links", "l", "gauche", "izquierda", "sinistra" } },
            { Role.Right, new[] { "right", "rechts", "r", "droite", "derecha", "destra" } },
        };
        static readonly Role[] TailRoles = { Role.Rest, Role.Up, Role.Down, Role.Left, Role.Right };
        static readonly string[] TailWords = { "tail", "tails", "schweif", "schwanz", "queue", "cola", "coda" };
        static readonly string[] EarWords = { "ear", "ears", "ohr", "ohren" };

        static List<string> Tokens(string s)
        {
            s = Regex.Replace(s, "([a-z0-9])([A-Z])", "$1 $2");
            return Regex.Split(s.ToLowerInvariant(), "[^a-z0-9äöüß]+").Where(t => t.Length > 0).ToList();
        }

        static bool IsLeftToken(string t) => t == "left" || t == "links" || t == "lt" || Regex.IsMatch(t, "^l[0-9]*$");
        static bool IsRightToken(string t) => t == "right" || t == "rechts" || t == "rt" || Regex.IsMatch(t, "^r[0-9]*$");

        /// <returns>0 = left, 1 = right, 2 = both/unknown</returns>
        static int SideFromTokens(List<string> tok)
        {
            bool l = tok.Any(IsLeftToken), r = tok.Any(IsRightToken);
            return l && !r ? 0 : r && !l ? 1 : 2;
        }

        static List<string> BoundPaths(AnimationClip clip) =>
            AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Where(p => !string.IsNullOrEmpty(p)).Distinct().ToList();

        static bool PathsContain(List<string> paths, string[] words) =>
            paths.Any(p => words.Any(w => p.ToLowerInvariant().Contains(w)));

        static int EarClipSide(AnimationClip clip, List<string> paths)
        {
            int s = SideFromTokens(Tokens(clip.name));
            if (s != 2) return s;
            if (paths.Count == 0) return 2;
            var sides = paths.Select(p => SideFromTokens(Tokens(p.Split('/').Last()))).Distinct().ToList();
            return sides.Count == 1 ? sides[0] : 2;
        }

        static float RoleScore(List<string> tok, Role role, IEnumerable<Role> competing)
        {
            if (!RoleWords[role].Any(tok.Contains)) return float.NegativeInfinity;
            float score = 10;
            foreach (var r in competing)
                if (r != role && RoleWords[r].Any(tok.Contains)) score -= 6; // mixed meaning
            return score;
        }

        float Score(AnimationClip clip, Channel ch, Role role, string ctrlFolder)
        {
            var tok = Tokens(clip.name);
            var paths = BoundPaths(clip);
            bool nameTail = tok.Any(TailWords.Contains), pathTail = PathsContain(paths, TailWords);
            bool nameEar = tok.Any(EarWords.Contains), pathEar = PathsContain(paths, new[] { "ear", "ohr" });
            float score;

            if (ch == Channel.Tail)
            {
                if (!nameTail && !pathTail) return float.NegativeInfinity;
                if (nameEar) return float.NegativeInfinity;
                score = RoleScore(tok, role, TailRoles);
                score += nameTail ? 3 : 1;
            }
            else
            {
                if (nameTail) return float.NegativeInfinity;
                if (EarClipSide(clip, paths) != (int)ch) return float.NegativeInfinity; // wrong side or both ears
                score = RoleScore(tok, role, new[] { Role.Rest, Role.Up, Role.Down, Role.In, Role.Out });
                if (nameEar) score += 3;
                else if (pathEar) score += 2;
                else score -= 4;
            }
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(clip))?.Replace('\\', '/');
            if (folder == ctrlFolder) score += 2;
            return score;
        }

        AnimationClip FindBest(List<AnimationClip> clips, Channel ch, Role role, string ctrlFolder)
        {
            AnimationClip best = null; float bestScore = 4f; // minimum score
            foreach (var c in clips)
            {
                float s = Score(c, ch, role, ctrlFolder);
                if (s > bestScore) { bestScore = s; best = c; }
            }
            return best;
        }

        void AutoAssign(bool overwrite)
        {
            if (settings == null) return;
            Undo.RecordObject(settings, "FT Extras Auto Assign");
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" })
                .Select(g => AssetDatabase.GUIDToAssetPath(g)).Where(p => p.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                .Where(p => !p.Contains("/" + BackupFolderName + "/"))
                .Select(p => AssetDatabase.LoadAssetAtPath<AnimationClip>(p)).Where(c => c != null).ToList();
            if (settings.useTailIdle) clips.Remove(settings.tailIdle); // "Tail_Idle" must not become the rest pose as well
            string ctrlFolder = ControllerFolder();

            int found = 0, missing = 0;
            AnimationClip Pick(AnimationClip current, Channel c, Role r)
            {
                if (current != null && !overwrite) return current;
                var b = FindBest(clips, c, r, ctrlFolder);
                if (b != null) found++; else missing++;
                return b != null ? b : current;
            }

            settings.restLeft = Pick(settings.restLeft, Channel.Left, Role.Rest);
            settings.restRight = Pick(settings.restRight, Channel.Right, Role.Rest);
            if (settings.useTail) settings.restTail = Pick(settings.restTail, Channel.Tail, Role.Rest);
            foreach (var d in Defs)
            {
                if (!GroupEnabled(settings, d.group)) continue; // disabled features stay untouched
                var e = EntryOf(d);
                e.clip = Pick(e.clip, d.ch, d.role);
            }
            EditorUtility.SetDirty(settings);
            lastMessage = T("autoResult", found) + (missing > 0 ? T("autoMissing", missing) : ".");
            lastMessageType = missing > 0 ? MessageType.Warning : MessageType.Info;
        }

        // ------------------------------------------------------------------ Position data tools

        /// All clips currently used by the build (rest poses + enabled entries of enabled features).
        List<AnimationClip> AssignedClips()
        {
            var list = new List<AnimationClip> { settings.restLeft, settings.restRight };
            if (settings.useTail) list.Add(settings.restTail);
            if (settings.useTail && settings.useTailIdle) list.Add(settings.tailIdle);
            list.AddRange(Defs.Where(d => GroupEnabled(settings, d.group)).Select(EntryOf).Where(e => e.enabled).Select(e => e.clip));
            return list.Where(c => c != null).Distinct().ToList();
        }

        static List<EditorCurveBinding> PositionBindings(AnimationClip clip) =>
            AnimationUtility.GetCurveBindings(clip)
                .Where(b => b.type == typeof(Transform) && b.propertyName.StartsWith("m_LocalPosition", StringComparison.Ordinal))
                .ToList();

        void DrawPositionTools()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(T("toolsSection"), EditorStyles.boldLabel);
            var assigned = AssignedClips();
            var withPos = assigned.Where(c => PositionBindings(c).Count > 0).ToList();
            EditorGUILayout.LabelField(withPos.Count > 0 ? T("posInfo", withPos.Count, assigned.Count) : T("posNone"), EditorStyles.wordWrappedMiniLabel);

            using (new EditorGUI.DisabledScope(withPos.Count == 0))
                if (GUILayout.Button(new GUIContent(T("btnStripPos"), T("btnStripPosTip"))))
                {
                    string names = string.Join("\n", withPos.Select(c => "• " + c.name));
                    if (EditorUtility.DisplayDialog(T("dlgStripTitle"),
                            T("dlgStripMsg", withPos.Count, ControllerFolder() + "/" + BackupFolderName, names), T("ok"), T("cancel")))
                        StripPositions(withPos);
                }

            var backups = settings.backups.Where(b => b != null && b.copies.Any(c => c != null)).ToList();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (backups.Count == 0)
                {
                    EditorGUILayout.LabelField(T("backupLabel"), T("noBackups"));
                    return;
                }
                if (backupIndex < 0 || backupIndex >= backups.Count) backupIndex = backups.Count - 1;
                backupIndex = EditorGUILayout.Popup(T("backupLabel"), backupIndex,
                    backups.Select(b => $"{b.timestamp}  ({b.copies.Count(c => c != null)})").ToArray());
                if (GUILayout.Button(T("btnRestore"), GUILayout.Width(110)))
                {
                    var b = backups[backupIndex];
                    if (EditorUtility.DisplayDialog(T("dlgRestoreTitle"), T("dlgRestoreMsg", b.copies.Count(c => c != null), b.timestamp), T("ok"), T("cancel")))
                        Restore(b);
                }
            }
        }

        string EnsureFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
            return path;
        }

        void StripPositions(List<AnimationClip> clips)
        {
            try
            {
                // 1) Backup: copy every .anim into "<controller folder>/GWFTE Backups/<timestamp>/"
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);
                string root = EnsureFolder(ControllerFolder(), BackupFolderName);
                string folder = EnsureFolder(root, stamp);
                var backup = new GWFaceTrackingExtrasSettings.Backup { timestamp = stamp, folder = folder };
                foreach (var clip in clips)
                {
                    string src = AssetDatabase.GetAssetPath(clip);
                    string dst = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + Path.GetFileName(src));
                    if (!AssetDatabase.CopyAsset(src, dst)) throw new Exception(T("backupFailed", src));
                    var copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
                    if (copy == null) throw new Exception(T("backupFailed", src));
                    backup.originals.Add(clip);
                    backup.copies.Add(copy);
                }
                Undo.RecordObject(settings, "FT Extras Backup");
                settings.backups.Add(backup);
                EditorUtility.SetDirty(settings);

                // 2) Remove the position curves (only after every backup succeeded)
                Undo.RecordObjects(clips.Cast<Object>().ToArray(), "Remove position curves");
                foreach (var clip in clips)
                {
                    foreach (var b in PositionBindings(clip)) AnimationUtility.SetEditorCurve(clip, b, null);
                    EditorUtility.SetDirty(clip);
                }
                AssetDatabase.SaveAssets();
                backupIndex = -1;
                lastMessage = T("stripDone", clips.Count, folder);
                lastMessageType = MessageType.Info;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                lastMessage = T("stripFailed") + ex.Message;
                lastMessageType = MessageType.Error;
            }
        }

        void Restore(GWFaceTrackingExtrasSettings.Backup backup)
        {
            int n = 0;
            for (int i = 0; i < backup.originals.Count && i < backup.copies.Count; i++)
            {
                var original = backup.originals[i];
                var copy = backup.copies[i];
                if (original == null || copy == null) continue;
                Undo.RecordObject(original, "Restore animation");
                string name = original.name;
                EditorUtility.CopySerialized(copy, original); // keeps the original asset + GUID, so all references stay
                original.name = name;
                EditorUtility.SetDirty(original);
                n++;
            }
            AssetDatabase.SaveAssets();
            lastMessage = T("restoreDone", n, backup.timestamp);
            lastMessageType = MessageType.Info;
        }

        // ------------------------------------------------------------------ Build

        void Build()
        {
            AssetDatabase.SaveAssets();
            var b = new Builder(controller, this);
            try
            {
                b.Clear();
                b.BuildAll(settings, TailWillBuild());
                EditorUtility.SetDirty(controller);
                var log = SyncVrcAssets();
                AssetDatabase.SaveAssets();
                lastMessage = T("built", controller.parameters.Length, b.ClipCount, controller.layers.Length);
                if (settings.expressionParameters == null || settings.expressionsMenu == null) log.Add(T("syncSkipped"));
                if (b.LayerControlMissing) log.Add(T("sdkMissing"));
                if (log.Count > 0) lastMessage += "\n• " + string.Join("\n• ", log);
                lastMessageType = log.Any(l => l.StartsWith("⚠")) ? MessageType.Warning : MessageType.Info;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                lastMessage = T("buildErr") + ex.Message;
                lastMessageType = MessageType.Error;
            }
        }

        class Builder
        {
            readonly AnimatorController ctrl;
            readonly GWFaceTrackingExtrasWindow window;
            readonly Dictionary<string, AnimationClip> aapClips = new Dictionary<string, AnimationClip>();
            readonly HashSet<string> paramNames = new HashSet<string>();
            AnimationClip dummy;
            public int ClipCount => aapClips.Count + (dummy != null ? 1 : 0);

            public Builder(AnimatorController c, GWFaceTrackingExtrasWindow w) { ctrl = c; window = w; }

            /// Empties the controller without replacing the asset itself (keeps the GUID).
            public void Clear()
            {
                ctrl.layers = new AnimatorControllerLayer[0];
                ctrl.parameters = new AnimatorControllerParameter[0];
                string path = AssetDatabase.GetAssetPath(ctrl);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o != null && o != ctrl && !AssetDatabase.IsMainAsset(o))
                        Object.DestroyImmediate(o, true);
            }

            void Param(string name, AnimatorControllerParameterType type = AnimatorControllerParameterType.Float, float def = 0f)
            {
                if (!paramNames.Add(name)) return;
                ctrl.AddParameter(new AnimatorControllerParameter
                {
                    name = name, type = type,
                    defaultFloat = type == AnimatorControllerParameterType.Float ? def : 0f,
                    defaultBool = type == AnimatorControllerParameterType.Bool && def > 0.5f,
                });
            }

            void Persist(Object o)
            {
                o.hideFlags = HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(o, ctrl);
            }

            /// Clip that sets an animator parameter to a fixed value (AAP).
            AnimationClip Set(string param, float value)
            {
                value = (float)Math.Round(value, 5);
                string key = param + "=" + value.ToString("R", CultureInfo.InvariantCulture);
                if (aapClips.TryGetValue(key, out var c)) return c;
                c = new AnimationClip { name = "AAP " + key };
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), param);
                AnimationUtility.SetEditorCurve(c, binding, new AnimationCurve(new Keyframe(0f, value), new Keyframe(1f / 60f, value)));
                Persist(c);
                aapClips[key] = c;
                return c;
            }

            /// Clip that only animates a non-existent object – plays "nothing" without blocking other layers.
            AnimationClip DummyClip()
            {
                if (dummy != null) return dummy;
                dummy = new AnimationClip { name = "GWFTE Disabled (dummy)" };
                var binding = EditorCurveBinding.FloatCurve(DummyPath, typeof(GameObject), "m_IsActive");
                AnimationUtility.SetEditorCurve(dummy, binding, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f / 60f, 0f)));
                Persist(dummy);
                return dummy;
            }

            BlendTree Tree1D(string name, string param, IEnumerable<KeyValuePair<float, Motion>> points)
            {
                var bt = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = param, useAutomaticThresholds = false };
                Persist(bt);
                var pts = new List<KeyValuePair<float, Motion>>();
                foreach (var p in points.OrderBy(p => p.Key))
                    if (pts.Count == 0 || p.Key - pts[pts.Count - 1].Key > 0.0001f) pts.Add(p);
                bt.children = pts.Select(p => new ChildMotion { motion = p.Value, threshold = p.Key, timeScale = 1f }).ToArray();
                return bt;
            }

            static KeyValuePair<float, Motion> Pt(float t, Motion m) => new KeyValuePair<float, Motion>(t, m);

            /// One clip that writes 0 to all given parameters (at full weight it marks them as written every
            /// frame without adding anything to the weighted contributions).
            AnimationClip ZeroClip(string name, List<string> prms)
            {
                var c = new AnimationClip { name = name };
                foreach (var p in prms.Distinct())
                    AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), p),
                        new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f / 60f, 0f)));
                Persist(c);
                return c;
            }

            BlendTree Direct(string name, List<ChildMotion> children)
            {
                var bt = new BlendTree { name = name, blendType = BlendTreeType.Direct };
                Persist(bt);
                bt.children = children.ToArray();
                return bt;
            }

            static ChildMotion D(Motion m, string weightParam) =>
                new ChildMotion { motion = m, directBlendParameter = weightParam, timeScale = 1f };

            /// Rest values of everything the idle clip doesn't animate itself (null if it covers the whole rest pose).
            AnimationClip RestRemainder(AnimationClip rest, AnimationClip idle)
            {
                string Key(EditorCurveBinding b)
                {
                    string prop = b.propertyName;
                    if (b.type == typeof(Transform))
                        prop = prop.StartsWith("localEuler", StringComparison.Ordinal) || prop.StartsWith("m_LocalRotation", StringComparison.Ordinal)
                            ? "rotation" : prop.Split('.')[0];
                    return b.path + "|" + b.type.FullName + "|" + prop;
                }
                var covered = new HashSet<string>(AnimationUtility.GetCurveBindings(idle).Select(Key));
                var left = AnimationUtility.GetCurveBindings(rest).Where(b => !covered.Contains(Key(b))).ToList();
                if (left.Count == 0) return null;
                var c = new AnimationClip { name = "GWFTE Tail Rest (not in idle)" };
                foreach (var b in left)
                {
                    float v = AnimationUtility.GetEditorCurve(rest, b).Evaluate(0f);
                    AnimationUtility.SetEditorCurve(c, b, new AnimationCurve(new Keyframe(0f, v), new Keyframe(1f / 60f, v)));
                }
                Persist(c);
                return c;
            }

            AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, float duration)
            {
                var t = from.AddTransition(to);
                if (!AssetDatabase.Contains(t)) Persist(t);
                t.hasExitTime = false;
                t.exitTime = 0f;
                t.hasFixedDuration = true;
                t.duration = duration;
                t.canTransitionToSelf = false;
                t.interruptionSource = TransitionInterruptionSource.None;
                return t;
            }

            public bool LayerControlMissing { get; private set; }
            public static bool SdkAvailable => LayerControlType() != null;

            const string LayerControlTypeName = "VRC.SDK3.Avatars.Components.VRCAnimatorLayerControl";
            static Type layerControlType;

            static Type LayerControlType()
            {
                if (layerControlType != null) return layerControlType;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(LayerControlTypeName, false);
                    if (t != null) return layerControlType = t;
                }
                return null;
            }

            /// Adds a VRC Animator Layer Control (via reflection – no hard SDK dependency) that blends
            /// the given layer of this controller to goalWeight when the state is entered.
            void AddLayerControl(AnimatorState state, string playable, int layerIndex, float goalWeight, float blendDuration)
            {
                var type = LayerControlType();
                if (type == null) return;
                var beh = state.AddStateMachineBehaviour(type);
                if (beh == null) return;
                if (!AssetDatabase.Contains(beh)) Persist(beh);
                var so = new SerializedObject(beh);
                var pl = so.FindProperty("playable");
                if (pl != null)
                {
                    int idx = Array.IndexOf(pl.enumNames, playable);
                    pl.enumValueIndex = idx >= 0 ? idx : Math.Max(0, Array.IndexOf(pl.enumNames, "FX"));
                }
                so.FindProperty("layer")?.Let(p => p.intValue = layerIndex);
                so.FindProperty("goalWeight")?.Let(p => p.floatValue = goalWeight);
                so.FindProperty("blendDuration")?.Let(p => p.floatValue = blendDuration);
                so.FindProperty("debugString")?.Let(p => p.stringValue = $"GWFTE layer {layerIndex} → {goalWeight}");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            public void BuildAll(GWFaceTrackingExtrasSettings s, bool buildTail)
            {
                Param(OneParam, def: 1f);
                if (s.requireEyeTracking) Param(s.eyeTrackingParameter, AnimatorControllerParameterType.Bool, 0f);

                bool layerControl = s.useLayerControl && LayerControlType() != null;
                LayerControlMissing = s.useLayerControl && !layerControl;
                if (layerControl)
                {
                    // The weight of a controller's first layer is locked to 1 by Unity – keep an empty
                    // base layer in front so the ears/tail layers can really be faded to 0.
                    var baseSm = new AnimatorStateMachine { name = "GWFTE Base" };
                    Persist(baseSm);
                    ctrl.AddLayer(new AnimatorControllerLayer { name = "GWFTE Base (empty)", defaultWeight = 1f, stateMachine = baseSm });
                }

                BuildLayer(s, "GW Face Tracking Ears", "Ears", s.enableParameter, new[] { Channel.Left, Channel.Right });
                if (buildTail)
                {
                    BuildLayer(s, "GW Face Tracking Tail", "Tail", s.tailEnableParameter, new[] { Channel.Tail });
                    if (s.useTailIdle && s.tailIdle != null) BuildIdleClock(s.tailIdle);
                }
            }

            /// Small layer that only counts a parameter from 0 to 1 over the length of the idle clip, in a loop.
            /// It drives the Motion Time of the tail state: inside a Direct BlendTree the playback speed depends
            /// on the weights of all motions, which would make the idle crawl. The pose clips are still poses and
            /// the helper clips are constant, so the shared motion time doesn't matter to them.
            void BuildIdleClock(AnimationClip idle)
            {
                var clip = new AnimationClip { name = "GWFTE Idle Clock" };
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), IdlePhaseParam),
                    AnimationCurve.Linear(0f, 0f, Mathf.Max(idle.length, 1f / 60f), 1f));
                var loop = AnimationUtility.GetAnimationClipSettings(clip);
                loop.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, loop);
                Persist(clip);

                var sm = new AnimatorStateMachine { name = "GW FT Tail Idle Clock" };
                Persist(sm);
                var st = sm.AddState("Clock", new Vector3(300, 0, 0));
                if (!AssetDatabase.Contains(st)) Persist(st);
                st.motion = clip;
                st.writeDefaultValues = true;
                sm.defaultState = st;
                ctrl.AddLayer(new AnimatorControllerLayer { name = "GW Face Tracking Tail Idle Clock", defaultWeight = 1f, stateMachine = sm });
            }

            /// Combined eye look: instead of smoothing every expression and normalizing the sum, each ear/tail uses
            ///   • one smoothed X/Y pair for the gaze, played by a 2D blend tree. The raw pair comes from VRChat
            ///     (custom face tracking expressions in the prefab): ears use their own eye, X+ = in, Y+ = up;
            ///     the tail uses both eyes, X+ = right, Y+ = up.
            ///   • one smoothed value per expression, stacked on top as 1D trees: 0 = whatever is below, full = the
            ///     expression alone. Later stages win: gaze, eyes closed, smile, surprised.
            /// Blend trees like these always have a total weight of 1, so no Sum/Norm/Rest or delay stages are needed.
            /// Returns the pose motion; the smoothing motions are added to root.
            Motion CombinedChannel(GWFaceTrackingExtrasSettings s, Channel ch, string cn,
                List<(Def def, GWFaceTrackingExtrasSettings.Entry e)> active, List<ChildMotion> root, ref bool usesIdleClock)
            {
                bool tail = ch == Channel.Tail;
                float Inertia(GWFaceTrackingExtrasSettings.Entry e) =>
                    Mathf.Clamp(e.overrideInertia ? e.inertia : tail ? s.tailInertia : s.inertia, 0f, 0.99f);

                Motion rest = RestClip(s, ch);
                if (tail && s.useTailIdle && s.tailIdle != null)
                {
                    usesIdleClock = true;
                    var remainder = RestRemainder(s.restTail, s.tailIdle);
                    rest = remainder == null ? (Motion)s.tailIdle
                        : Direct("Tail idle", new List<ChildMotion> { D(s.tailIdle, OneParam), D(remainder, OneParam) });
                }

                // Response of one entry: dead zone, then curve up to strength (sign -1 = negative half of an axis)
                IEnumerable<KeyValuePair<float, Motion>> Response(GWFaceTrackingExtrasSettings.Entry e, string target, float gain, float sign)
                {
                    float dz = Mathf.Clamp(e.deadzone, 0f, 0.9f);
                    yield return Pt(sign * dz, Set(target, 0f));
                    var steps = Mathf.Abs(e.curve - 1f) < 0.001f ? new[] { 1f } : new[] { 0.25f, 0.5f, 0.75f, 1f };
                    foreach (float t in steps)
                        yield return Pt(sign * (dz + (1f - dz) * t), Set(target, sign * gain * Mathf.Pow(t, e.curve)));
                }

                // ---- gaze
                var gaze = active.Where(a => a.def.group == Group.Look || a.def.group == Group.Tail)
                    .ToDictionary(a => a.def.role, a => a.e);
                Role posX = tail ? Role.Right : Role.In, negX = tail ? Role.Left : Role.Out;

                string Axis(string axis, Role pos, Role neg)
                {
                    gaze.TryGetValue(pos, out var p); gaze.TryGetValue(neg, out var n);
                    string raw = Prefix + "Gaze/" + cn + axis, sP = Prefix + "S/Gaze" + cn + axis;
                    Param(sP);
                    if (p == null && n == null) return sP;
                    Param(raw);
                    // one smoothed value per axis → one inertia per axis (the slower of both directions)
                    float k = Mathf.Max(p != null ? Inertia(p) : 0f, n != null ? Inertia(n) : 0f);
                    var pts = new List<KeyValuePair<float, Motion>>();
                    if (n != null) pts.AddRange(Response(n, sP, Mathf.Clamp(n.strength, 0f, MaxStrength) * (1f - k), -1f));
                    if (p != null) pts.AddRange(Response(p, sP, Mathf.Clamp(p.strength, 0f, MaxStrength) * (1f - k), 1f));
                    root.Add(D(Tree1D("Input " + raw, raw, pts), OneParam));
                    if (k > 0f)
                        root.Add(D(Tree1D("Hold " + sP, sP, new[] { Pt(-MaxStrength, Set(sP, -MaxStrength * k)), Pt(MaxStrength, Set(sP, MaxStrength * k)) }), OneParam));
                    return sP;
                }

                Motion pose = rest;
                if (gaze.Count > 0)
                {
                    Motion Dir(Role r) => gaze.TryGetValue(r, out var e) ? e.clip : rest;
                    var bt = new BlendTree { name = "Gaze " + ch, blendType = BlendTreeType.SimpleDirectional2D,
                        blendParameter = Axis("X", posX, negX), blendParameterY = Axis("Y", Role.Up, Role.Down) };
                    Persist(bt);
                    ChildMotion At(Motion m, float x, float y) => new ChildMotion { motion = m, position = new Vector2(x, y), timeScale = 1f };
                    bt.children = new[] { At(rest, 0f, 0f), At(Dir(posX), 1f, 0f), At(Dir(negX), -1f, 0f), At(Dir(Role.Up), 0f, 1f), At(Dir(Role.Down), 0f, -1f) };
                    pose = bt;
                }

                // ---- expressions, lowest priority first
                void Stage(string name, GWFaceTrackingExtrasSettings.Entry e, params (string param, float weight)[] sources)
                {
                    string sP = Prefix + "S/" + name + cn;
                    Param(sP);
                    float k = Inertia(e), strength = Mathf.Clamp(e.strength, 0f, MaxStrength);
                    foreach (var (src, w) in sources)
                    {
                        Param(src);
                        root.Add(D(Tree1D($"Input {name} ← {src}", src, Response(e, sP, strength * w * (1f - k), 1f)), OneParam));
                    }
                    if (k > 0f) root.Add(D(Set(sP, k), sP)); // never negative → can weight its own hold clip
                    // Below strength 1 the full expression is a rest/clip mix, so it still replaces the gaze completely.
                    Motion full = strength >= 1f ? (Motion)e.clip
                        : Tree1D(name + " full", OneParam, new[] { Pt(0f, rest), Pt(1f / strength, e.clip) });
                    pose = Tree1D(name + " over the rest " + ch, sP, new[] { Pt(0f, pose), Pt(Mathf.Min(1f, strength), full) });
                }

                if (tail)
                {
                    if (s.tailUseEyeClosed && gaze.TryGetValue(Role.Down, out var d)) Stage("Closed", d, ("EyeClosedLeft", 0.5f), ("EyeClosedRight", 0.5f));
                    if (s.tailUseSurprised && gaze.TryGetValue(Role.Up, out var u)) Stage("Surprised", u, ("EyeWideLeft", 0.5f), ("EyeWideRight", 0.5f));
                }
                else
                    foreach (var g in new[] { Group.Closed, Group.Smile, Group.Surprised })
                        foreach (var (def, e) in active.Where(a => a.def.group == g))
                            Stage(g.ToString(), e, (def.id, 1f));
                return pose;
            }

            void BuildLayer(GWFaceTrackingExtrasSettings s, string layerName, string shortName, string enableParam, Channel[] channels)
            {
                Param(enableParam, AnimatorControllerParameterType.Bool, 1f);
                bool usesIdleClock = false;
                var root = new List<ChildMotion>();
                var zeroed = new List<string>(); // parameters only written by weighted "leaf" clips (see Zero clip below)

                foreach (var ch in channels)
                {
                    string cn = ch == Channel.Left ? "L" : ch == Channel.Right ? "R" : "T";
                    var active = window.ActiveEntries(s, ch).ToList();
                    if (active.Count == 0) continue;

                    if (s.combineEyeLook)
                    {
                        root.Add(D(CombinedChannel(s, ch, cn, active, root, ref usesIdleClock), OneParam));
                        continue;
                    }

                    string sumP = Prefix + "Sum/" + cn, normP = Prefix + "Norm/" + cn, restP = Prefix + "Rest/" + cn;
                    Param(sumP); Param(normP, def: 1f); Param(restP, def: 1f);
                    zeroed.Add(sumP);

                    // Timing: animated parameters are written at the end of a frame, so every stage reads the
                    // previous frame's values. Pose weights must all come from the same S snapshot, otherwise
                    // they add up to ≠ 1 while the ears move and Unity fills the gap with the bone's default
                    // pose (a small visible twitch). With S(t) the smoothed values of frame t, the pose of a frame
                    // reads Norm and Rest computed from ΣS(t-3); so it weights each clip by S(t-3) = SD2
                    // (S delayed twice) × Norm, multiplied directly in the pose tree (nested Direct trees).
                    //
                    // Cost:
                    //  • Linear steps (hold, sum, delay) are single AAP clips weighted directly by the source
                    //    parameter (value = weight × clip value) instead of 1D trees. Parameters written that way
                    //    are also written by one shared "Zero" clip at full weight, so they never keep a stale
                    //    value when their source weight drops to 0.
                    //  • Entries that use the same animation share one delay chain and one pose slot – e.g.
                    //    "ear up" for look up, smile and surprised is sampled once instead of three times.
                    var pose = new List<ChildMotion>();
                    bool idleLoop = ch == Channel.Tail && s.useTailIdle && s.tailIdle != null;
                    if (idleLoop)
                    {
                        // The idle loop takes the place of the rest pose; same weight, so the sum stays 1.
                        // Its playback position comes from the idle clock layer (see BuildIdleClock).
                        pose.Add(D(s.tailIdle, restP));
                        usesIdleClock = true;
                        var remainder = RestRemainder(s.restTail, s.tailIdle);
                        if (remainder != null) pose.Add(D(remainder, restP));
                    }
                    else pose.Add(D(RestClip(s, ch), restP));
                    var clipChains = new Dictionary<AnimationClip, string>(); // clip → its SD1 parameter

                    foreach (var (def, e) in active)
                    {
                        string key = def.id.Replace("/", "");
                        string sP = Prefix + "S/" + key;
                        Param(sP);
                        float baseInertia = ch == Channel.Tail ? s.tailInertia : s.inertia;
                        float k = Mathf.Clamp(e.overrideInertia ? e.inertia : baseInertia, 0f, 0.99f);
                        float str = Mathf.Clamp(e.strength, 0f, MaxStrength);
                        float dz = Mathf.Clamp(e.deadzone, 0f, 0.9f);

                        // 1) Smoothing: Σ source (dead zone + curve) * weight * strength * (1-k) ...
                        //    Below the first point a 1D tree holds the first child, so the dead zone needs no
                        //    extra point at 0; a linear response (curve = 1) needs only the end point.
                        foreach (var (src, w) in Sources(def, s))
                        {
                            Param(src); // VRChat face tracking input (only the ones actually used)
                            float gain = str * w * (1f - k);
                            var inPts = new List<KeyValuePair<float, Motion>> { Pt(dz, Set(sP, 0f)) };
                            var steps = Mathf.Abs(e.curve - 1f) < 0.001f ? new[] { 1f } : new[] { 0.25f, 0.5f, 0.75f, 1f };
                            foreach (float t in steps)
                                inPts.Add(Pt(dz + (1f - dz) * t, Set(sP, gain * Mathf.Pow(t, e.curve))));
                            root.Add(D(Tree1D($"Input {def.id} ← {src}", src, inPts), OneParam));
                        }

                        //    ... + own previous value * k   (clip S=k, weighted by S)
                        if (k > 0f) root.Add(D(Set(sP, k), sP));

                        // 2) Sum per channel   (clip Sum=1, weighted by S)
                        root.Add(D(Set(sumP, 1f), sP));

                        // 3) First delay, shared per clip: SD1(clip) = Σ S of all entries using that clip
                        if (!clipChains.TryGetValue(e.clip, out var d1P))
                        {
                            d1P = Prefix + "SD1/" + cn + clipChains.Count;
                            clipChains[e.clip] = d1P;
                            Param(d1P);
                            zeroed.Add(d1P);
                        }
                        root.Add(D(Set(d1P, 1f), sP));
                    }

                    // 4) Second delay + pose slot per clip: weight = SD2 × Norm (nested Direct trees multiply)
                    int ci = 0;
                    foreach (var kv in clipChains)
                    {
                        string d2P = Prefix + "SD2/" + cn + ci++;
                        Param(d2P);
                        zeroed.Add(d2P);
                        root.Add(D(Set(d2P, 1f), kv.Value));
                        pose.Add(D(Direct("Pose " + kv.Key.name, new List<ChildMotion> { D(kv.Key, normP) }), d2P));
                    }

                    // Norm = 1 / max(1, Sum), piecewise linear. Points grow geometrically (×1.13): the
                    // interpolation error of 1/x then stays below ~0.4 % everywhere with the fewest points.
                    var xs = new List<float> { 0f };
                    for (float x = 1f; x < 20f; x *= 1.13f) xs.Add(x);
                    xs.Add(20f);
                    root.Add(D(Tree1D("Norm " + cn, sumP, xs.Select(x => Pt(x, Set(normP, 1f / Mathf.Max(1f, x))))), OneParam));
                    // Rest = max(0, 1 - Sum)
                    root.Add(D(Tree1D("Rest " + cn, sumP, new[] { Pt(0f, Set(restP, 1f)), Pt(1f, Set(restP, 0f)) }), OneParam));

                    // 4) Pose
                    root.Add(D(Direct("Pose " + ch, pose), OneParam));
                }

                if (zeroed.Count > 0) root.Add(D(ZeroClip("GWFTE Zero " + shortName, zeroed), OneParam));
                var rootTree = Direct($"GW FT {shortName} (Direct)", root);

                var sm = new AnimatorStateMachine { name = "GW FT " + shortName };
                Persist(sm);

                // Disabled: dummy clip, Write Defaults OFF → the layer touches no real property.
                var off = sm.AddState("Disabled", new Vector3(300, 0, 0));
                if (!AssetDatabase.Contains(off)) Persist(off);
                off.motion = DummyClip();
                off.writeDefaultValues = false;

                // Active: Direct BlendTree, Write Defaults ON (required for Direct BlendTrees / AAP).
                var on = sm.AddState("Active", new Vector3(300, 120, 0));
                if (!AssetDatabase.Contains(on)) Persist(on);
                on.motion = rootTree;
                on.writeDefaultValues = true;
                if (usesIdleClock)
                {
                    Param(IdlePhaseParam);
                    on.timeParameterActive = true; // Motion Time
                    on.timeParameter = IdlePhaseParam;
                }

                sm.defaultState = off;

                float dur = Mathf.Max(0f, s.transitionTime);

                // Layer weight control: Disabled fades this layer to weight 0 → it writes nothing at all,
                // even if a build tool switches the Disabled state to Write Defaults ON.
                bool layerControl = s.useLayerControl && LayerControlType() != null;
                int layerIndex = ctrl.layers.Length; // index this layer will get below
                if (layerControl)
                {
                    AddLayerControl(off, LayerControlPlayable, layerIndex, 0f, dur);
                    AddLayerControl(on, LayerControlPlayable, layerIndex, 1f, dur);
                }
                // Off → On: enable == true AND (eye tracking == true)
                var toOn = Transition(off, on, dur);
                toOn.AddCondition(AnimatorConditionMode.If, 0f, enableParam);
                if (s.requireEyeTracking) toOn.AddCondition(AnimatorConditionMode.If, 0f, s.eyeTrackingParameter);
                // On → Off: enable == false OR eye tracking == false
                Transition(on, off, dur).AddCondition(AnimatorConditionMode.IfNot, 0f, enableParam);
                if (s.requireEyeTracking)
                    Transition(on, off, dur).AddCondition(AnimatorConditionMode.IfNot, 0f, s.eyeTrackingParameter);

                ctrl.AddLayer(new AnimatorControllerLayer
                {
                    name = layerName,
                    defaultWeight = layerControl ? 0f : 1f, // starts in Disabled anyway
                    stateMachine = sm,
                });
            }
        }
    }

    static class GWExtensions
    {
        public static void Let<TObj>(this TObj obj, Action<TObj> action) where TObj : class
        {
            if (obj != null) action(obj);
        }
    }
}
