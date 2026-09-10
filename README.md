# Pseudo-Haptic Weight Perception

A Unity application that investigates pseudo-haptic weight perception. Users interact with a virtual object on a plank resting on their palm, and the system manipulates the object's simulated mass to create an illusion of weight through visual feedback alone.

It runs in two configurations:

- **Meta Quest** — hand tracking from the headset (Demo and Experiment scenes).
- **Flat-screen PC for MRI** — the participant lies in the scanner watching a screen; wrist angle comes from an external tracking program over TCP, responses from an MRI-safe button box, and timing is synchronised to the scanner trigger (MRI scene).

Developed at **Koike Laboratory, ISCT**.

## Requirements

- Unity 2022.3.22f1
- Meta XR SDK 71.0.0
- Quest configuration: Meta Quest headset with hand tracking
- MRI configuration: Windows PC, a wrist-angle tracking program that serves the TCP feed described below, and a Current Designs fiber-optic button box via a 905 / 932 / Birch interface

## Scenes

| Scene | Description |
|---|---|
| **Start Scene** | Main menu — launches the demo or experiment scene. Press **M** to launch the MRI scene, **F** for MRI_Full |
| **[Demo] PseudoHapticWeightPerception** | Free-play sandbox with a variable-mass cube on a plank hand. Cycle through mass variation modes and explore the pseudo-haptic effect |
| **[Exp] PseudoHapticWeightPerception** | Two-alternative forced choice (2AFC) experiment comparing a control weight against varying experimental weights. Exports trial data on completion |
| **[MRI] PseudoHapticWeightPerception** | The same experiment for the flat-screen MRI setup: TCP wrist feed, button-box input, fixed camera, scanner-trigger sync |. Wrist-pose checks are off; each weight appears after a fixed delay |
| **[MRI_Full] PseudoHapticWeightPerception** | Same as [MRI] but with the wrist-level and flex checks enabled, as in the Quest experiment. Press **F** in the Start Scene |

## How It Works

A virtual plank is attached to the user's tracked palm via a `HingeJoint`. A cube placed on the plank has its `Rigidbody.mass` varied programmatically, causing different tilt resistance — the core pseudo-haptic illusion.

Three mass variation modes are available in the demo:

| Mode | Behavior |
|---|---|
| 0 | Mass increases with palm tilt angle (0--90 degrees) |
| 1 | Mass oscillates sinusoidally (0.2--0.8 kg) |
| 2 | Same oscillation, with visual scale proportional to mass^(1/3) to preserve apparent density |

**Left-hand index pinch** resets the plank and cube position in the demo scene.

## Experiment Protocol

The experiment scene runs a within-subjects 2AFC design:

1. A **control weight** (0.5 kg) and an **experimental weight** (0.20--0.80 kg) are presented sequentially per trial.
2. The participant levels the wrist for 1 s, then flexes it into a 27--30 degree window; the hand and cube appear for 5 s. In the MRI scene the wrist-pose checks are off (`requireWristPose`): each weight appears after the 1 s pause plus a 3 s delay (`preShowDelaySeconds`) regardless of wrist angle.
3. After both presentations, response buttons appear for the participant to indicate which felt heavier.
4. Results are exported to disk on completion (10 trials).

Pinch-to-reset is disabled during the experiment to prevent interference with the scripted trial flow.

## MRI (flat-screen) configuration

### Wrist angle feed

Unity is the TCP **client**: the MRI scene dials the tracker (default `127.0.0.1:5555`) and reads newline-delimited JSON frames:

```json
{"frame": 42, "t": 1718638655.12, "wrists": [{"side": "right", "angle_deg": -28.0}]}
```

**Configuring the address without rebuilding.** At launch the source looks for `wrist_tracker.cfg`, first next to the executable (the project root in the editor), then in the persistent data folder. If neither exists it writes a template there with the current values. A sample is in `doc/wrist_tracker.cfg`:

```
host=127.0.0.1
port=5555
side=right
invert_angle=1
angle_offset_deg=0
tracking_timeout_s=0.5
```

The Console reports which file was loaded and the resulting settings. Values not in the file keep their Inspector defaults.

`angle_deg` is degrees from palm-flat. The Quest convention is that the experiment's tilt is **negative**; if the tracker reports it as positive, enable `invertAngle` on the source, and use `angleOffsetDegrees` to move the zero point. With angle logging on, the Console prints the raw and converted values so the two can be checked in Play Mode (flat ≈ 0, tilt ≈ 330--333 after conversion).

### Button box

Current Designs interfaces present as a USB HID keyboard. The scene accepts both letter and number modes without reconfiguration:

| Action | Keys | Accepted during |
|---|---|---|
| Continue | `3` `g` `4` `r` `Space` | Ready (after the scanner has started), Completed |
| Weight 1 heavier | `1` `b` | Respond |
| Weight 2 heavier | `2` `y` | Respond |
| Scanner trigger | `5` `t` | always; logged, never bound to an action |

Key lists are editable on the `ButtonBoxInput` component. The Unity window must have keyboard focus.

### Scanner sync and session flow

1. The scene starts with "Waiting for the scanner to start...". Continue is hidden.
2. The first trigger key defines session time zero and reveals Continue.
3. Continue starts trial 1. Trials proceed as in the experiment protocol.
4. Data is streamed to disk from the first trigger onwards, so an aborted run keeps what was recorded. After the last trial the files are closed and their paths printed to the Console. Continue restarts and waits for a fresh first trigger.

### Data files

Files are opened when the session starts (the first scanner trigger) and named by that time; rows are appended as events happen and the wrist file is flushed about once a second, so stopping early leaves complete files up to that point. An in-progress trial is written with `response` 0 on shutdown. Written to Unity's persistent data path — on Windows `C:\Users\<user>\AppData\LocalLow\Koike Laboratory ISCT\Virtual Weight Perception\`, on macOS `~/Library/Application Support/Koike Laboratory ISCT/Virtual Weight Perception/`.

- `<yyyyMMddHHmmss>.csv` — one row per trial:
  `weight1_kg, weight2_kg, response, trial_start_s, weight1_shown_s, weight2_shown_s, response_s`
  (`response` is 1 or 2; times are seconds from the first trigger, `-1` if unset). The Quest experiment scene writes the original header-less three-column form.
- `<yyyyMMddHHmmss>_triggers.csv` — every scanner trigger in session seconds.
- `<yyyyMMddHHmmss>_wrist.csv` — one row per frame from the first trigger onwards:
  `t_s, tracked, wrist_x_deg, tilt_deg, trial, stage` (`wrist_x_deg` is the source value in the 0--360 convention, `tilt_deg` the signed flex angle with flexion positive, `stage` the `ExperimentController.Stage` value).

Timestamps are sampled on the frame an event is polled (one-frame resolution) plus USB/OS keyboard latency from the interface unit.

## Project Structure

```
Assets/
  Scenes/          Scene files
  Scripts/         C# MonoBehaviours
  Materials/       Materials and shaders
  Prefabs/         Cube and Hand prefabs
  Oculus/          Meta XR SDK configuration
  VR Hands FP Arms/  Hand model assets and textures
Packages/          Unity package manifest
ProjectSettings/   Unity project settings
TASKS.md           Work log for the MRI / PC build
```

### Key Scripts

- **`WristAngleSource.cs`** — abstract wrist-angle input; `OvrWristAngleSource` (Quest) and `TcpWristAngleSource` (external tracker) implement it.
- **`PlankHandTrackingScript.cs`** — Drives plank tilt from the wrist source via HingeJoint spring targeting.
- **`VariableMassObjectBehavior.cs`** — Controls cube mass and optional density-preserving scale. Exposes `SetMass()` for external control.
- **`ExperimentController.cs`** — State machine that orchestrates the 2AFC trial sequence, manages UI, records timing, and exports data.
- **`ButtonBoxInput.cs`** — Maps button-box key presses to experiment actions; raises scanner trigger events.
- **`ScannerSync.cs`** — Session clock anchored to the first scanner trigger.

## Build and Deploy

### Quest

1. Open the project in **Unity Hub** with Unity **2022.3.22f1**.
2. Go to **File > Build Settings**, select **Android**, and ensure all scenes are in the build list.
3. Build and deploy the APK to a Meta Quest device.

### MRI PC

1. Open the project with the same editor version.
2. In **File > Build Settings** switch to **Windows, Mac, Linux** (Windows x64). Optionally move the MRI scene to the top so it loads first; otherwise press **M** in the Start Scene.
3. Build, then on the stimulus PC start the wrist tracker (serving `127.0.0.1:5555`), set the button-box interface to a USB HID keyboard mode, and run the executable with the window focused.

## License

All rights reserved. Contact the authors for usage permissions.
