using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gireisonworks.FaceTrackingExtras
{
    /// <summary>
    /// Stores the assignments chosen in the editor so the controller can be rebuilt at any time.
    /// Lives next to the controller as "GWFTE - Settings.asset".
    /// </summary>
    public class GWFaceTrackingExtrasSettings : ScriptableObject
    {
        // ---------------------------------------------------------------- ears
        [Range(0f, 0.99f)] public float inertia = 0.93f;
        public AnimationClip restLeft;
        public AnimationClip restRight;

        // Feature groups – disabled groups are not built into the controller at all.
        public bool useEyeLook = true;
        public bool useEyeClosed = true;
        public bool useSmile = true;
        public bool useSurprised = true;

        // Eye look as one X/Y pair per ear/tail (gaze computed natively by VRChat), expressions override it. Off = animator as in v1.1.
        public bool combineEyeLook = true;

        // ---------------------------------------------------------------- tail
        public bool useTail;
        public AnimationClip restTail;
        public bool useTailIdle;               // opt-in: looping idle animation instead of the still rest pose
        public AnimationClip tailIdle;
        [Range(0f, 0.99f)] public float tailInertia = 0.96f;
        public bool tailUseSurprised = true;   // eyes wide also raise the tail
        public bool tailUseEyeClosed = false;  // eyes closed also lower the tail
        public string tailEnableParameter = "GWFTE/EnableTailTracking";
        public string tailMenuName = "Enable Tail Tracking";
        public string syncedTailParameter;     // last tail parameter written to the VRChat assets

        // ---------------------------------------------------------------- on/off + VRChat assets
        public ScriptableObject expressionParameters; // VRCExpressionParameters (no SDK dependency)
        public ScriptableObject expressionsMenu;      // VRCExpressionsMenu (no SDK dependency)
        public string enableParameter = "GWFTE/EnableEarTracking";
        public string earMenuName = "Enable Ear Tracking";
        public Texture2D earMenuIcon;                  // icon of the ear toggle (default: Icons/icon-cat-ears.png)
        public Texture2D tailMenuIcon;                 // icon of the tail toggle (default: Icons/icon-cat-tail.png)
        public bool requireEyeTracking = true;
        public string eyeTrackingParameter = "UserEyeTracking";
        [Range(0f, 1f)] public float transitionTime = 0.15f;

        // Layer weight control: when disabled the layer sets its own weight to 0 (VRC Animator Layer Control),
        // so it stays passive even if a build tool forces Write Defaults on.
        public bool useLayerControl = true;

        public List<Entry> entries = new List<Entry>();

        // Backups made before stripping position curves (newest last)
        public List<Backup> backups = new List<Backup>();

        [Serializable]
        public class Backup
        {
            public string timestamp;
            public string folder;
            public List<AnimationClip> originals = new List<AnimationClip>();
            public List<AnimationClip> copies = new List<AnimationClip>();
        }

        [Serializable]
        public class Entry
        {
            public string parameter; // face tracking parameter (ears) or "Tail/..." id
            public bool enabled = true;
            public AnimationClip clip;
            [Range(0f, 2f)] public float strength = 1f;
            [Range(0f, 0.9f)] public float deadzone = 0.1f;
            [Range(0.3f, 3f)] public float curve = 1f;
            public bool overrideInertia;
            [Range(0f, 0.99f)] public float inertia = 0.93f;
        }
    }
}
