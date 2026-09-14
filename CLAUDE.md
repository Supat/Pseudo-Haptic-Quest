# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Unity project for researching pseudo-haptic weight perception. Built with Unity **2022.3.22f1** and the **Meta XR SDK** (`com.meta.xr.sdk.all` 71.0.0) + OpenXR. Two targets:

- **Meta Quest (Android)** — the Demo and Exp scenes, driven by Quest hand tracking.
- **Windows Standalone, flat screen** — the MRI scene, for a participant lying in an MRI scanner. The wrist angle comes from an external tracking program over TCP, responses from a Current Designs button box (USB HID keyboard), and the session clock from the scanner trigger.

There is no CLI build/test workflow — open the project in Unity Hub with the exact editor version above, and build/run from the Unity Editor (File → Build Settings; Android for Quest, Windows for the MRI build). Scenes are entered via Play Mode in the editor, by deploying the APK to a Quest device, or by running the Windows build. Scripts can be syntax-checked without the editor via `mcs` from the Unity install against `Library/ScriptAssemblies/*.dll` and `Contents/Managed/UnityEngine/*.dll`.

Open work is tracked in `TASKS.md` at the repo root; tick items there as they land.

## Scenes and entry points

Scenes in `Assets/Scenes/` (all registered in Build Settings):
- `Start Scene.unity` — main menu. `MainMenuController` loads the other scenes by path-qualified name (e.g. `Scenes/[Demo] PseudoHapticWeightPerception`). Pressing **M** loads the MRI scene and **F** the MRI_Full scene; the shortcut is a serialized toggle enabled only on the Start Scene's controller, because the same component also sits in every other scene for the Home button. If you rename or move a scene, update both `MainMenuController.cs` **and** the Build Settings scene list.
- `[Demo] PseudoHapticWeightPerception.unity` — free-play demo of the variable-mass cube + plank hand (Quest; currently wired to the TCP wrist source).
- `[Exp] PseudoHapticWeightPerception.unity` — the user study / experiment scene driven by `ExperimentController` (Quest, `OvrWristAngleSource`).
- `[MRI] PseudoHapticWeightPerception.unity` — copy of the Exp scene for the flat-screen PC build: `TcpWristAngleSource`, `ButtonBoxInput`, `ScannerSync`, a fixed `MRI Camera` (the rig's eye camera is disabled but the OVRCameraRig stays so OVRHand references remain valid).
- `[MRI_Full] PseudoHapticWeightPerception.unity` — identical to [MRI] except `requireWristPose` is on (level hold + 27–30° flex gating, no pre-show delay). Start Scene shortcut **F**.
- Both MRI scenes carry `Fixation Text (TMP)` and `Raise Wrist Text (TMP)` under the canvas Panel, shown by `ExperimentMessageTextMeshBehavior` during the level and flex prompts respectively (see below).
- `SampleScene.unity` — legacy/starter scene.

## Core architecture

The pseudo-haptic illusion is produced by MonoBehaviours in `Assets/Scripts/` that share one wrist-angle input:

0. **`WristAngleSource`** (abstract) — `IsTracked` and `WristAngleX`, the wrist rotation about x in OVR's **[0, 360) euler convention**: palm flat ≈ 0/360, the experiment's tilt ≈ 330–333 (i.e. negative degrees). Implementations:
   - `OvrWristAngleSource` — right `OVRHand` / `OVRSkeleton` (Quest).
   - `TcpWristAngleSource` — Unity dials `host:port` (127.0.0.1:5555 in the MRI scene) and reads newline-delimited JSON `{"frame":..,"t":..,"wrists":[{"side":"right","angle_deg":..}]}` on a background thread. `invertAngle` / `angleOffsetDegrees` calibrate the tracker's sign and zero point to the OVR convention; `IsTracked` drops after `trackingTimeoutSeconds` without a sample. At launch (`Awake`) a `wrist_tracker.cfg` key=value file next to the executable / project root, or in `persistentDataPath`, overrides host, port, side, invert_angle, angle_offset_deg and tracking_timeout_s; a template is written to `persistentDataPath` when none exists (sample in `doc/`).

1. **`PlankHandTrackingScript`** — attached to a virtual "plank" resting on the user's palm. It drives a `HingeJoint` spring `targetPosition` from `Mathf.DeltaAngle(0, wristSource.WristAngleX)` (signed, so 332 → −28; the hinge has no limits and a raw 332 would wind a full turn). A **left-hand index pinch** resets the plank to its spawn transform (unless `DisablePinchReset()` has been called — the experiment scenes disable this).

2. **`VariableMassObjectBehavior`** — attached to the cube sitting on the plank. It varies `Rigidbody.mass` over time according to `massVariationMode`:
   - `0`: mass increases when the palm is tilted 0–90° on x.
   - `1`: mass oscillates sinusoidally between 0.2–0.8 kg.
   - `2`: same oscillation, but `localScale` is also scaled by `mass^(1/3)` so visual volume tracks density.
   Left-hand pinch resets position and mass (unless disabled). `SetMass()` is the external hook used by the experiment controller. `ToggleWeightDisplay()` prints the current mass into a TMP text object named `DebugTextMesh` — **this object must exist in any scene that instantiates the cube**, otherwise `Start()` throws a null-ref.

3. **`ExperimentController`** — state machine (`Stage` enum, Ready → BeginTrial → … → RecordResponse, looped per trial) that runs the 2AFC weight-comparison study:
   - Generates a trial sequence pairing `CONTROL_WEIGHT` (0.5 kg) against each of `ExperimentWeights` (0.20–0.80 kg).
   - Drives the cube via `cubeBehavior.SetMass()` and toggles visibility of the hand model, cube mesh, and response UI buttons through the stage transitions.
   - Gates stage advancement on the wrist tilt angle (`MIN_PALM_ANGLE`/`MAX_PALM_ANGLE`, computed as `360 − WristAngleX`) and `HoldStage()` timers in seconds of `Time.realtimeSinceStartup`. `requireWristPose` (off in the MRI scene) disables the level/tilt checks so the hold just elapses and the tilt stage becomes a fixed `preShowDelaySeconds` wait (3 s in the MRI scene).
   - Optional `scannerSync`: when assigned, Ready hides Continue until the first scanner trigger (session t = 0), then Continue starts trial 1; trial start / weight shown / response times are recorded in session seconds.
   - Data is **streamed** through `SessionLogger` (plain C# class) into `Application.persistentDataPath`, files named by session start. Without `scannerSync` (Quest) the logger opens in `Start()`/`Restart()` and writes the original header-less `w1, w2, response` row as each trial ends. With it, the logger opens on the first trigger and adds a header plus four timing columns, a `<stamp>_triggers.csv` (every trigger, written as it arrives) and a `<stamp>_wrist.csv` (one sample per frame: session time, tracked, source angle, signed tilt, trial, stage; flushed about once a second). `OnDestroy`/`OnApplicationQuit` write the in-progress trial (response 0) and close the files.
   - Calls `handScript.DisablePinchReset()` and `cubeBehavior.DisablePinchReset()` in `Start()`.

4. **`ButtonBoxInput`** (MRI scene, on the ExperimentController object) — Current Designs fORP interfaces (905/932/Birch) present as a USB HID keyboard: buttons 1–4 = `1 2 3 4` or `b y g r`, scanner trigger = `5` or `t`. Defaults accept both: button 1 → `RespondWeight1`, button 2 → `RespondWeight2`, buttons 3/4 or Space → `AdvanceStage`, gated on `GetStage()`. Trigger keys are never bound to an action; they raise `TriggerReceived`.

5. **`ScannerSync`** (MRI scene) — subscribes to `TriggerReceived`; first trigger since `ResetSession()` is t = 0, all triggers kept. `Now()` / `SessionTime()` give session seconds (−1 before start). `RegisterTrigger()` lets other trigger paths feed the same clock.

`ModelHandAnimationScript` and `HandTrackingScript` belong to hand visuals that are inactive in the current scenes (the visible "Right Male Hand_Medium" is a static mesh parented under the Palm, so it tilts with the plank); `ExperimentMessageTextMeshBehavior` / `MassVariableModeTextMeshBehavior` are small TMP helpers that poll the controllers to display state. The experiment message helper also owns two optional stage-cue fields, `fixationObject` and `raiseObject`: the first is active only while the message reads "Level and relax your wrist" (PrepareWeight stages), the second only while it reads "Slowly flex your wrist up without moving your arm" (WaitForTilt stages), and both are hidden in every other stage, including at scene start. The [MRI] and [MRI_Full] scenes wire them to the `Fixation Text (TMP)` ("+") and `Raise Wrist Text (TMP)` ("↑") objects under the UI canvas's Panel; the [Exp] scene leaves them unassigned. If the message text for a stage changes, keep the cue toggles in the same `switch` case so they stay coupled.

## Conventions to be aware of

- **Stage values are load-bearing.** `ExperimentController.Update()` switches on the `Stage` enum and `AdvanceStage()` increments it; UI buttons (poke interactables) and `ButtonBoxInput` call `AdvanceStage()` / `RespondWeight1()` / `RespondWeight2()` directly. Don't reorder enum values without auditing the scene's button wiring.
- **Time is `Time.realtimeSinceStartup` seconds** everywhere (hold timers, scanner sync). Don't reintroduce tick-based timing.
- **Wrist angles are [0, 360) OVR-style at the source and signed only at the hinge.** Keep new consumers on `WristAngleSource`, never on `OVRHand`/`OVRSkeleton` directly, so scenes stay swappable between Quest and TCP.
- **Left-hand index pinch is the universal "reset" gesture** in the demo scene. Any new interactable should either honor it or expose its own `DisablePinchReset()` for the experiment scenes.
- **Scene YAML is edited by hand in this repo when the editor is not available.** New components need a `.cs.meta` with a fresh GUID, a MonoBehaviour block with a unique fileID, and an entry in the GameObject's `m_Component` list; omit serialized fields to get the C# defaults. Prefab children appear as `stripped` blocks — unreferenced ones are dropped by Unity on save, so restore them from git if a reference is re-added.
- Meta XR SDK is vendored under `Assets/Oculus/` and updated via the package manager; avoid hand-editing files there.
