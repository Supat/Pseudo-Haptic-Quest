# Tasks

## PC (flat-screen) build of the [MRI] scene

The `[MRI] PseudoHapticWeightPerception` scene already reads the wrist angle from
`TcpWristAngleSource`. These items still assume a Quest headset and block a
Windows Standalone build.

- [x] **Replace hand-poke buttons with MRI button-box (keyboard) input.** _Done 2026-09-07:_
      `Assets/Scripts/ButtonBoxInput.cs`, added to the `ExperimentController` object in the
      MRI scene. Verify in Play Mode: `1`/`b` and `2`/`y` answer during Respond, `3`/`g`/`4`/`r`/Space
      continue from Ready/Completed, `5`/`t` only log. Original description follows. Continue /
      Weight 1 / Weight 2 are Meta Interaction SDK poke buttons that only respond to
      tracked fingers. Target hardware: Current Designs fiber-optic button boxes
      (https://www.curdes.com/mainforp/responsedevices/buttonboxes.html) via the 905 /
      932 / Birch interface. Over USB these present as a **standard HID keyboard**
      (932 manual, "Use Modes"):

      | Mode | Buttons 1-4 | Scanner trigger | Notes |
      |---|---|---|---|
      | HID KEY BYGRT (000) | `b` `y` `g` `r` | `t` | default autoconfig choice |
      | HID KEY 12345 (001) | `1` `2` `3` `4` | `5` | |
      | HID NAR BYGRT / 12345 (002/003) | same | same | no auto-release: key held while button held |
      | HID KEY 1-9 NO 5 (051) | `1`-`4`, `6`-`9` | none | 8-button bimanual pads |
      | ... NO T / NO 5 (052/053) | same | none | trigger suppressed |

      Design for `ButtonBoxInput` (new MonoBehaviour on the ExperimentController object):
      - Poll `Input.GetKeyDown` (fires once whether or not the box auto-releases; never `GetKey`).
      - Inspector-configurable key lists, defaults accept both letter and number modes:
        Weight 1 = button 1 (`1`, `b`), Weight 2 = button 2 (`2`, `y`),
        Continue = button 3/4 (`3`, `g`, `4`, `r`) plus `Space` for the experimenter.
      - Gate on `ExperimentController.GetStage()`: responses only in `Respond`,
        Continue only in `Ready` / `Completed`, so stray presses cannot skip stages.
      - Ignore the trigger keys (`5`, `t`) but log their `Time.realtimeSinceStartup`
        for scanner sync; never bind them to an action.
      - Keep the on-screen buttons as visual prompts only (or replace with plain text).
      - The Unity window must have keyboard focus on the stimulus PC.
      - Serial ASCII mode (100) is not supported; use a USB HID mode on the interface.

- [x] **Drive the hand model from the wrist source.** _Done 2026-09-07._ Finding: the
      visible hand ("Right Male Hand_Medium", toggled by `ExperimentController.handModel`)
      is a static mesh parented under the `Palm` rigidbody in `Hand.prefab`, so it already
      tilts with the plank on PC with no OVR dependency. `ModelHandAnimationScript` belongs
      to the SteamVR hand, which is inactive in all scenes; it now gates on an optional
      `WristAngleSource` (wired to the TCP source in the MRI scene) and null-checks the
      left OVRHand, so it also works if that hand is ever re-enabled. Demo/Exp behaviour
      unchanged (field unassigned there, falls back to the right OVRHand).
- [x] **Fixed camera instead of OVRCameraRig.** _Done 2026-09-07._ The root "Camera"
      object (present in every scene, unused on Quest) is now `MRI Camera`, tagged
      MainCamera, FOV 50, placed at (0.03, -0.05, -0.08) pitched 28 deg down so the plank,
      cube and response canvas are in frame. The rig's CenterEyeAnchor camera and its
      AudioListener are disabled (rig kept so OVRHand references stay valid); the
      DebugHUDCamera still overlays the screen-space HUD canvas at depth 1. All
      `sceneCamera` fields now point at `MRI Camera`. Fine-tune framing in the editor.
- [ ] **Make the session sync with MRI scanner start trigger.** The interface forwards the
      scanner's TR pulse as a keyboard character (`5` or `t`), which `ButtonBoxInput` already
      logs. Hold the experiment in Ready until the first trigger arrives, record its
      `Time.realtimeSinceStartup` as session t=0, and write trial/stage timestamps relative
      to it into the exported CSV so behaviour can be aligned with the fMRI volumes.

### Housekeeping (after the above)

- [ ] Add the MRI scene to Build Settings (first scene for the PC build) and/or a
      `MainMenuController` entry.
- [x] Remove the per-frame `Debug.Log` in `PlankHandTrackingScript.Update()`. _Done 2026-09-07:_ now behind a `logAngle` toggle (off by default); the hinge target is the signed angle via `Mathf.DeltaAngle`, and `TcpWristAngleSource` gained `invertAngle` / `angleOffsetDegrees` to match the OVR convention (flat = 0, experiment tilt = negative, wrapped to 0-360).
- [ ] Decide whether `[Exp]` should go back to `OvrWristAngleSource` (it currently
      references the TCP source, so it will not track on Quest as is).
