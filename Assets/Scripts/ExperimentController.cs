using System.Collections.Generic;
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
    private float stageHoldStartTime;
    private bool holdingStage;

    // Streams trial / trigger / wrist rows to disk as they happen. Opened at
    // session start (Start()/Restart(), or the first scanner trigger when
    // synced), closed after the last trial or when the scene shuts down.
    private SessionLogger logger;
    private int triggersLogged;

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
        if (scannerSync == null)
            OpenLogger();
    }

    void OnDestroy()
    {
        CloseLogger(true);
    }

    void OnApplicationQuit()
    {
        CloseLogger(true);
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

        LogTriggers();
        LogWristSample();
        logger?.FlushIfDue();

        if (currentTrial >= numberOfTrials)
        {
            CloseLogger(false);
            currentStage = Stage.Completed;
            return;
        }

        switch (currentStage)
        {
            case Stage.Ready:
                if (waitingForScanner && scannerSync.HasStarted)
                {
                    waitingForScanner = false;
                    OpenLogger();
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
                LogTrial(currentTrial);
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

    // ---- session logging -------------------------------------------------

    private void OpenLogger()
    {
        CloseLogger(false);
        logger = new SessionLogger(scannerSync != null);
        triggersLogged = 0;
    }

    // Write the in-progress trial (if any) when shutting down, then close the files.
    private void CloseLogger(bool shuttingDown)
    {
        if (logger == null) return;
        if (shuttingDown && currentTrial < numberOfTrials && currentStage >= Stage.PrepareWeight1)
            LogTrial(currentTrial);
        logger.Dispose();
        logger = null;
    }

    private void LogTrial(int trial)
    {
        if (logger == null) return;
        float[] times = null;
        if (scannerSync != null)
        {
            times = new float[TIME_COLUMNS];
            for (int c = 0; c < TIME_COLUMNS; c++)
                times[c] = trialTimes[trial, c];
        }
        logger.WriteTrial(experimentSequence[trial, 0], experimentSequence[trial, 1], experimentSequence[trial, 2], times);
    }

    // Every scanner trigger, in session seconds (first trigger = 0), for volume alignment.
    private void LogTriggers()
    {
        if (logger == null || scannerSync == null) return;
        IReadOnlyList<float> triggers = scannerSync.TriggerTimes;
        while (triggersLogged < triggers.Count)
        {
            logger.WriteTrigger(scannerSync.SessionTime(triggers[triggersLogged]));
            triggersLogged++;
        }
    }

    // One wrist reading per frame from the first scanner trigger onwards.
    private void LogWristSample()
    {
        if (logger == null || scannerSync == null || !scannerSync.HasStarted) return;
        float x = wristSource.WristAngleX;
        logger.WriteWrist(scannerSync.Now(), wristSource.IsTracked, x, -Mathf.DeltaAngle(0f, x), currentTrial, (int)currentStage);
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

    private void Restart()
    {
        currentTrial = 0;
        currentStage = Stage.Ready;
        experimentSequence = new float[numberOfTrials, DATA_COLUMNS];
        GenerateExperimentSequence();
        ResetTrialTimes();
        BeginWaitingForScanner();
        if (scannerSync == null)
            OpenLogger();
    }
}
