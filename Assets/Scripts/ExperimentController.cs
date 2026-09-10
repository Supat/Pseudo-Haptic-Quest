using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class ExperimentController : MonoBehaviour
{
    public enum Stage
    {
        Completed = -1,
        Ready = 0,
        BeginTrial = 1,
        PrepareWeight1 = 2,
        WaitForTilt1 = 3,
        PresentWeight1 = 4,
        TransitionToWeight2 = 5,
        PrepareWeight2 = 6,
        WaitForTilt2 = 7,
        PresentWeight2 = 8,
        Respond = 9,
        RecordResponse = 10
    }

    private const float CONTROL_WEIGHT = 0.5f;
    private const float NEUTRAL_MASS = 1.0f;
    private const float WRIST_LEVEL_HOLD_SECONDS = 1.0f;
    private const float WEIGHT_PRESENT_HOLD_SECONDS = 5.0f;
    private const int MIN_PALM_ANGLE = 27;
    private const int MAX_PALM_ANGLE = 30;
    private const int WRIST_LEVEL_THRESHOLD = 10;
    private const int DATA_COLUMNS = 3;
    private const int TIME_COLUMNS = 4;   // trial start, weight 1 shown, weight 2 shown, response
    private const float TIME_UNSET = -1f;

    private static readonly float[] ExperimentWeights = { 0.20f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.80f };

    [SerializeField] private GameObject hand;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject cube;
    [SerializeField] private GameObject uiCanvas;
    [SerializeField] private GameObject handModel;
    [SerializeField] private WristAngleSource wristSource;
    [SerializeField] private GameObject continueButton;
    [SerializeField] private GameObject weight1Button;
    [SerializeField] private GameObject weight2Button;
    [Header("Scanner sync (optional)")]
    [Tooltip("When assigned, the scene waits for the scanner's first trigger (session t = 0) before showing Continue; the exported CSV then carries timestamps relative to that trigger.")]
    [SerializeField] private ScannerSync scannerSync;
    [Header("Wrist gating")]
    [Tooltip("Require the wrist to be level for the hold period and then flexed into the 27-30 degree window before each weight is shown. Off in the MRI scene: the hold simply elapses and the tilt stage is skipped.")]
    [SerializeField] private bool requireWristPose = true;
    [Tooltip("Only when Require Wrist Pose is off: extra seconds to wait in the tilt stage (after the 1 s level pause) before the hand and cube are shown.")]
    [SerializeField] private float preShowDelaySeconds = 0f;

    private PlankHandTrackingScript handScript;
    private VariableMassObjectBehavior cubeBehavior;
    private MeshRenderer cubeMeshRenderer;

    private int numberOfTrials = 10;
    private Stage currentStage = Stage.Ready;
    private int currentTrial;
    private float[,] experimentSequence;
    private float[,] trialTimes;
    private bool waitingForScanner;
    private readonly List<WristSample> wristLog = new List<WristSample>();

    // One wrist reading per frame, recorded from the first scanner trigger onwards.
    private struct WristSample
    {
        public float time;        // session seconds
        public bool tracked;
        public float wristX;      // source value, OVR convention [0, 360)
        public float tilt;        // signed tilt, experiment convention (flex = positive)
        public int trial;
        public Stage stage;
    }
    private float stageHoldStartTime;
    private bool holdingStage;
    private bool dataExported;

    void Start()
    {
        cubeBehavior = cube.GetComponent<VariableMassObjectBehavior>();
        cubeMeshRenderer = cube.GetComponent<MeshRenderer>();
        handScript = hand.GetComponent<PlankHandTrackingScript>();

        handScript.DisablePinchReset();
        cubeBehavior.DisablePinchReset();
        cubeBehavior.SetMass(0.0f);
        cubeMeshRenderer.enabled = false;

        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);

        experimentSequence = new float[numberOfTrials, DATA_COLUMNS];
        GenerateExperimentSequence();
        ResetTrialTimes();
        BeginWaitingForScanner();

        stageHoldStartTime = Time.realtimeSinceStartup;
        dataExported = false;
    }

    /// <summary>True while the session is waiting for the scanner's first trigger (Continue is hidden).</summary>
    public bool IsWaitingForScanner => waitingForScanner;

    // With a ScannerSync assigned, hide Continue until the first trigger arrives.
    private void BeginWaitingForScanner()
    {
        if (scannerSync == null) return;
        scannerSync.ResetSession();
        waitingForScanner = true;
        HideContinueButton();
    }

    void Update()
    {
        double wristAngle = 0.0;
        if (wristSource.IsTracked)
        {
            wristAngle = (wristSource.WristAngleX - 360) * -1;
        }

        RecordWristSample();

        if (currentTrial >= numberOfTrials)
        {
            if (!dataExported)
            {
                ExportExperimentData();
                dataExported = true;
            }
            currentStage = Stage.Completed;
            return;
        }

        switch (currentStage)
        {
            case Stage.Ready:
                if (waitingForScanner && scannerSync.HasStarted)
                {
                    waitingForScanner = false;
                    ShowContinueButton();
                }
                break;

            case Stage.BeginTrial:
                HideContinueButton();
                HideWeightSample();
                HideHandModel();
                RecordTime(0);
                AdvanceStage();
                break;

            case Stage.PrepareWeight1:
            case Stage.PrepareWeight2:
                int weightIndex = (currentStage == Stage.PrepareWeight1) ? 0 : 1;
                PrepareWeightSample(experimentSequence[currentTrial, weightIndex]);
                HoldStage(WRIST_LEVEL_HOLD_SECONDS);
                if (requireWristPose && !IsWristLevel(wristAngle))
                    ResetHoldStage();
                break;

            case Stage.WaitForTilt1:
            case Stage.WaitForTilt2:
                if (!requireWristPose)
                    HoldStage(preShowDelaySeconds);
                else if (wristAngle >= MIN_PALM_ANGLE && wristAngle <= MAX_PALM_ANGLE)
                    AdvanceStage();
                break;

            case Stage.PresentWeight1:
            case Stage.PresentWeight2:
                if (!holdingStage)
                    RecordTime(currentStage == Stage.PresentWeight1 ? 1 : 2);
                ShowHandModel();
                PresentWeightSample();
                HoldStage(WEIGHT_PRESENT_HOLD_SECONDS);
                break;

            case Stage.TransitionToWeight2:
                HideWeightSample();
                HideHandModel();
                AdvanceStage();
                break;

            case Stage.Respond:
                HideWeightSample();
                HideHandModel();
                uiCanvas.SetActive(true);
                ShowResponseButtons();
                break;

            case Stage.RecordResponse:
                HideResponseButtons();
                AdvanceTrial();
                break;
        }
    }

    public Stage GetStage()
    {
        return currentStage;
    }

    public void AdvanceStage()
    {
        if (currentStage == Stage.Completed)
            Restart();
        else if (waitingForScanner)
            return;                     // Continue is ignored until the scanner has started
        else
            currentStage = (Stage)((int)currentStage + 1);
    }

    public void RespondWeight1()
    {
        experimentSequence[currentTrial, 2] = 1.0f;
        RecordTime(3);
        currentStage = (Stage)((int)currentStage + 1);
    }

    public void RespondWeight2()
    {
        experimentSequence[currentTrial, 2] = 2.0f;
        RecordTime(3);
        currentStage = (Stage)((int)currentStage + 1);
    }

    private void RecordWristSample()
    {
        if (scannerSync == null || !scannerSync.HasStarted) return;
        float x = wristSource.WristAngleX;
        wristLog.Add(new WristSample
        {
            time = scannerSync.Now(),
            tracked = wristSource.IsTracked,
            wristX = x,
            tilt = -Mathf.DeltaAngle(0f, x),
            trial = currentTrial,
            stage = currentStage
        });
    }

    private void RecordTime(int column)
    {
        if (scannerSync == null || currentTrial >= numberOfTrials) return;
        trialTimes[currentTrial, column] = scannerSync.Now();
    }

    private void ResetTrialTimes()
    {
        trialTimes = new float[numberOfTrials, TIME_COLUMNS];
        for (int i = 0; i < numberOfTrials; i++)
            for (int c = 0; c < TIME_COLUMNS; c++)
                trialTimes[i, c] = TIME_UNSET;
    }

    private void PrepareWeightSample(float mass)
    {
        cubeBehavior.SetMass(mass);
    }

    private void PresentWeightSample()
    {
        cubeMeshRenderer.enabled = true;
    }

    private void HideWeightSample()
    {
        cubeBehavior.SetMass(NEUTRAL_MASS);
        cubeMeshRenderer.enabled = false;
    }

    private void ShowResponseButtons()
    {
        weight1Button.SetActive(true);
        weight2Button.SetActive(true);
        continueButton.SetActive(false);
    }

    private void HideResponseButtons()
    {
        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);
    }

    private void ShowContinueButton()
    {
        continueButton.SetActive(true);
    }

    private void HideContinueButton()
    {
        continueButton.SetActive(false);
    }

    private void HideHandModel()
    {
        handModel.SetActive(false);
    }

    private void ShowHandModel()
    {
        handModel.SetActive(true);
    }

    private void AdvanceTrial()
    {
        currentStage = Stage.BeginTrial;
        currentTrial++;
    }

    private void HoldStage(float seconds)
    {
        if (!holdingStage)
        {
            holdingStage = true;
            stageHoldStartTime = Time.realtimeSinceStartup;
        }
        else if (Time.realtimeSinceStartup - stageHoldStartTime >= seconds)
        {
            holdingStage = false;
            AdvanceStage();
        }
    }

    private void ResetHoldStage()
    {
        holdingStage = false;
    }

    private bool IsWristLevel(double wristAngle)
    {
        return (wristAngle >= 0 && wristAngle <= WRIST_LEVEL_THRESHOLD)
            || (wristAngle >= 270 && wristAngle <= 360);
    }

    private void GenerateExperimentSequence()
    {
        List<float> shuffled = new List<float>(ExperimentWeights);
        int count = shuffled.Count;
        for (int i = 0; i < count - 1; i++)
        {
            int r = UnityEngine.Random.Range(i, count);
            float tmp = shuffled[i];
            shuffled[i] = shuffled[r];
            shuffled[r] = tmp;
        }

        for (int n = 0; n < numberOfTrials; n++)
        {
            if (UnityEngine.Random.Range(0, 2) == 0)
            {
                experimentSequence[n, 0] = shuffled[n % count];
                experimentSequence[n, 1] = CONTROL_WEIGHT;
            }
            else
            {
                experimentSequence[n, 0] = CONTROL_WEIGHT;
                experimentSequence[n, 1] = shuffled[n % count];
            }
            experimentSequence[n, 2] = 0.0f;
        }
    }

    private void ExportExperimentData()
    {
        string stamp = System.DateTime.Now.ToString("yyyyMMddHHmmss");
        string path = Path.Combine(Application.persistentDataPath, stamp + ".csv");
        using (StreamWriter writer = new StreamWriter(path, true))
        {
            if (scannerSync != null)
                writer.WriteLine("weight1_kg, weight2_kg, response, trial_start_s, weight1_shown_s, weight2_shown_s, response_s");

            for (int i = 0; i < numberOfTrials; i++)
            {
                string line = experimentSequence[i, 0] + ", " + experimentSequence[i, 1] + ", " + experimentSequence[i, 2];
                if (scannerSync != null)
                {
                    for (int c = 0; c < TIME_COLUMNS; c++)
                        line += ", " + trialTimes[i, c].ToString("0.000");
                }
                writer.WriteLine(line);
            }
        }
        Debug.Log("[Experiment] Trial data written to " + path);

        if (scannerSync == null) return;

        // Every scanner trigger, in session seconds (first trigger = 0), for volume alignment.
        string triggerPath = Path.Combine(Application.persistentDataPath, stamp + "_triggers.csv");
        using (StreamWriter writer = new StreamWriter(triggerPath, false))
        {
            writer.WriteLine("trigger_s");
            foreach (float t in scannerSync.TriggerTimes)
                writer.WriteLine(scannerSync.SessionTime(t).ToString("0.000"));
        }
        Debug.Log("[Experiment] " + scannerSync.TriggerTimes.Count + " scanner triggers written to " + triggerPath);

        // Per-frame wrist angle from the first trigger onwards.
        string wristPath = Path.Combine(Application.persistentDataPath, stamp + "_wrist.csv");
        using (StreamWriter writer = new StreamWriter(wristPath, false))
        {
            writer.WriteLine("t_s, tracked, wrist_x_deg, tilt_deg, trial, stage");
            foreach (WristSample w in wristLog)
            {
                writer.WriteLine(w.time.ToString("0.000") + ", " + (w.tracked ? 1 : 0) + ", "
                    + w.wristX.ToString("0.00") + ", " + w.tilt.ToString("0.00") + ", "
                    + w.trial + ", " + (int)w.stage);
            }
        }
        Debug.Log("[Experiment] " + wristLog.Count + " wrist samples written to " + wristPath);
    }

    private void Restart()
    {
        currentTrial = 0;
        currentStage = Stage.Ready;
        dataExported = false;
        experimentSequence = new float[numberOfTrials, DATA_COLUMNS];
        GenerateExperimentSequence();
        ResetTrialTimes();
        wristLog.Clear();
        BeginWaitingForScanner();
    }
}
