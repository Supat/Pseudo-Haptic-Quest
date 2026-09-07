using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Aligns the experiment with the MRI scanner. The interface unit forwards
/// each scanner pulse as a keyboard character, which <see cref="ButtonBoxInput"/>
/// raises as <see cref="ButtonBoxInput.TriggerReceived"/>. The first pulse seen
/// after <see cref="ResetSession"/> defines session time zero; every pulse is
/// kept so behaviour can be aligned with the acquired volumes.
///
/// Other trigger paths (serial, TTL via a DAQ) can feed the same clock through
/// <see cref="RegisterTrigger"/>.
/// </summary>
public class ScannerSync : MonoBehaviour
{
    private const string LogTag = "[ScannerSync]";

    [SerializeField] private ButtonBoxInput buttonBox;
    [Tooltip("Log the first trigger (session start) and subsequent trigger count.")]
    [SerializeField] private bool logStatus = true;

    private readonly List<float> triggerTimes = new List<float>();

    /// <summary>True once the first trigger of the current session has been seen.</summary>
    public bool HasStarted => triggerTimes.Count > 0;

    /// <summary>Time.realtimeSinceStartup of the first trigger, or NaN before it.</summary>
    public float SessionStartTime => HasStarted ? triggerTimes[0] : float.NaN;

    /// <summary>All trigger times (Time.realtimeSinceStartup) of the current session.</summary>
    public IReadOnlyList<float> TriggerTimes => triggerTimes;

    /// <summary>Seconds since the first trigger for a Time.realtimeSinceStartup value; -1 before the session starts.</summary>
    public float SessionTime(float realtimeSinceStartup)
    {
        return HasStarted ? realtimeSinceStartup - triggerTimes[0] : -1f;
    }

    /// <summary>Seconds since the first trigger, now; -1 before the session starts.</summary>
    public float Now()
    {
        return SessionTime(Time.realtimeSinceStartup);
    }

    /// <summary>Forget all triggers so the next one starts a new session.</summary>
    public void ResetSession()
    {
        triggerTimes.Clear();
        if (logStatus) Debug.Log($"{LogTag} session reset; waiting for first scanner trigger.");
    }

    /// <summary>Record a trigger that arrived at the given Time.realtimeSinceStartup.</summary>
    public void RegisterTrigger(float realtimeSinceStartup)
    {
        triggerTimes.Add(realtimeSinceStartup);
        if (!logStatus) return;
        if (triggerTimes.Count == 1)
            Debug.Log($"{LogTag} session started at realtime {realtimeSinceStartup:0.000}s (t = 0).");
        else if (triggerTimes.Count % 10 == 0)
            Debug.Log($"{LogTag} {triggerTimes.Count} triggers, last at t = {SessionTime(realtimeSinceStartup):0.000}s.");
    }

    void OnEnable()
    {
        if (buttonBox == null)
            buttonBox = GetComponent<ButtonBoxInput>();
        if (buttonBox != null)
            buttonBox.TriggerReceived += RegisterTrigger;
        else
            Debug.LogWarning($"{LogTag} No ButtonBoxInput assigned; triggers must be fed via RegisterTrigger().");
    }

    void OnDisable()
    {
        if (buttonBox != null)
            buttonBox.TriggerReceived -= RegisterTrigger;
    }
}
