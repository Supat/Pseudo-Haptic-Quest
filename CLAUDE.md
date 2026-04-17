# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Unity VR project for researching pseudo-haptic weight perception using Meta Quest hand tracking. Built with Unity **2022.3.22f1** and the **Meta XR SDK** (`com.meta.xr.sdk.all` 71.0.0) + OpenXR. Target platform is Android (Quest); build artifacts (`BasicHandControl.apk`, `VirtualWeightPerception.apk`) live at the repo root.

There is no CLI build/test workflow — open the project in Unity Hub with the exact editor version above, and build/run from the Unity Editor (File → Build Settings, Android platform). Scenes are entered via Play Mode in the editor or by deploying the APK to a Quest device.

## Scenes and entry points

Scenes in `Assets/Scenes/`:
- `Start Scene.unity` — main menu. `MainMenuController` loads the other scenes by path-qualified name (e.g. `Scenes/[Demo] PseudoHapticWeightPerception`). If you rename or move a scene, update both `MainMenuController.cs` **and** the Build Settings scene list.
- `[Demo] PseudoHapticWeightPerception.unity` — free-play demo of the variable-mass cube + plank hand.
- `[Exp] PseudoHapticWeightPerception.unity` — the user study / experiment scene driven by `ExperimentController`.
- `SampleScene.unity` — legacy/starter scene.

## Core architecture

The pseudo-haptic illusion is produced by three cooperating MonoBehaviours that all read from the same OVR hand-tracking rig (`OVRHand` / `OVRSkeleton`, right hand):

1. **`PlankHandTrackingScript`** (`Assets/Scripts/`) — attached to a virtual "plank" resting on the user's palm. It drives a `HingeJoint` spring `targetPosition` from `rightSkeleton.transform.rotation.eulerAngles.x`, so the plank tilts with the real wrist. A **left-hand index pinch** resets the plank to its spawn transform (unless `DisablePinchReset()` has been called — the experiment scene disables this).

2. **`VariableMassObjectBehavior`** — attached to the cube sitting on the plank. It varies `Rigidbody.mass` over time according to `massVariationMode`:
   - `0`: mass increases when the palm is tilted 0–90° on x.
   - `1`: mass oscillates sinusoidally between 0.2–0.8 kg.
   - `2`: same oscillation, but `localScale` is also scaled by `mass^(1/3)` so visual volume tracks density (see commit `074af36c`).
   Left-hand pinch resets position and mass (unless disabled). `SetMass()` is the external hook used by the experiment controller. `ToggleWeightDisplay()` prints the current mass into a TMP text object named `DebugTextMesh` — **this object must exist in any scene that instantiates the cube**, otherwise `Start()` throws a null-ref.

3. **`ExperimentController`** — state machine (`currentStage` 1–10, looped per trial) that runs the 2AFC weight-comparison study:
   - Generates a trial sequence pairing `CONTROL_WEIGHT` (0.5 kg) against each of `EXPERIMENT_WEIGHT` (0.20–0.80 kg).
   - Drives the cube via `cubeBehavior.SetMass()` and toggles visibility of the hand model, cube mesh, and response UI buttons through the stage transitions.
   - Gates stage advancement on the wrist tilt angle (`minPalmAngle`/`maxPalmAngle`) and `HoldStage()` timers using ticks.
   - On completion, `ExportExperimentData()` writes trial results to disk.
   - Calls `handScript.DisablePinchReset()` and `cubeBehavior.DisablePinchReset()` in `Start()` so the left-hand pinch gesture does not interfere with the scripted trials.

`ModelHandAnimationScript` and `HandTrackingScript` provide the skinned hand visuals; `ExperimentMessageTextMeshBehavior` / `MassVariableModeTextMeshBehavior` are small TMP helpers that poll the controllers to display state.

## Conventions to be aware of

- **Stage numbers are load-bearing.** `ExperimentController.Update()` is a `switch` on `currentStage` with specific integer cases, and UI buttons in the experiment scene call `AdvanceStage()` / `RespondWeight1()` / `RespondWeight2()` which mutate `currentStage` directly. Don't renumber cases without auditing the scene's button `OnClick` wiring.
- **Time is measured in `DateTime.TimeOfDay.Ticks` (sometimes divided by 100000), not `Time.time`.** `HoldStage` thresholds like `10000000f` and `50000000f` are tick deltas — keep units consistent if you touch them.
- **Left-hand index pinch is the universal "reset" gesture** in the demo scene. Any new interactable should either honor it or expose its own `DisablePinchReset()` for the experiment scene.
- Meta XR SDK is vendored under `Assets/Oculus/` and updated via the package manager; avoid hand-editing files there.
