<p align="center">
<img src="gireisonworks-logo-3-wordmark.svg" width="480" alt="Gireisonworks">
</p>

<h1 align="center">Face Tracking Extras</h1>

<p align="center"><b>Version 1.2</b> · <a href="CHANGELOG.md">Changelog</a></p>

<p align="center">
Ears and tail that react to your face tracking in VRChat.<br />
A Unity editor tool that builds the animator for you, with smoothing, an on/off toggle and auto-detected clips.
</p>

---

## What it does

Face Tracking Extras uses the eye and face tracking parameters of the new VRChat face tracking standard to move **ears** and, optionally, a **tail**:

| Expression     | Face tracking input                  | Ears                        | Tail (optional)               |
|----------------|--------------------------------------|-----------------------------|-------------------------------|
| Looking around | `EyeLookUp/Down/In/Out` (Left/Right) | Tilt up/down, rotate in/out | Swings left/right and up/down |
| Eyes closed    | `EyeClosedLeft/Right`                | Ears go down                | Optionally lowers the tail    |
| Smiling        | `MouthCornerPullLeft/Right`          | Ears rotate outward         | –                             |
| Surprised      | `EyeWideLeft/Right`                  | Ears go up                  | Optionally raises the tail    |

Expressions take priority over the eye look: **surprised** beats **smiling**, smiling beats **eyes closed**, and all of them beat looking around. For example, looking down while surprised puts the ears fully up.

All inputs are floats from 0 to 1. The ears do **not** copy your eyes 1:1. An adjustable inertia smooths every movement so it looks natural.

## Features

- **One-click controller build:** fills the included animator controller with a Direct BlendTree setup. The controller asset (and its GUID) stays the same, so the prefab keeps its reference.
- **Auto-detection of clips:** finds matching `.anim` files by name (e.g. `Ear_Up_Left`, `Ear_Rot_In_Right`, `Tail_Left`) and by the bone path. Every assignment can be overridden by hand.
- **Smoothing / inertia:** global inertia per ear and tail, with optional per-entry overrides, strength, deadzone and response curve. The editor shows the resulting half-life.
- **Proper blending of absolute poses:** the weights of all clips per ear/tail always add up to 1, so poses never stack up or drift away from the rest pose.
- **Combined eye look (default since 1.2):** each ear follows its own eye as one X/Y direction, the tail follows both eyes together. VRChat computes these directions natively, which makes the animator about 2.4× faster than in 1.1. Switch *Combined eye look* off to get the 1.1 animator, where all expressions are mixed instead of prioritized.
- **Feature toggles:** Eye Look, Eyes Closed, Smile and Surprised can each be switched off. Disabled features are not built at all.
- **Optional tail** with up to 5 clips: `Tail_Rest`, `Tail_Left`, `Tail_Right`, `Tail_Up`, `Tail_Down`.
- **Optional looping tail idle:** opt in to play an idle animation in a loop instead of the still rest pose. It fades out as the tail follows your gaze.
- **In-game on/off toggle:**
  - The synced bool `GWFTE/EnableEarTracking` turns the ears on or off, and `GWFTE/EnableTailTracking` does the same for the tail.
  - The layer only runs while VRChat reports active eye tracking (`UserEyeTracking`).
  - The editor adds or removes the tail parameter and menu entry in `GWFTE - Parameters.asset` and `GWFTE - Menu.asset` automatically.
  - The menu toggles come with white cat ear and cat tail icons. You can swap them in the editor.
- **Truly passive when off:**
  - When disabled, the layer plays an empty clip and lowers its own weight to 0 via *VRC Animator Layer Control*.
  - Visemes and other animations that move the ears keep working, even when a build tool forces Write Defaults on.
- **Position data cleanup:**
  - Removes the `m_LocalPosition` curves from the assigned clips, keeping the rotations only.
  - Backs up the clips to `GWFTE Backups/<timestamp>/` first. Restoring a backup keeps the original file and GUID.
- **Multilingual editor:** English (default), Deutsch, Français, Español, Italiano.

## Requirements

- Unity 2022.3 (VRChat's current Unity version). Also tested with Unity 6.
- VRChat Avatars SDK 3 with native face tracking (tested with 3.10.6). The prefab uses custom face tracking expressions to combine the eye look values.
- [VRCFury](https://vrcfury.com/) (the prefab uses a VRCFury Full Controller to merge the animator, menu and parameters into your avatar)
- An avatar with ear (and optionally tail) bones, plus animation clips for each pose
- The avatar must use the **face tracking provided by the VRChat SDK** (the built-in eye and face tracking parameters such as `EyeLookUpLeft`, `EyeClosedLeft`, `EyeWideLeft`, `MouthCornerPullLeft`, and the built-in `UserEyeTracking`)
- Eye / face tracking hardware that sends these parameters to VRChat

> **Not compatible with [Adjerry91's VRCFaceTracking Templates](https://github.com/Adjerry91/VRCFaceTracking-Templates).**
> Those templates use their own parameter set, which this tool does not read.
> However, the ear and tail animations made for his extra ear and tail controllers can be reused here. Just assign them in the editor (**Auto-fill empty fields** usually finds them by name).

## Installation

1. Download `GWFTE.v.1.2.unitypackage` from the [latest release](../../releases/latest) and import it into your Unity project (**Assets → Import Package → Custom Package**). Alternatively, copy the folders `Editor`, `Face Tracking Extra` and `Icons` from this repository into your project's `Assets`.
2. Drag `Face Tracking Extra/Gireisonworks - Face Tracking Extra.prefab` onto your avatar root.
3. Open **Tools → Gireisonworks → Face Tracking Extras**.

## Usage

<p align="center">
<a href="Documentation~/editor-window.png"><img src="Documentation~/editor-window.png" width="720" alt="The Face Tracking Extras editor window with ears and tail set up"></a><br />
<sub>The editor window with ears, tail, menu icons and on/off settings set up. Click to enlarge.</sub>
</p>

1. **Language:** pick your language at the top of the window (English is the default).
2. **Clips:**
   - Press **Auto-fill empty fields** to let the tool find your ear and tail clips, or **Search all again (overwrites)** to redo every assignment.
   - Check the result and change any clip by hand if needed.
   - You need a rest pose for each ear (and for the tail, if used).
3. **Features:** switch off what you don't want, e.g. *Surprised* or *Eyes Closed*.
4. **Tuning:** adjust inertia, strength, deadzone and curve until the motion feels right.
5. **Tail (optional):** enable the tail and assign its clips. The tool adds the tail parameter and menu toggle for you. Tick **Looping idle animation** to add an idle loop. The rest pose is still required, as a fallback for anything the idle doesn't animate.
6. **Menu icons (optional):** the cat ear and cat tail icons from `Icons/` are picked automatically. Assign your own textures in the editor if you prefer.
7. **Position data (optional):**
   - If your clips contain position curves and the ears jump slightly, use **Remove position data (with backup)**.
   - A backup can be restored at any time from the same section.
8. Press **Build controller** and upload your avatar.

In-game, the expression menu contains **Enable Ear Tracking** and, if the tail is enabled, **Enable Tail Tracking**.

## How it works (short version)

For each channel (left ear, right ear, tail), the default animator (*Combined eye look* on):

1. **Reads the gaze as one direction:** VRChat combines the eye look values into an X/Y pair per channel (`GWFTE/Gaze/LX`, `LY`, `RX`, `RY`, `TX`, `TY`), set up in the prefab. Deadzone, curve and strength are applied per direction.
2. **Smooths it:** blends the X/Y pair and each expression with its previous frame using the inertia factor, through Animated Animator Parameters. Each axis uses the slower inertia of its two directions.
3. **Plays the gaze:** a 2D blend tree plays the rest pose and the four directions.
4. **Stacks the expressions on top:** eyes closed, then smile, then surprised. Each one blends from everything below it to its own pose, so the later ones win.

Blend trees always add up to a weight of 1, so no normalization is needed.

With *Combined eye look* off (the 1.1 animator), it:

1. **Collects the inputs:** reads the face tracking floats and applies deadzone, curve and strength to each.
2. **Smooths them:** blends each value with its previous frame using the inertia factor, through Animated Animator Parameters.
3. **Normalizes them:** scales the smoothed values so their sum never exceeds 1. The remainder goes to the rest pose. Short delay copies make sure all weights come from the same frame, so they always add up to exactly 1.
4. **Plays the poses:** a Direct BlendTree plays all pose clips with these weights. Expressions that use the same clip share one pose slot, which keeps the animator cheap.

All helper parameters live under the `GWFTE/` prefix and are local only. Only the enable toggles are synced.

> **Note:** Inertia is applied per frame, so the smoothing is slightly faster at higher frame rates.

## Files

```
Gireisonworks Facetracking/
├── Editor/                     Editor tool scripts (window, settings, translations)
├── Face Tracking Extra/
│   ├── Gireisonworks - Face Trackign Extra.controller   generated animator (keep its .meta!)
│   ├── Gireisonworks - Face Tracking Extra.prefab       ready-to-use prefab for your avatar
│   ├── GWFTE - Parameters.asset                         VRChat expression parameters
│   ├── GWFTE - Menu.asset                               VRChat expression menu
│   ├── GWFTE - Settings.asset                           your editor settings (created on first open, not in the repo)
│   └── GWFTE Backups/                                   clip backups from the position cleanup (not needed for upload)
├── Icons/                      64×64 white menu icons (cat ears, cat tail)
├── Tests/Editor/               automated editor tests (not in the Unity package)
├── Documentation~/             screenshot for this README (ignored by Unity)
├── gireisonworks-logo-3-wordmark.svg   logo for this README
├── README.md
├── CHANGELOG.md
└── LICENSE
```

## Troubleshooting

- **Ears don't move:**
  - Check that eye tracking is active in VRChat (`UserEyeTracking` must be true).
  - Check that the toggle in the menu is on.
- **Ears twitch or stick out at rest:**
  - Rebuild the controller.
  - If your clips contain position data, remove it with the built-in tool.
- **Visemes no longer move the ears:** make sure *Layer weight control* is enabled, so the disabled layer gets a weight of 0.
- **Menu is full:** a VRChat menu holds at most 8 entries. Move the toggles into a sub-menu if needed.

## Credits

- **Code:** the editor tool and animator generation were written by **Claude** (Anthropic's AI assistant, via Claude Code).
- **Prefab, assets and setup:** created, configured and tested by **Gireison** (Gireisonworks).

## License

Released under the [MIT License](LICENSE): you may use, copy, modify and redistribute it, including commercially, as long as the copyright notice is kept.