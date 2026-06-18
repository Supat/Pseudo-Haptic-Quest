using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

/// <summary>
/// Wrist angle delivered by an external tracking program over TCP. Unity acts as
/// the client: it dials <see cref="host"/>:<see cref="port"/> and reads
/// newline-delimited JSON frames of the form
///
///   {"frame":42,"t":1718638655.12,"wrists":[{"side":"right","angle_deg":168.4}]}
///
/// keeping the latest angle for the wrist whose side matches <see cref="side"/>.
///
/// Networking runs on a background thread; <see cref="WristAngleX"/> and
/// <see cref="IsTracked"/> are read from the main thread. IsTracked reports false
/// when no fresh sample has arrived within <see cref="trackingTimeoutSeconds"/>,
/// mirroring OVRHand.IsTracked so the experiment's stage gating behaves the same
/// way when the feed drops. Use this source in the flat-screen Windows scene.
/// </summary>
public class TcpWristAngleSource : WristAngleSource
{
    [Header("Connection")]
    [SerializeField] private string host = "127.0.0.1";
    [SerializeField] private int port = 5005;
    [Tooltip("Which wrist entry in the JSON frame to read (\"left\" or \"right\").")]
    [SerializeField] private string side = "right";

    [Header("Timing")]
    [Tooltip("Seconds without a fresh sample before IsTracked reports false.")]
    [SerializeField] private float trackingTimeoutSeconds = 0.5f;
    [Tooltip("Seconds to wait before retrying after a failed or dropped connection.")]
    [SerializeField] private float reconnectDelaySeconds = 1.0f;

    [Header("Diagnostics")]
    [Tooltip("Log connection status (connecting, connected, dropped, retrying) to the Console.")]
    [SerializeField] private bool logStatus = true;
    [Tooltip("Log the latest received wrist angle every frame. Verbose - for debugging the feed.")]
    [SerializeField] private bool logAngle = false;

    private const string LogTag = "[WristTCP]";

    private Thread worker;
    private TcpClient client;
    private volatile bool running;
    private volatile float latestAngle;
    private long lastSampleTicks;

    public override bool IsTracked
    {
        get
        {
            long last = Interlocked.Read(ref lastSampleTicks);
            if (last == 0) return false;
            double ageSeconds = (DateTime.UtcNow.Ticks - last) / (double)TimeSpan.TicksPerSecond;
            return ageSeconds <= trackingTimeoutSeconds;
        }
    }

    public override float WristAngleX => latestAngle;

    void OnEnable()
    {
        running = true;
        worker = new Thread(Worker) { IsBackground = true, Name = "TcpWristAngleSource" };
        worker.Start();
    }

    void Update()
    {
        if (logAngle)
            Debug.Log($"{LogTag} {side} angle = {WristAngleX:0.0}  (tracked: {IsTracked})");
    }

    void OnDisable()
    {
        running = false;
        // Closing the socket unblocks a worker thread parked in ReadLine().
        try { client?.Close(); } catch { /* already closed */ }
        if (worker != null && worker.IsAlive)
            worker.Join(500);
        worker = null;
        Log($"Stopped (was {host}:{port}).");
    }

    private void Worker()
    {
        while (running)
        {
            try
            {
                client = new TcpClient();
                Log($"Connecting to {host}:{port} ...");
                client.Connect(host, port);
                Log($"Connected to {host}:{port}. Reading '{side}' wrist.");
                using (StreamReader reader = new StreamReader(client.GetStream()))
                {
                    while (running)
                    {
                        string line = reader.ReadLine();
                        if (line == null)                   // server closed the connection
                        {
                            Log($"Connection to {host}:{port} closed by the remote end.");
                            break;
                        }
                        if (line.Length > 0) ParseAndStore(line);
                    }
                }
            }
            catch (Exception e)
            {
                // Server not up yet, or the connection dropped. Fall through and retry.
                if (running)
                    LogWarning($"Connection to {host}:{port} failed: {e.Message}");
            }
            finally
            {
                try { client?.Close(); } catch { /* already closed */ }
                client = null;
            }

            if (running)
            {
                Log($"Retrying in {reconnectDelaySeconds:0.##}s ...");
                Thread.Sleep(Mathf.Max(1, (int)(reconnectDelaySeconds * 1000f)));
            }
        }
    }

    private void Log(string message)
    {
        if (logStatus) Debug.Log($"{LogTag} {message}");
    }

    private void LogWarning(string message)
    {
        if (logStatus) Debug.LogWarning($"{LogTag} {message}");
    }

    private void ParseAndStore(string line)
    {
        WristFrame frame;
        try { frame = JsonUtility.FromJson<WristFrame>(line); }
        catch (Exception) { return; }                       // skip malformed frames

        if (frame == null || frame.wrists == null) return;

        foreach (WristSample sample in frame.wrists)
        {
            if (sample != null && sample.side == side)
            {
                latestAngle = sample.angle_deg;
                Interlocked.Exchange(ref lastSampleTicks, DateTime.UtcNow.Ticks);
                return;
            }
        }
    }

    [Serializable]
    private class WristFrame
    {
        public int frame;
        public double t;
        public WristSample[] wrists;
    }

    [Serializable]
    private class WristSample
    {
        public string side;
        public float angle_deg;
    }
}
