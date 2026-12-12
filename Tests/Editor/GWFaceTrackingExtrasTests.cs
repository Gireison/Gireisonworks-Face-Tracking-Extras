// Batchmode self-test for Gireisonworks Face Tracking Extras. Not part of the distributed package.
// Expects the package folders (Editor, Face Tracking Extra, Icons) under Assets/Gireisonworks/ and the VRChat Avatars SDK.
// Run: Unity -batchmode -nographics -projectPath <project> -executeMethod Gireisonworks.FaceTrackingExtras.Tests.GWFaceTrackingExtrasTests.Run -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace Gireisonworks.FaceTrackingExtras.Tests
{
    public static class GWFaceTrackingExtrasTests
    {
        const string ClipDir = "Assets/GWTest";
        const string ControllerGuid = "306991dbbb919e14aa23d5412e7b9cfb";
        const string EarPathL = "Armature/Head/Ear_L1", EarPathR = "Armature/Head/Ear_R1", TailPath = "Armature/Hips/Tail1";
        static readonly Vector3 RestPos = new Vector3(0f, 0.1f, 0.02f);
        static int pass, fail;

        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) pass++; else fail++;
            Debug.Log($"[GWTEST] {(ok ? "PASS" : "FAIL")} {name}{(string.IsNullOrEmpty(detail) ? "" : " :: " + detail)}");
        }

        static void Section(string name, Action body)
        {
            try { body(); }
            catch (Exception e) { fail++; Debug.Log($"[GWTEST] FAIL {name} threw :: {e}"); }
        }

        public static void Run()
        {
            Debug.Log("[GWTEST] start (Unity " + Application.unityVersion + ")");
            try
            {
                GWLoc.Language = GWLanguage.English;
                if (AssetDatabase.IsValidFolder(ClipDir)) AssetDatabase.DeleteAsset(ClipDir);
                AssetDatabase.CreateFolder("Assets", "GWTest");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Section("localization", TestLocalization);
                Section("fixture", BuildClips);
                Ctx c = null;
                Section("open", () => c = Open());
                if (c != null)
                {
                    Section("autoassign", () => TestAutoAssign(c));
                    // v1.1 animator (combined eye look off)
                    c.s.combineEyeLook = false;
                    Section("build", () => TestBuild(c));
                    Section("vrcsync", () => TestVrcSync(c));
                    Section("features", () => TestFeatures(c));
                    Section("simulation", () => TestSimulation(c));
                    Section("idle", () => TestTailIdle(c));
                    // default animator since 1.2 (combined eye look on)
                    c.s.combineEyeLook = true;
                    Section("combined build", () => TestBuild(c));
                    Section("combined simulation", () => TestCombinedSimulation(c));
                    Section("combined idle", () => TestTailIdle(c));
                    Section("positions", () => TestPositions(c));
                }
            }
            catch (Exception e) { fail++; Debug.Log("[GWTEST] FAIL runner :: " + e); }
            Debug.Log($"[GWTEST] done: {pass} passed, {fail} failed");
            EditorApplication.Exit(fail > 0 ? 1 : 0);
        }

        // ------------------------------------------------------------------ reflection helpers

        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        class Ctx
        {
            public GWFaceTrackingExtrasWindow w;
            public AnimatorController ctrl;
            public GWFaceTrackingExtrasSettings s => (GWFaceTrackingExtrasSettings)Get(w, "settings");
            public VRCExpressionParameters prms;
            public VRCExpressionsMenu menu;
            public object Call(string m, params object[] a) => Invoke(w, m, a);
            public string Message => (string)Get(w, "lastMessage");
        }

        static object Get(object o, string f) => o.GetType().GetField(f, Any).GetValue(o);
        static void SetF(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);
        static object Invoke(object o, string m, params object[] a)
        {
            var mi = o.GetType().GetMethods(Any).First(x => x.Name == m && x.GetParameters().Length == a.Length);
            return mi.Invoke(mi.IsStatic ? null : o, a);
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        // ------------------------------------------------------------------ localization

        static void TestLocalization()
        {
            var dict = (Dictionary<string, string[]>)typeof(GWLoc).GetField("Strings", Any).GetValue(null);
            int bad = 0, badFmt = 0;
            var missing = new List<string>();
            foreach (var kv in dict)
            {
                if (kv.Value.Length != 5 || kv.Value.Any(string.IsNullOrEmpty)) { bad++; missing.Add(kv.Key); continue; }
                var ph = kv.Value.Select(v => string.Join(",", Regex.Matches(v, @"\{(\d+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x))).Distinct().Count();
                if (ph != 1) { badFmt++; missing.Add(kv.Key + "(format)"); }
            }
            Check("loc: every key has 5 non-empty languages", bad == 0, string.Join(", ", missing));
            Check("loc: placeholders identical in all languages", badFmt == 0, string.Join(", ", missing));

            // every T("key") used in the window exists
            var src = File.ReadAllText(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("GWFaceTrackingExtrasWindow t:MonoScript").First()));
            var used = Regex.Matches(src, "\\bT\\(\"(\\w+)\"").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            var notFound = used.Where(k => !dict.ContainsKey(k)).ToList();
            Check("loc: all keys used by the window exist", notFound.Count == 0, string.Join(", ", notFound));

            foreach (GWLanguage l in Enum.GetValues(typeof(GWLanguage)))
            {
                GWLoc.Language = l;
                Check($"loc: T() works in {l}", !string.IsNullOrEmpty(GWLoc.T("title")) && GWLoc.T("built", 1, 2, 3).Contains("3"));
            }
            GWLoc.Language = GWLanguage.English;
        }

        // ------------------------------------------------------------------ fixture

        static void Curve(AnimationClip c, string path, string prop, float v) =>
            AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop),
                new AnimationCurve(new Keyframe(0f, v), new Keyframe(1f / 60f, v)));

        static AnimationClip MakeClip(string name, string folder, params (string path, Vector3 euler)[] bones)
        {
            var c = new AnimationClip { name = name };
            foreach (var (path, e) in bones)
            {
                Curve(c, path, "localEulerAnglesRaw.x", e.x);
                Curve(c, path, "localEulerAnglesRaw.y", e.y);
                Curve(c, path, "localEulerAnglesRaw.z", e.z);
                Curve(c, path, "m_LocalPosition.x", RestPos.x);
                Curve(c, path, "m_LocalPosition.y", RestPos.y);
                Curve(c, path, "m_LocalPosition.z", RestPos.z);
            }
            AssetDatabase.CreateAsset(c, $"{folder}/{name}.anim");
            return c;
        }

        static readonly Dictionary<string, Vector3> Poses = new Dictionary<string, Vector3>
        {
            { "Rest", Vector3.zero }, { "Up", new Vector3(-40, 0, 0) }, { "Down", new Vector3(35, 0, 0) },
            { "Rot_In", new Vector3(0, 30, 0) }, { "Rot_Out", new Vector3(0, -30, 0) },
        };

        static void BuildClips()
        {
            foreach (var kv in Poses)
            {
                MakeClip($"Ear_{kv.Key}_Left", ClipDir, (EarPathL, kv.Value));
                MakeClip($"Ear_{kv.Key}_Right", ClipDir, (EarPathR, new Vector3(kv.Value.x, -kv.Value.y, kv.Value.z)));
                MakeClip($"Ear_{kv.Key}", ClipDir, (EarPathL, kv.Value), (EarPathR, kv.Value)); // combined: must never be picked
            }
            MakeClip("Tail_Rest", ClipDir, (TailPath, Vector3.zero));
            MakeClip("Tail_Left", ClipDir, (TailPath, new Vector3(0, 0, 30)));
            MakeClip("Tail_Right", ClipDir, (TailPath, new Vector3(0, 0, -30)));
            MakeClip("Tail_Up", ClipDir, (TailPath, new Vector3(-30, 0, 0)));
            MakeClip("Tail_Down", ClipDir, (TailPath, new Vector3(30, 0, 0)));
            // unrelated clip with misleading words – must not be picked
            MakeClip("Arm_Up_Left", ClipDir, ("Armature/Chest/Arm_L", new Vector3(10, 0, 0)));
            AssetDatabase.SaveAssets();
            Check("fixture: clips created", AssetDatabase.FindAssets("t:AnimationClip", new[] { ClipDir }).Length == 21);
        }

        static Ctx Open()
        {
            string ctrlPath = AssetDatabase.GUIDToAssetPath(ControllerGuid);
            Check("package: controller found by GUID", !string.IsNullOrEmpty(ctrlPath), ctrlPath);
            string folder = Path.GetDirectoryName(ctrlPath).Replace('\\', '/');
            string settingsPath = folder + "/GWFTE - Settings.asset";
            if (Load<Object>(settingsPath) != null) AssetDatabase.DeleteAsset(settingsPath);

            var c = new Ctx { w = ScriptableObject.CreateInstance<GWFaceTrackingExtrasWindow>() }; // OnEnable loads controller + settings
            c.ctrl = (AnimatorController)Get(c.w, "controller");
            Check("open: window picks the shipped controller", c.ctrl != null && AssetDatabase.GetAssetPath(c.ctrl) == ctrlPath);
            Check("open: settings asset created next to controller", Load<GWFaceTrackingExtrasSettings>(settingsPath) != null);
            c.prms = c.s.expressionParameters as VRCExpressionParameters;
            c.menu = c.s.expressionsMenu as VRCExpressionsMenu;
            Check("open: expression parameters found", c.prms != null && c.prms.name == "GWFTE - Parameters");
            Check("open: expressions menu found", c.menu != null && c.menu.name == "GWFTE - Menu");
            Check("open: ear icon found", c.s.earMenuIcon != null && c.s.earMenuIcon.name == "icon-cat-ears");
            Check("open: tail icon found", c.s.tailMenuIcon != null && c.s.tailMenuIcon.name == "icon-cat-tail");
            Check("open: combined eye look on by default", c.s.combineEyeLook);
            Check("open: 18 entries", c.s.entries.Count == 18, c.s.entries.Count.ToString());
            return c;
        }

        // ------------------------------------------------------------------ auto assignment

        static string ClipOf(Ctx c, string id) => c.s.entries.First(e => e.parameter == id).clip?.name ?? "<none>";

        static void TestAutoAssign(Ctx c)
        {
            var s = c.s;
            Check("auto: rest left", s.restLeft?.name == "Ear_Rest_Left", s.restLeft?.name);
            Check("auto: rest right", s.restRight?.name == "Ear_Rest_Right", s.restRight?.name);
            var expect = new Dictionary<string, string>
            {
                { "EyeLookOutLeft", "Ear_Rot_Out_Left" }, { "EyeLookInLeft", "Ear_Rot_In_Left" },
                { "EyeLookUpLeft", "Ear_Up_Left" }, { "EyeLookDownLeft", "Ear_Down_Left" },
                { "EyeClosedLeft", "Ear_Down_Left" }, { "MouthCornerPullLeft", "Ear_Up_Left" }, { "EyeWideLeft", "Ear_Up_Left" },
                { "EyeLookOutRight", "Ear_Rot_Out_Right" }, { "EyeLookInRight", "Ear_Rot_In_Right" },
                { "EyeLookUpRight", "Ear_Up_Right" }, { "EyeLookDownRight", "Ear_Down_Right" },
                { "EyeClosedRight", "Ear_Down_Right" }, { "MouthCornerPullRight", "Ear_Up_Right" }, { "EyeWideRight", "Ear_Up_Right" },
            };
            foreach (var kv in expect) Check($"auto: {kv.Key} → {kv.Value}", ClipOf(c, kv.Key) == kv.Value, ClipOf(c, kv.Key));
            Check("auto: tail untouched while tail is off", s.restTail == null && ClipOf(c, "Tail/Left") == "<none>");

            s.useTail = true;
            c.Call("AutoAssign", false);
            Check("auto: tail rest", s.restTail?.name == "Tail_Rest", s.restTail?.name);
            foreach (var r in new[] { "Left", "Right", "Up", "Down" })
                Check($"auto: Tail/{r} → Tail_{r}", ClipOf(c, "Tail/" + r) == "Tail_" + r, ClipOf(c, "Tail/" + r));

            // manual override survives "fill empty"
            var manual = Load<AnimationClip>(ClipDir + "/Ear_Down_Left.anim");
            s.entries.First(e => e.parameter == "EyeWideLeft").clip = manual;
            c.Call("AutoAssign", false);
            Check("auto: fill-empty keeps manual override", ClipOf(c, "EyeWideLeft") == "Ear_Down_Left");
            c.Call("AutoAssign", true);
            Check("auto: search-all restores best match", ClipOf(c, "EyeWideLeft") == "Ear_Up_Left");

            var problems = (List<string>)c.Call("Validate");
            Check("validate: no problems with full assignment", problems.Count == 0, string.Join(" | ", problems));
        }

        // ------------------------------------------------------------------ build

        static IEnumerable<BlendTree> Trees(Motion m)
        {
            if (!(m is BlendTree bt)) yield break;
            yield return bt;
            foreach (var ch in bt.children) foreach (var t in Trees(ch.motion)) yield return t;
        }

        static AnimatorState State(AnimatorControllerLayer l, string name) =>
            l.stateMachine.states.Select(x => x.state).FirstOrDefault(x => x.name == name);

        static void TestBuild(Ctx c)
        {
            var s = c.s;
            s.useLayerControl = true;
            string guidBefore = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c.ctrl));
            bool comb = s.combineEyeLook;
            string M(string n) => (comb ? "combined " : "") + n;
            c.Call("Build");
            var ctrl = c.ctrl;
            Check("build: message reports success", c.Message != null && c.Message.StartsWith("Controller built"), c.Message);
            Check("build: controller GUID unchanged", AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(ctrl)) == guidBefore);
            Check("build: 3 layers (base + ears + tail)", ctrl.layers.Length == 3, string.Join(", ", ctrl.layers.Select(l => l.name)));
            if (ctrl.layers.Length != 3) return;
            Check("build: base layer empty", ctrl.layers[0].stateMachine.states.Length == 0);

            for (int li = 1; li < 3; li++)
            {
                var layer = ctrl.layers[li];
                string ln = layer.name;
                Check($"build[{ln}]: default weight 0 (layer control)", layer.defaultWeight == 0f);
                var off = State(layer, "Disabled");
                var on = State(layer, "Active");
                Check($"build[{ln}]: Disabled + Active states", off != null && on != null);
                if (off == null || on == null) continue;
                Check($"build[{ln}]: Disabled is default", layer.stateMachine.defaultState == off);
                Check($"build[{ln}]: Disabled WD off", !off.writeDefaultValues);
                Check($"build[{ln}]: Active WD on", on.writeDefaultValues);
                var dummyBindings = off.motion is AnimationClip dc ? AnimationUtility.GetCurveBindings(dc) : new EditorCurveBinding[0];
                Check($"build[{ln}]: Disabled plays only the dummy path",
                    dummyBindings.Length == 1 && dummyBindings[0].path == "__GWFTE_Disabled_Dummy__");
                Check($"build[{ln}]: Active is a Direct BlendTree", on.motion is BlendTree bt && bt.blendType == BlendTreeType.Direct);

                var lcOff = off.behaviours.FirstOrDefault(b => b.GetType().Name == "VRCAnimatorLayerControl");
                var lcOn = on.behaviours.FirstOrDefault(b => b.GetType().Name == "VRCAnimatorLayerControl");
                Check($"build[{ln}]: layer control on both states", lcOff != null && lcOn != null);
                if (lcOff != null && lcOn != null)
                {
                    var so = new SerializedObject(lcOff); var so2 = new SerializedObject(lcOn);
                    Check($"build[{ln}]: Disabled → layer {li} weight 0",
                        so.FindProperty("layer").intValue == li && so.FindProperty("goalWeight").floatValue == 0f);
                    Check($"build[{ln}]: Active → layer {li} weight 1",
                        so2.FindProperty("layer").intValue == li && so2.FindProperty("goalWeight").floatValue == 1f);
                    var pl = so.FindProperty("playable");
                    Check($"build[{ln}]: playable FX", pl.enumNames[pl.enumValueIndex] == "FX", pl.enumNames[pl.enumValueIndex]);
                }

                var toOn = off.transitions.FirstOrDefault(t => t.destinationState == on);
                Check($"build[{ln}]: Off→On needs enable AND eye tracking",
                    toOn != null && toOn.conditions.Length == 2 && toOn.conditions.All(x => x.mode == AnimatorConditionMode.If)
                    && toOn.conditions.Any(x => x.parameter == "UserEyeTracking"));
                var toOff = on.transitions.Where(t => t.destinationState == off).ToList();
                Check($"build[{ln}]: On→Off on enable OR eye tracking false",
                    toOff.Count == 2 && toOff.All(t => t.conditions.Length == 1 && t.conditions[0].mode == AnimatorConditionMode.IfNot));

                // every motion of the tree is stored inside the controller asset
                var trees = Trees(on.motion).ToList();
                var clips = trees.SelectMany(t => t.children).Select(x => x.motion).OfType<AnimationClip>().ToList();
                Check($"build[{ln}]: all trees persisted", trees.All(AssetDatabase.Contains));
                Check($"build[{ln}]: all clips persisted or user assets", clips.All(AssetDatabase.Contains));
                var root = (BlendTree)on.motion;
                Check($"build[{ln}]: every root child has a weight parameter", root.children.All(x => !string.IsNullOrEmpty(x.directBlendParameter)));
                if (comb)
                {
                    var gazeTrees = Trees(on.motion).Where(t => t.name.StartsWith("Gaze ")).ToList();
                    Check(M($"build[{ln}]: one 2D gaze tree per channel"), gazeTrees.Count == (li == 1 ? 2 : 1)
                        && gazeTrees.All(t => t.blendType == BlendTreeType.SimpleDirectional2D && t.children.Length == 5), gazeTrees.Count.ToString());
                    continue;
                }
                var zero = root.children.FirstOrDefault(x => x.motion is AnimationClip zc && zc.name.StartsWith("GWFTE Zero"));
                Check($"build[{ln}]: zero clip at full weight", zero.motion != null && zero.directBlendParameter == "GWFTE/One");
                var weighted = root.children.Where(x => x.directBlendParameter != "GWFTE/One")
                    .SelectMany(x => x.motion is AnimationClip ac ? AnimationUtility.GetCurveBindings(ac).Select(bd => bd.propertyName)
                        : Trees(x.motion).SelectMany(t => t.children).Select(y => y.motion).OfType<AnimationClip>().SelectMany(ac => AnimationUtility.GetCurveBindings(ac).Select(bd => bd.propertyName)))
                    .Where(n => !n.StartsWith("GWFTE/S/")).Distinct().ToList(); // S is always written by its input trees
                var zeroed = zero.motion is AnimationClip zclip ? AnimationUtility.GetCurveBindings(zclip).Select(bd => bd.propertyName).ToList() : new List<string>();
                var stale = weighted.Except(zeroed).ToList();
                Check($"build[{ln}]: every directly weighted parameter is also zeroed", stale.Count == 0, string.Join(", ", stale));
                var poseTrees = root.children.Select(x => x.motion).OfType<BlendTree>().Where(t => t.name.StartsWith("Pose ")).ToList();
                Check($"build[{ln}]: pose tree per channel", poseTrees.Count == (li == 1 ? 2 : 1), poseTrees.Count.ToString());
            }

            var p = ctrl.parameters.ToDictionary(x => x.name);
            Check("build: GWFTE/One default 1", p.TryGetValue("GWFTE/One", out var one) && one.defaultFloat == 1f);
            Check("build: UserEyeTracking bool", p.TryGetValue("UserEyeTracking", out var et) && et.type == AnimatorControllerParameterType.Bool);
            Check("build: ear enable bool default true", p.TryGetValue("GWFTE/EnableEarTracking", out var ee) && ee.type == AnimatorControllerParameterType.Bool && ee.defaultBool);
            Check("build: tail enable bool default true", p.TryGetValue("GWFTE/EnableTailTracking", out var te) && te.type == AnimatorControllerParameterType.Bool && te.defaultBool);
            var inputs = comb ? new[] { "GWFTE/Gaze/LX", "GWFTE/Gaze/LY", "GWFTE/Gaze/RX", "GWFTE/Gaze/RY", "GWFTE/Gaze/TX", "GWFTE/Gaze/TY",
                    "EyeClosedLeft", "EyeWideRight", "MouthCornerPullLeft" }
                : new[] { "EyeLookOutLeft", "EyeLookUpRight", "EyeClosedLeft", "EyeWideRight", "MouthCornerPullLeft" };
            foreach (var input in inputs)
                Check(M($"build: input {input} float"), p.TryGetValue(input, out var ip) && ip.type == AnimatorControllerParameterType.Float);
            if (comb)
            {
                Check("combined build: raw eye look not used", !p.Keys.Any(n => n.StartsWith("EyeLook")), string.Join(", ", p.Keys.Where(n => n.StartsWith("EyeLook"))));
                Check("combined build: no normalization stages", !p.Keys.Any(n => n.StartsWith("GWFTE/Norm/") || n.StartsWith("GWFTE/SD")));
            }

            // rebuilding does not leak sub-assets
            int subs = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(ctrl)).Length;
            c.Call("Build");
            int subs2 = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(ctrl)).Length;
            Check("build: rebuild keeps sub-asset count stable", subs == subs2, $"{subs} → {subs2}");

            // after a reimport the controller is still intact (everything was saved to disk)
            AssetDatabase.SaveAssets();
            string path = AssetDatabase.GetAssetPath(ctrl);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var reloaded = Load<AnimatorController>(path);
            Check("build: reimported controller has 3 layers", reloaded != null && reloaded.layers.Length == 3);
            Check("build: reimported Active motion intact",
                reloaded != null && reloaded.layers.Length == 3 && State(reloaded.layers[1], "Active")?.motion is BlendTree);
            c.ctrl = reloaded;
            SetF(c.w, "controller", reloaded);
        }

        // ------------------------------------------------------------------ VRChat assets

        static VRCExpressionsMenu.Control Toggle(Ctx c, string param) => c.menu.controls.FirstOrDefault(x => x.parameter?.name == param);

        static void TestVrcSync(Ctx c)
        {
            var s = c.s;
            var tailP = c.prms.FindParameter("GWFTE/EnableTailTracking");
            Check("sync: tail parameter added", tailP != null);
            if (tailP != null)
                Check("sync: tail parameter bool/synced/saved/default 1",
                    tailP.valueType == VRCExpressionParameters.ValueType.Bool && tailP.networkSynced && tailP.saved && tailP.defaultValue == 1f);
            var ear = Toggle(c, "GWFTE/EnableEarTracking");
            var tail = Toggle(c, "GWFTE/EnableTailTracking");
            Check("sync: ear toggle present", ear != null && ear.type == VRCExpressionsMenu.Control.ControlType.Toggle);
            Check("sync: tail toggle present", tail != null && tail.type == VRCExpressionsMenu.Control.ControlType.Toggle && tail.name == s.tailMenuName);
            Check("sync: ear toggle icon", ear?.icon != null && ear.icon.name == "icon-cat-ears");
            Check("sync: tail toggle icon", tail?.icon != null && tail.icon.name == "icon-cat-tail");
            Check("sync: no duplicate toggles", c.menu.controls.Count == 2, c.menu.controls.Count.ToString());

            // rename the tail parameter → old one removed, new one added
            s.tailEnableParameter = "GWFTE/TailOn";
            c.Call("Build");
            Check("sync: renamed tail param replaces old one",
                c.prms.FindParameter("GWFTE/EnableTailTracking") == null && c.prms.FindParameter("GWFTE/TailOn") != null);
            Check("sync: renamed tail toggle replaces old one",
                Toggle(c, "GWFTE/EnableTailTracking") == null && Toggle(c, "GWFTE/TailOn") != null && c.menu.controls.Count == 2);

            // tail off → no tail parameter and no tail menu entry at all
            s.useTail = false;
            c.Call("Build");
            Check("sync: tail off removes parameter", c.prms.FindParameter("GWFTE/TailOn") == null && c.prms.FindParameter("GWFTE/EnableTailTracking") == null);
            Check("sync: tail off removes toggle", c.menu.controls.Count == 1 && Toggle(c, "GWFTE/EnableEarTracking") != null);
            Check("sync: tail off → controller without tail layer", c.ctrl.layers.Length == 2);

            // swapped icon is applied to the existing toggle
            var other = s.tailMenuIcon;
            s.earMenuIcon = other;
            c.Call("Build");
            Check("sync: changed icon updates existing toggle", Toggle(c, "GWFTE/EnableEarTracking")?.icon == other);
            s.earMenuIcon = Load<Texture2D>(AssetDatabase.GUIDToAssetPath("936f17357de35bcaa9c06bba89234d8c"));

            // back to the shipped state
            s.useTail = true;
            s.tailEnableParameter = "GWFTE/EnableTailTracking";
            c.Call("Build");
            Check("sync: shipped state restored", c.menu.controls.Count == 2 && c.prms.FindParameter("GWFTE/EnableTailTracking") != null
                && Toggle(c, "GWFTE/EnableEarTracking")?.icon?.name == "icon-cat-ears");
        }

        // ------------------------------------------------------------------ feature toggles

        static void TestFeatures(Ctx c)
        {
            var s = c.s;
            s.useSurprised = false; s.useEyeClosed = false; s.requireEyeTracking = false; s.tailUseSurprised = false;
            c.Call("Build");
            var names = c.ctrl.parameters.Select(p => p.name).ToList();
            Check("features: surprised off → no EyeWide inputs", !names.Any(n => n.StartsWith("EyeWide")));
            Check("features: eyes closed off → no EyeClosed inputs", !names.Any(n => n.StartsWith("EyeClosed")));
            Check("features: eye tracking off → no UserEyeTracking", !names.Contains("UserEyeTracking"));
            var on = State(c.ctrl.layers[1], "Active");
            var off = State(c.ctrl.layers[1], "Disabled");
            Check("features: eye tracking off → single enable condition",
                off.transitions.First(t => t.destinationState == on).conditions.Length == 1 && on.transitions.Length == 1);

            s.useEyeLook = false; s.useSmile = false;
            var problems = (List<string>)c.Call("Validate");
            Check("features: all ear features off but tail on is valid", problems.Count == 0, string.Join(" | ", problems));
            s.useTail = false;
            problems = (List<string>)c.Call("Validate");
            Check("features: nothing selected is reported", problems.Count > 0);

            s.useEyeLook = s.useSmile = s.useSurprised = s.useEyeClosed = s.requireEyeTracking = s.tailUseSurprised = s.useTail = true;
            s.useLayerControl = false;
            c.Call("Build");
            Check("features: without layer control no base layer, weight 1",
                c.ctrl.layers.Length == 2 && c.ctrl.layers.All(l => l.defaultWeight == 1f)
                && c.ctrl.layers.All(l => l.stateMachine.states.All(x => x.state.behaviours.Length == 0)));
        }

        // ------------------------------------------------------------------ runtime simulation (no layer control, Unity can't run VRC behaviours)

        static void TestSimulation(Ctx c)
        {
            var root = new GameObject("Avatar");
            Transform Bone(string path)
            {
                Transform t = root.transform;
                foreach (var part in path.Split('/'))
                {
                    var ch = t.Find(part);
                    if (ch == null) { ch = new GameObject(part).transform; ch.SetParent(t, false); }
                    t = ch;
                }
                t.localPosition = new Vector3(0.5f, 0.5f, 0.5f); // differs from the clips on purpose
                return t;
            }
            var earL = Bone(EarPathL); var earR = Bone(EarPathR); var tail = Bone(TailPath);

            // A lower "viseme" layer that also moves the left ear (pitch 12) – the ears layer must only
            // override it while active. Inserted below the generated layers (index 0).
            var visemeClip = new AnimationClip { name = "Test Viseme" };
            Curve(visemeClip, EarPathL, "localEulerAnglesRaw.x", 12f);
            Curve(visemeClip, EarPathL, "localEulerAnglesRaw.y", 0f);
            Curve(visemeClip, EarPathL, "localEulerAnglesRaw.z", 0f);
            AssetDatabase.AddObjectToAsset(visemeClip, c.ctrl);
            var vsm = new AnimatorStateMachine { name = "Test Viseme" };
            AssetDatabase.AddObjectToAsset(vsm, c.ctrl);
            var vst = vsm.AddState("Viseme"); vst.motion = visemeClip; vst.writeDefaultValues = true;
            var generated = c.ctrl.layers;
            c.ctrl.layers = new[] { new AnimatorControllerLayer { name = "Test Viseme", defaultWeight = 1f, stateMachine = vsm } }.Concat(generated).ToArray();
            int earsLayer = 1;

            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = c.ctrl;
            anim.Rebind();

            void Step(int frames) { for (int i = 0; i < frames; i++) anim.Update(1f / 60f); }
            float Pitch(Transform t) { float x = t.localEulerAngles.x; return x > 180 ? x - 360 : x; }
            float Yaw(Transform t) { float y = t.localEulerAngles.y; return y > 180 ? y - 360 : y; }
            // effective pose weights of a channel: rest + Σ (delayed S per clip) × Norm
            float WeightSum(string ch) => anim.GetFloat("GWFTE/Rest/" + ch) + anim.GetFloat("GWFTE/Norm/" + ch)
                * anim.parameters.Where(p => p.name.StartsWith("GWFTE/SD2/" + ch)).Sum(p => anim.GetFloat(p.name));
            float maxPosErr = 0f; string maxPosAt = "";
            int frame = 0; string phase = "start";
            void TrackPos()
            {
                frame++;
                foreach (var t in new[] { earL, earR, tail })
                {
                    float err = (t.localPosition - RestPos).magnitude;
                    if (err > maxPosErr)
                    {
                        maxPosErr = err;
                        string ch = t == earL ? "L" : t == earR ? "R" : "T";
                        float w = WeightSum(ch);
                        maxPosAt = $"{t.name} in '{phase}' frame {frame}: pos {t.localPosition.ToString("F3")}, weight sum {w:F3}, Sum {anim.GetFloat("GWFTE/Sum/" + ch):F3}, Norm {anim.GetFloat("GWFTE/Norm/" + ch):F3}";
                    }
                }
            }

            anim.SetBool("UserEyeTracking", true);
            Step(30);
            TrackPos();
            Check("sim: active with all inputs 0 → rest pose", Mathf.Abs(Pitch(earL)) < 0.5f && Mathf.Abs(Yaw(earL)) < 0.5f, $"pitch {Pitch(earL):F2} yaw {Yaw(earL):F2}");
            Check("sim: rest weight 1", Mathf.Abs(anim.GetFloat("GWFTE/Rest/L") - 1f) < 0.01f, anim.GetFloat("GWFTE/Rest/L").ToString("F3"));

            // surprised: left eye wide → left ear up, right ear stays
            phase = "eye wide";
            anim.SetFloat("EyeWideLeft", 1f);
            float first = 0f;
            for (int i = 0; i < 240; i++) { Step(1); TrackPos(); if (i == 2) first = Pitch(earL); }
            float up = Pitch(earL);
            Check("sim: eye wide raises left ear", up < -20f, $"pitch {up:F2}");
            Check("sim: inertia – ear does not jump instantly", Mathf.Abs(first) < Mathf.Abs(up) * 0.5f, $"after 3 frames {first:F2} vs {up:F2}");
            Check("sim: never past the Up pose", up >= -40.5f, $"pitch {up:F2}");
            Check("sim: right ear unaffected", Mathf.Abs(Pitch(earR)) < 0.5f, $"pitch {Pitch(earR):F2}");
            float sumW = WeightSum("L");
            Check("sim: weights of left ear add up to 1", Mathf.Abs(sumW - 1f) < 0.02f, sumW.ToString("F3"));
            Check("sim: shared clips → one pose slot per clip (4 per ear)",
                anim.parameters.Count(p => p.name.StartsWith("GWFTE/SD2/L")) == 4, anim.parameters.Count(p => p.name.StartsWith("GWFTE/SD2/L")).ToString());

            // several inputs at once must not overshoot (normalization)
            phase = "combined";
            anim.SetFloat("EyeLookUpLeft", 1f); anim.SetFloat("MouthCornerPullLeft", 1f); anim.SetFloat("EyeLookOutLeft", 1f);
            for (int i = 0; i < 240; i++) { Step(1); TrackPos(); }
            Check("sim: combined inputs stay within the poses", Pitch(earL) >= -40.5f && Mathf.Abs(Yaw(earL)) <= 30.5f, $"pitch {Pitch(earL):F2} yaw {Yaw(earL):F2}");
            Check("sim: Norm < 1 when inputs exceed 1", anim.GetFloat("GWFTE/Norm/L") < 0.99f, anim.GetFloat("GWFTE/Norm/L").ToString("F3"));

            // back to rest: the ear has to return exactly (no sticking out)
            phase = "back to rest";
            foreach (var n in new[] { "EyeWideLeft", "EyeLookUpLeft", "MouthCornerPullLeft", "EyeLookOutLeft" }) anim.SetFloat(n, 0f);
            for (int i = 0; i < 600; i++) { Step(1); TrackPos(); }
            Check("sim: returns to rest pose", Mathf.Abs(Pitch(earL)) < 0.5f && Mathf.Abs(Yaw(earL)) < 0.5f, $"pitch {Pitch(earL):F2} yaw {Yaw(earL):F2}");
            Check("sim: position never leaves the rest position", maxPosErr < 0.002f, $"max error {maxPosErr:F4} – {maxPosAt}");

            // tail follows the gaze
            anim.SetFloat("EyeLookOutLeft", 1f); anim.SetFloat("EyeLookInRight", 1f);
            Step(300);
            float roll = tail.localEulerAngles.z > 180 ? tail.localEulerAngles.z - 360 : tail.localEulerAngles.z;
            Check("sim: gaze left swings the tail left", roll > 10f, $"roll {roll:F2}");
            anim.SetFloat("EyeLookOutLeft", 0f); anim.SetFloat("EyeLookInRight", 0f);

            // disabling: Active → Disabled; the layer then writes nothing
            anim.SetFloat("EyeWideLeft", 1f);
            Step(240);
            Check("sim: active layer overrides the viseme layer", Pitch(earL) < -20f, $"pitch {Pitch(earL):F2}");
            anim.SetBool("GWFTE/EnableEarTracking", false);
            Step(30);
            Check("sim: toggle off → Disabled state", anim.GetCurrentAnimatorStateInfo(earsLayer).IsName("Disabled"));
            Check("sim: disabled layer lets the viseme layer move the ear", Mathf.Abs(Pitch(earL) - 12f) < 0.5f, $"pitch {Pitch(earL):F2}");
            anim.SetBool("GWFTE/EnableEarTracking", true);
            anim.SetBool("UserEyeTracking", false);
            Step(30);
            Check("sim: no eye tracking → Disabled", anim.GetCurrentAnimatorStateInfo(earsLayer).IsName("Disabled"));

            Object.DestroyImmediate(root);
            c.ctrl.layers = generated;
            Object.DestroyImmediate(visemeClip, true);
            Object.DestroyImmediate(vsm, true);
        }

        // ------------------------------------------------------------------ combined eye look simulation
        // VRChat computes the GWFTE/Gaze/* pairs from the prefab's custom expressions; here they are set directly.

        static void TestCombinedSimulation(Ctx c)
        {
            c.s.useLayerControl = false;
            c.Call("Build");
            var root = new GameObject("Combined Avatar");
            Transform Bone(string path)
            {
                Transform t = root.transform;
                foreach (var part in path.Split('/'))
                {
                    var ch = t.Find(part);
                    if (ch == null) { ch = new GameObject(part).transform; ch.SetParent(t, false); }
                    t = ch;
                }
                t.localPosition = new Vector3(0.5f, 0.5f, 0.5f);
                return t;
            }
            var earL = Bone(EarPathL); var earR = Bone(EarPathR); var tail = Bone(TailPath);
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = c.ctrl;
            anim.Rebind();
            float A(float v) => v > 180 ? v - 360 : v;
            float Pitch(Transform t) => A(t.localEulerAngles.x);
            float Yaw(Transform t) => A(t.localEulerAngles.y);
            float Roll(Transform t) => A(t.localEulerAngles.z);
            float posErr = 0f;
            void Step(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    anim.Update(1f / 60f);
                    foreach (var t in new[] { earL, earR, tail }) posErr = Mathf.Max(posErr, (t.localPosition - RestPos).magnitude);
                }
            }
            var used = new[] { "GWFTE/Gaze/LX", "GWFTE/Gaze/LY", "GWFTE/Gaze/RX", "GWFTE/Gaze/RY", "GWFTE/Gaze/TX", "GWFTE/Gaze/TY",
                "EyeClosedLeft", "EyeClosedRight", "EyeWideLeft", "EyeWideRight", "MouthCornerPullLeft", "MouthCornerPullRight" };
            void Reset() { foreach (var n in used) anim.SetFloat(n, 0f); Step(600); }
            string Ear(Transform t) => $"pitch {Pitch(t):F2} yaw {Yaw(t):F2}";

            anim.SetBool("UserEyeTracking", true);
            Step(30);
            posErr = 0f; // ignore the fade-in from Disabled
            Check("csim: all inputs 0 → rest pose", Mathf.Abs(Pitch(earL)) < 0.5f && Mathf.Abs(Yaw(earL)) < 0.5f && Mathf.Abs(Roll(tail)) < 0.5f, Ear(earL));

            // each ear follows its own eye
            anim.SetFloat("GWFTE/Gaze/LX", 1f);
            Step(3); float early = Yaw(earL);
            Step(300);
            Check("csim: left eye in → left ear rotates in", Yaw(earL) > 20f && Yaw(earL) < 30.5f, Ear(earL));
            Check("csim: inertia – ear does not jump instantly", Mathf.Abs(early) < Yaw(earL) * 0.5f, $"after 3 frames {early:F2}");
            Check("csim: right ear ignores the left eye", Mathf.Abs(Yaw(earR)) < 0.5f, Ear(earR));
            anim.SetFloat("GWFTE/Gaze/RX", 1f);
            Step(300);
            Check("csim: cross-eyed → both ears in", Yaw(earL) > 20f && Yaw(earR) < -20f, Ear(earL) + " / " + Ear(earR));
            Reset();

            // priorities: surprised > smile > eyes closed > gaze
            anim.SetFloat("GWFTE/Gaze/LY", -1f); anim.SetFloat("EyeWideLeft", 1f);
            Step(300);
            Check("csim: surprised beats looking down", Pitch(earL) < -35f && Pitch(earL) >= -40.5f, Ear(earL));
            Reset();
            anim.SetFloat("GWFTE/Gaze/LX", 1f); anim.SetFloat("EyeClosedLeft", 1f);
            Step(300);
            Check("csim: eyes closed replaces the gaze", Pitch(earL) > 10f && Mathf.Abs(Yaw(earL)) < 1f, Ear(earL));
            anim.SetFloat("MouthCornerPullLeft", 1f);
            Step(300);
            Check("csim: smile beats eyes closed", Pitch(earL) < -10f && Mathf.Abs(Yaw(earL)) < 1f, Ear(earL)); // fixture: smile → Ear_Up
            anim.SetFloat("EyeWideLeft", 1f); anim.SetFloat("GWFTE/Gaze/LY", -1f);
            Step(300);
            Check("csim: everything at once → surprised", Pitch(earL) < -35f && Mathf.Abs(Yaw(earL)) < 1f, Ear(earL));
            Reset();

            // tail: combined gaze, surprise overrides it
            anim.SetFloat("GWFTE/Gaze/TX", -1f);
            Step(300);
            Check("csim: gaze left swings the tail left", Roll(tail) > 10f, $"roll {Roll(tail):F2}");
            anim.SetFloat("EyeWideLeft", 1f); anim.SetFloat("EyeWideRight", 1f);
            Step(300);
            Check("csim: surprise overrides the tail gaze", Pitch(tail) < -20f && Mathf.Abs(Roll(tail)) < 1f, $"pitch {Pitch(tail):F2} roll {Roll(tail):F2}");
            Reset();

            // random input: never past the poses, position never leaves the rest position (weights add up to 1)
            var rnd = new System.Random(7);
            for (int i = 0; i < 40; i++)
            {
                foreach (var n in used) anim.SetFloat(n, n.Contains("Gaze") ? (float)rnd.NextDouble() * 2f - 1f : (float)rnd.NextDouble());
                Step(15);
                Check($"csim: random input {i} within the poses", Pitch(earL) >= -40.5f && Pitch(earL) <= 35.5f && Mathf.Abs(Yaw(earL)) <= 30.5f, Ear(earL));
            }
            Reset();
            Check("csim: returns to rest pose", Mathf.Abs(Pitch(earL)) < 0.5f && Mathf.Abs(Yaw(earL)) < 0.5f && Mathf.Abs(Roll(tail)) < 0.5f, Ear(earL));
            Check("csim: position never leaves the rest position", posErr < 0.002f, posErr.ToString("F4"));

            anim.SetBool("GWFTE/EnableEarTracking", false);
            Step(30);
            Check("csim: toggle off → Disabled state", anim.GetCurrentAnimatorStateInfo(0).IsName("Disabled"));
            Object.DestroyImmediate(root);
        }

        // ------------------------------------------------------------------ looping tail idle

        static void TestTailIdle(Ctx c)
        {
            const float Len = 2f;
            var s = c.s;
            Check("idle: off by default", !s.useTailIdle);
            c.Call("Build");
            string Dump() => string.Join("\n", c.ctrl.layers.SelectMany(l => Trees(State(l, "Active").motion)).SelectMany(t => t.children)
                .Select(x => $"{x.motion.name}|{x.directBlendParameter}|{x.timeScale}"));
            string plain = Dump();
            int plainAssets = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(c.ctrl)).Length;

            s.useTailIdle = true;
            Check("idle: missing clip is reported", ((List<string>)c.Call("Validate")).Contains(GWLoc.T("errTailIdle")));

            // not set to loop, no position curves, sways 0 → 20 → 0 degrees
            var idle = new AnimationClip { name = "Tail_Idle" };
            Curve(idle, TailPath, "localEulerAnglesRaw.x", 0f);
            Curve(idle, TailPath, "localEulerAnglesRaw.y", 0f);
            AnimationUtility.SetEditorCurve(idle, EditorCurveBinding.FloatCurve(TailPath, typeof(Transform), "localEulerAnglesRaw.z"),
                new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(Len / 2, 20f), new Keyframe(Len, 0f)));
            AssetDatabase.CreateAsset(idle, ClipDir + "/Tail_Idle.anim");
            s.tailIdle = idle;
            Check("idle: valid once assigned", ((List<string>)c.Call("Validate")).Count == 0);
            c.Call("AutoAssign", true);
            Check("idle: not picked as rest pose", s.restTail.name == "Tail_Rest", s.restTail.name);
            s.useLayerControl = true;
            c.Call("Build");
            Check("idle: works with layer control", c.ctrl.layers.Length == 4 && c.ctrl.layers[3].defaultWeight == 1f);
            s.useLayerControl = false;
            c.Call("Build");
            Check("idle: controller built", c.Message.StartsWith("Controller built"), c.Message);
            Check("idle: user clip not modified", !AnimationUtility.GetAnimationClipSettings(idle).loopTime);
            int n1 = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(c.ctrl)).Length;
            c.Call("Build");
            Check("idle: rebuild leaks no sub-assets", AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(c.ctrl)).Length == n1);

            var root = new GameObject("Idle Avatar");
            Transform tail = root.transform;
            foreach (var part in TailPath.Split('/')) { var ch = new GameObject(part).transform; ch.SetParent(tail, false); tail = ch; }
            tail.localPosition = new Vector3(0.5f, 0.5f, 0.5f);
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = c.ctrl;
            anim.Rebind();
            float Roll() { float z = tail.localEulerAngles.z; return z > 180 ? z - 360 : z; }
            float posErr = 0f;
            List<float> Record(int frames)
            {
                var l = new List<float>();
                for (int i = 0; i < frames; i++) { anim.Update(1f / 60f); l.Add(Roll()); posErr = Mathf.Max(posErr, (tail.localPosition - RestPos).magnitude); }
                return l;
            }
            // counts full swings: upward crossings of the middle
            int Swings(List<float> v) { float mid = (v.Min() + v.Max()) / 2; return Enumerable.Range(1, v.Count - 1).Count(i => v[i - 1] < mid && v[i] >= mid); }

            anim.SetBool("UserEyeTracking", true);
            Record(120); posErr = 0f;
            var r = Record(1200); // 20 s = 10 loops
            Check("idle: full swing at rest", r.Min() < 1f && r.Max() > 19f && r.Max() < 20.5f, $"{r.Min():F2}..{r.Max():F2}");
            Check("idle: loops at the original speed", Swings(r) == 10, $"{Swings(r)} loops in 20 s (expected 10)");
            Check("idle: uncovered rest values kept", posErr < 0.002f, posErr.ToString("F4"));

            // partly looking up: idle continues at the same speed with less amplitude
            bool comb = s.combineEyeLook;
            void LookUp(float v) { if (comb) anim.SetFloat("GWFTE/Gaze/TY", v); else { anim.SetFloat("EyeLookUpLeft", v); anim.SetFloat("EyeLookUpRight", v); } }
            LookUp(0.6f);
            Record(400);
            var partly = Record(1200);
            Check("idle: same speed while partly looking", Swings(partly) == 10, $"{Swings(partly)} loops in 20 s");
            Check("idle: weaker while partly looking", partly.Max() - partly.Min() < 17f && partly.Max() - partly.Min() > 2f, $"{partly.Min():F2}..{partly.Max():F2}");

            // weights above 1: idle gone
            LookUp(1f); anim.SetFloat("EyeWideLeft", 1f); anim.SetFloat("EyeWideRight", 1f);
            Record(400);
            var full = Record(300);
            // combined: a pose strength below 1 keeps that much of the rest motion (here the idle)
            float left = comb ? 20f * (1f - Mathf.Min(1f, s.entries.First(e => e.parameter == "Tail/Up").strength)) : 0f;
            Check("idle: faded out at full gaze", full.Max() - full.Min() < left + 0.5f, $"{full.Min():F2}..{full.Max():F2} (allowed {left:F2})");
            LookUp(0f); anim.SetFloat("EyeWideLeft", 0f); anim.SetFloat("EyeWideRight", 0f);
            Record(900);
            var back = Record(1200);
            Check("idle: comes back", back.Max() > 19f && Swings(back) == 10, $"{back.Min():F2}..{back.Max():F2}, {Swings(back)} loops");
            Check("idle: position stays at rest", posErr < 0.002f, posErr.ToString("F4"));

            Object.DestroyImmediate(root);
            s.useTailIdle = false;
            c.Call("Build");
            Check("idle: switched off → same controller as before", Dump() == plain
                && AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(c.ctrl)).Length == plainAssets);
            s.tailIdle = null;
            AssetDatabase.DeleteAsset(ClipDir + "/Tail_Idle.anim");
        }

        // ------------------------------------------------------------------ position cleanup

        static void TestPositions(Ctx c)
        {
            var s = c.s;
            var clips = (List<AnimationClip>)c.Call("AssignedClips");
            Check("pos: assigned clips collected", clips.Count == 15, clips.Count.ToString()); // 3 rest + 8 ear + 4 tail
            var guids = clips.ToDictionary(x => x, x => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(x)));
            int Pos(AnimationClip x) => AnimationUtility.GetCurveBindings(x).Count(b => b.propertyName.StartsWith("m_LocalPosition"));
            int Rot(AnimationClip x) => AnimationUtility.GetCurveBindings(x).Count(b => b.propertyName.StartsWith("localEulerAngles"));

            c.Call("StripPositions", clips);
            Check("pos: strip reports success", c.Message != null && c.Message.StartsWith("Position data removed"), c.Message);
            Check("pos: backup recorded", s.backups.Count == 1 && s.backups[0].copies.Count == clips.Count);
            var b = s.backups.Last();
            Check("pos: backup folder exists", AssetDatabase.IsValidFolder(b.folder), b.folder);
            Check("pos: backups keep positions", b.copies.All(x => x != null && Pos(x) == 3));
            Check("pos: originals lost positions", clips.All(x => Pos(x) == 0));
            Check("pos: originals keep rotations", clips.All(x => Rot(x) == 3));

            c.Call("AutoAssign", true);
            var after = (List<AnimationClip>)c.Call("AssignedClips");
            Check("pos: auto-assign ignores backup copies", after.All(x => !AssetDatabase.GetAssetPath(x).Contains("/GWFTE Backups/")));

            c.Call("Restore", b);
            Check("pos: restore reports success", c.Message != null && c.Message.Contains("restored from the backup"), c.Message);
            Check("pos: restore brings positions back", clips.All(x => Pos(x) == 3));
            Check("pos: restore keeps names and GUIDs",
                clips.All(x => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(x)) == guids[x] && Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(x)) == x.name));
        }
    }
}
