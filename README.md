# Pseudo-Haptic Weight Perception for Meta Quest

A Unity VR application that investigates pseudo-haptic weight perception using Meta Quest hand tracking. Users interact with a virtual object on a plank resting on their palm, and the system manipulates the object's simulated mass to create an illusion of weight through visual feedback alone.

Developed at **Koike Laboratory, ISCT**.

## Requirements

- Unity 2022.3.22f1
- Meta Quest headset with hand tracking
- Meta XR SDK 71.0.0

## Scenes

| Scene | Description |
|---|---|
| **Start Scene** | Main menu — launches the demo or experiment scene |
| **[Demo] PseudoHapticWeightPerception** | Free-play sandbox with a variable-mass cube on a plank hand. Cycle through mass variation modes and explore the pseudo-haptic effect |
| **[Exp] PseudoHapticWeightPerception** | Two-alternative forced choice (2AFC) experiment comparing a control weight against varying experimental weights. Exports trial data on completion |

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
2. The participant lifts the plank, holds it for a timed interval, and the system records wrist tilt angles.
3. After both presentations, response buttons appear for the participant to indicate which felt heavier.
4. Results are exported to disk on completion.

Pinch-to-reset is disabled during the experiment to prevent interference with the scripted trial flow.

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
```

### Key Scripts

- **`PlankHandTrackingScript.cs`** — Drives plank tilt from wrist rotation via HingeJoint spring targeting.
- **`VariableMassObjectBehavior.cs`** — Controls cube mass and optional density-preserving scale. Exposes `SetMass()` for external control.
- **`ExperimentController.cs`** — State machine (stages 1--10) that orchestrates the 2AFC trial sequence, manages UI, and exports data.

## Build and Deploy

1. Open the project in **Unity Hub** with Unity **2022.3.22f1**.
2. Go to **File > Build Settings**, select **Android**, and ensure all scenes are in the build list.
3. Build and deploy the APK to a Meta Quest device.

## License

All rights reserved. Contact the authors for usage permissions.
