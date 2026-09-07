using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives the experiment from an MRI response button box instead of the
/// hand-poke UI buttons. Current Designs button boxes (via the 905 / 932 /
/// Birch interface) present to the PC as a USB HID keyboard, sending one
/// character per button:
///
///   HID KEY BYGRT : buttons 1-4 = b y g r, scanner trigger = t
///   HID KEY 12345 : buttons 1-4 = 1 2 3 4, scanner trigger = 5
///   NAR variants  : same keys, held down for as long as the button is pressed
///
/// The default key lists accept both conventions so the interface mode can be
/// changed without touching the scene. Presses are gated on the current
/// <see cref="ExperimentController.Stage"/> so a stray press can never skip a
/// stage. Trigger keys are never bound to an action; they are only logged with
/// a timestamp for scanner synchronisation.
///
/// Uses <see cref="Input.GetKeyDown"/>, which fires exactly once per press
/// whether or not the interface auto-releases the key.
/// </summary>
public class ButtonBoxInput : MonoBehaviour
{
    private const string LogTag = "[ButtonBox]";

    [SerializeField] private ExperimentController experiment;

    [Header("Response keys (button box)")]
    [Tooltip("Keys that answer 'Weight 1 was heavier'. Default: button 1 (1 / b).")]
    [SerializeField] private KeyCode[] weight1Keys = { KeyCode.Alpha1, KeyCode.B };
    [Tooltip("Keys that answer 'Weight 2 was heavier'. Default: button 2 (2 / y).")]
    [SerializeField] private KeyCode[] weight2Keys = { KeyCode.Alpha2, KeyCode.Y };
    [Tooltip("Keys that press Continue. Default: buttons 3 and 4 (3 / g, 4 / r) plus Space for the experimenter.")]
    [SerializeField] private KeyCode[] continueKeys = { KeyCode.Alpha3, KeyCode.G, KeyCode.Alpha4, KeyCode.R, KeyCode.Space };

    [Header("Scanner trigger")]
    [Tooltip("Keys the interface sends for the scanner trigger pulse (5 / t). Never bound to an action; logged only.")]
    [SerializeField] private KeyCode[] triggerKeys = { KeyCode.Alpha5, KeyCode.T };
    [Tooltip("Log each scanner trigger with Time.realtimeSinceStartup.")]
    [SerializeField] private bool logTriggers = true;

    [Header("Diagnostics")]
    [Tooltip("Log every accepted or ignored button press.")]
    [SerializeField] private bool logPresses = true;

    /// <summary>Timestamps (Time.realtimeSinceStartup) of every scanner trigger seen this session.</summary>
    public IReadOnlyList<float> TriggerTimes => triggerTimes;

    private readonly List<float> triggerTimes = new List<float>();

    void Awake()
    {
        if (experiment == null)
            experiment = GetComponent<ExperimentController>();
        if (experiment == null)
            Debug.LogError($"{LogTag} No ExperimentController assigned or found on this GameObject.");
    }

    void Update()
    {
        if (experiment == null) return;

        if (AnyKeyDown(triggerKeys))
        {
            float t = Time.realtimeSinceStartup;
            triggerTimes.Add(t);
            if (logTriggers)
                Debug.Log($"{LogTag} scanner trigger at {t:0.000}s (#{triggerTimes.Count})");
        }

        ExperimentController.Stage stage = experiment.GetStage();

        if (AnyKeyDown(weight1Keys))
            HandleResponse(stage, 1);
        else if (AnyKeyDown(weight2Keys))
            HandleResponse(stage, 2);
        else if (AnyKeyDown(continueKeys))
            HandleContinue(stage);
    }

    private void HandleResponse(ExperimentController.Stage stage, int weight)
    {
        if (stage != ExperimentController.Stage.Respond)
        {
            if (logPresses)
                Debug.Log($"{LogTag} ignored Weight {weight} press during stage {stage}");
            return;
        }

        if (logPresses)
            Debug.Log($"{LogTag} response: Weight {weight} heavier");

        if (weight == 1)
            experiment.RespondWeight1();
        else
            experiment.RespondWeight2();
    }

    private void HandleContinue(ExperimentController.Stage stage)
    {
        if (stage != ExperimentController.Stage.Ready && stage != ExperimentController.Stage.Completed)
        {
            if (logPresses)
                Debug.Log($"{LogTag} ignored Continue press during stage {stage}");
            return;
        }

        if (logPresses)
            Debug.Log($"{LogTag} continue (from stage {stage})");
        experiment.AdvanceStage();
    }

    private static bool AnyKeyDown(KeyCode[] keys)
    {
        if (keys == null) return false;
        foreach (KeyCode key in keys)
        {
            if (key != KeyCode.None && Input.GetKeyDown(key))
                return true;
        }
        return false;
    }
}
