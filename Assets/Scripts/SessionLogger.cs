using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Streams one experiment session to disk as it happens, so an aborted run
/// (editor stopped, build closed, crash) keeps everything written so far.
///
/// Files are created in <see cref="Application.persistentDataPath"/>, named by
/// the time the session started:
///   &lt;stamp&gt;.csv           one row per completed trial
///   &lt;stamp&gt;_triggers.csv  one row per scanner trigger      (timing sessions only)
///   &lt;stamp&gt;_wrist.csv     one row per frame of wrist angle (timing sessions only)
///
/// Trial and trigger rows are flushed immediately; wrist rows are buffered and
/// flushed by <see cref="FlushIfDue"/> about once a second.
/// </summary>
public class SessionLogger : IDisposable
{
    private const string LogTag = "[SessionLog]";
    private const float WRIST_FLUSH_INTERVAL_SECONDS = 1f;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public string Stamp { get; }
    public string TrialPath { get; }
    public string TriggerPath { get; }
    public string WristPath { get; }
    public bool WithTiming { get; }
    public int TrialRows { get; private set; }
    public int TriggerRows { get; private set; }
    public int WristRows { get; private set; }
    public bool IsOpen => trials != null;

    private StreamWriter trials;
    private StreamWriter triggers;
    private StreamWriter wrist;
    private float lastWristFlush;

    /// <param name="withTiming">True for scanner-synced sessions: adds the timing columns and the trigger/wrist files.</param>
    public SessionLogger(bool withTiming)
    {
        WithTiming = withTiming;
        Stamp = DateTime.Now.ToString("yyyyMMddHHmmss");
        string dir = Application.persistentDataPath;
        Directory.CreateDirectory(dir);

        TrialPath = Path.Combine(dir, Stamp + ".csv");
        trials = new StreamWriter(TrialPath, false) { AutoFlush = true };
        if (withTiming)
            trials.WriteLine("weight1_kg, weight2_kg, response, trial_start_s, weight1_shown_s, weight2_shown_s, response_s");

        if (withTiming)
        {
            TriggerPath = Path.Combine(dir, Stamp + "_triggers.csv");
            triggers = new StreamWriter(TriggerPath, false) { AutoFlush = true };
            triggers.WriteLine("trigger_s");

            WristPath = Path.Combine(dir, Stamp + "_wrist.csv");
            wrist = new StreamWriter(WristPath, false);
            wrist.WriteLine("t_s, tracked, wrist_x_deg, tilt_deg, trial, stage");
            lastWristFlush = Time.realtimeSinceStartup;
        }

        Debug.Log($"{LogTag} session {Stamp} opened in {dir}");
    }

    /// <summary>Append one trial. <paramref name="times"/> is ignored unless the session has timing; pass null otherwise.</summary>
    public void WriteTrial(float weight1, float weight2, float response, float[] times)
    {
        if (trials == null) return;
        string line = F(weight1) + ", " + F(weight2) + ", " + F(response);
        if (WithTiming && times != null)
        {
            foreach (float t in times)
                line += ", " + t.ToString("0.000", Inv);
        }
        trials.WriteLine(line);
        TrialRows++;
    }

    public void WriteTrigger(float sessionSeconds)
    {
        if (triggers == null) return;
        triggers.WriteLine(sessionSeconds.ToString("0.000", Inv));
        TriggerRows++;
    }

    public void WriteWrist(float sessionSeconds, bool tracked, float wristX, float tilt, int trial, int stage)
    {
        if (wrist == null) return;
        wrist.WriteLine(sessionSeconds.ToString("0.000", Inv) + ", " + (tracked ? 1 : 0) + ", "
            + wristX.ToString("0.00", Inv) + ", " + tilt.ToString("0.00", Inv) + ", " + trial + ", " + stage);
        WristRows++;
    }

    /// <summary>Flush the buffered wrist rows if the flush interval has elapsed. Call once per frame.</summary>
    public void FlushIfDue()
    {
        if (wrist == null) return;
        float now = Time.realtimeSinceStartup;
        if (now - lastWristFlush < WRIST_FLUSH_INTERVAL_SECONDS) return;
        wrist.Flush();
        lastWristFlush = now;
    }

    /// <summary>Flush and close all files. Safe to call more than once.</summary>
    public void Dispose()
    {
        if (trials == null) return;
        try { trials.Dispose(); } catch { /* best effort */ }
        try { triggers?.Dispose(); } catch { /* best effort */ }
        try { wrist?.Dispose(); } catch { /* best effort */ }
        trials = null; triggers = null; wrist = null;
        Debug.Log($"{LogTag} session {Stamp} closed: {TrialRows} trials -> {TrialPath}"
            + (WithTiming ? $"; {TriggerRows} triggers -> {TriggerPath}; {WristRows} wrist samples -> {WristPath}" : ""));
    }

    // Weights/response were previously written with float.ToString(); keep that look but culture-invariant.
    private static string F(float v) => v.ToString(Inv);
}
