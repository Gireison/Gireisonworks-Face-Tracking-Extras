# Changelog

All notable changes to **Gireisonworks – Face Tracking Extras** are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).

## [1.2] – 2026-12-12

### Changed

- **Combined eye look, about 2.4× faster:** each ear now follows its own eye as one X/Y direction, and the tail follows both eyes together. VRChat computes these directions natively through custom face tracking expressions in the prefab. In a benchmark the default setup (ears and tail) needs 20 µs of animator time per frame instead of 49 µs, and 5 µs instead of 12 µs while tracking is off.
- **Expressions take priority over the eye look:** surprised beats smile, smile beats eyes closed, and all of them beat looking around. Looking down while surprised now puts the ears fully up instead of halfway. Before, all inputs were mixed.
- Ears and tail react about 2 frames sooner again.
- A pose strength below 1 now always keeps the rest of the way in the rest pose. With the tail idle loop, that part of the idle keeps playing even at full gaze.

### Added

- *Combined eye look* toggle under Features, on by default. Switch it off to get the 1.1 animator.

**After updating, open the editor and click *Build controller* once.** The import updates the prefab, so it needs no changes on your avatar.

## [1.1] – 2026-12-09

### Added

- **Looping tail idle (optional, off by default):** assign an idle animation in the tail section and it plays in a loop instead of the still rest pose while tail tracking is on. It fades out as the tail follows your gaze and fades back in afterwards.

### Removed

- The *Playable layer* choice under layer weight control. The VRCFury prefab (Full Controller) decides where the controller is merged, which is the FX layer, so the layer control now always targets FX.

## [1.0.1] – 2026-12-06

### Fixed

- **Ears and tail no longer twitch** when moving between poses or returning to rest. The pose weights are now read from the same frame, so they always add up to 1. Before, Unity could fill a gap with the default pose for a frame.

### Changed

- **Faster animator:** expressions that use the same clip (for example Smile, Surprised and Eye Look Up all set to the ear-up clip) now share one smoothing chain and one pose slot. In a benchmark the generated layers need about 70 % of the animator time of 1.0. Using separate clips still works, it just costs a little more per extra clip.
- Ears and tail react about 2 frames (≈ 30 ms at 60 fps) later than in 1.0, a side effect of the twitch fix.
- The editor window shows the version number next to the title.

### Added

- Automated editor tests (`Tests/Editor`, not part of the Unity package) covering translations, auto-detection, controller build, VRChat asset sync, a pose simulation and the position cleanup. They pass on Unity 2022.3 and Unity 6.

**After updating, open the editor and click *Build controller* once** so the controller is regenerated with the new structure.

## [1.0] – 2026-11-30

Initial release.

### Included

- **Editor tool** (`Tools → Gireisonworks → Face Tracking Extras`) that builds the animator controller with one click. The controller keeps its GUID, so the prefab reference stays intact.
- **Ear tracking** driven by the VRChat face tracking parameters:
  - Eye look (up/down/in/out) tilts and rotates the ears.
  - Eyes closed lowers the ears.
  - Smile rotates the ears outward.
  - Surprised (eyes wide) raises the ears.
- **Optional tail tracking** with up to 5 clips (rest, left, right, up, down). Surprised and eyes closed can also raise or lower the tail.
- **Auto-detection** of ear and tail clips by name and bone path. Every assignment can be overridden.
- **Smoothing** with adjustable inertia, plus per-entry strength, deadzone, curve and inertia override.
- **Normalized blending** of absolute poses, so poses never stack or drift.
- **Feature toggles:** Eye Look, Eyes Closed, Smile, Surprised and Tail can each be switched off.
- **In-game on/off:**
  - Synced toggles `GWFTE/EnableEarTracking` and `GWFTE/EnableTailTracking`.
  - Only active while VRChat reports eye tracking (`UserEyeTracking`).
- **Passive when disabled:** an empty clip plus VRC Animator Layer Control (weight 0), so visemes can still move the ears even with Write Defaults on.
- **Automatic VRChat asset sync:** adds or removes the tail parameter and menu entry as needed, and sets the menu icons.
- **Menu icons:** white 64×64 cat ear and cat tail icons.
- **Position data cleanup:** removes position curves from the assigned clips, with a timestamped backup and restore.
- **Editor languages:** English, Deutsch, Français, Español, Italiano.
- **Prefab** created and configured by Gireison.
- **Unity package:** `GWFTE.v.1.0.unitypackage` as the release download.

[1.1]: https://github.com/Gireison/Gireisonworks-Face-Tracking-Extras/releases/tag/v1.1
[1.0.1]: https://github.com/Gireison/Gireisonworks-Face-Tracking-Extras/releases/tag/v1.0.1
[1.0]: https://github.com/Gireison/Gireisonworks-Face-Tracking-Extras/releases/tag/v1.0
