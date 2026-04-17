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

    private static readonly float[] ExperimentWeights = { 0.20f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.80f };

    [SerializeField] private GameObject hand;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject cube;
    [SerializeField] private GameObject uiCanvas;
    [SerializeField] private GameObject handModel;
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private OVRSkeleton rightSkeleton;
    [SerializeField] private GameObject continueButton;
    [SerializeField] private GameObject weight1Button;
    [SerializeField] private GameObject weight2Button;

    private PlankHandTrackingScript handScript;
    private VariableMassObjectBehavior cubeBehavior;
    private MeshRenderer cubeMeshRenderer;

    private int numberOfTrials = 10;
    private Stage currentStage = Stage.Ready;
    private int currentTrial;
    private float[,] experimentSequence;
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

        stageHoldStartTime = Time.realtimeSinceStartup;
        dataExported = false;
    }

    void Update()
    {
        double wristAngle = 0.0;
        if (rightHand.IsTracked)
        {
            wristAngle = (rightSkeleton.transform.rotation.eulerAngles.x - 360) * -1;
        }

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
            case Stage.BeginTrial:
                HideContinueButton();
                HideWeightSample();
                HideHandModel();
                AdvanceStage();
                break;

            case Stage.PrepareWeight1:
            case Stage.PrepareWeight2:
                int weightIndex = (currentStage == Stage.PrepareWeight1) ? 0 : 1;
                PrepareWeightSample(experimentSequence[currentTrial, weightIndex]);
                HoldStage(WRIST_LEVEL_HOLD_SECONDS);
                if (!IsWristLevel(wristAngle))
                    ResetHoldStage();
                break;

            case Stage.WaitForTilt1:
            case Stage.WaitForTilt2:
                if (wristAngle >= MIN_PALM_ANGLE && wristAngle <= MAX_PALM_ANGLE)
                    AdvanceStage();
                break;

            case Stage.PresentWeight1:
            case Stage.PresentWeight2:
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
        else
            currentStage = (Stage)((int)currentStage + 1);
    }

    public void RespondWeight1()
    {
        experimentSequence[currentTrial, 2] = 1.0f;
        currentStage = (Stage)((int)currentStage + 1);
    }

    public void RespondWeight2()
    {
        experimentSequence[currentTrial, 2] = 2.0f;
        currentStage = (Stage)((int)currentStage + 1);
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
        string filename = System.DateTime.Now.ToString("yyyyMMddHHmmss") + ".csv";
        string path = Path.Combine(Application.persistentDataPath, filename);
        using (StreamWriter writer = new StreamWriter(path, true))
        {
            for (int i = 0; i < numberOfTrials; i++)
            {
                writer.WriteLine(experimentSequence[i, 0] + ", " + experimentSequence[i, 1] + ", " + experimentSequence[i, 2]);
            }
        }
    }

    private void Restart()
    {
        currentTrial = 0;
        currentStage = Stage.Ready;
        dataExported = false;
        experimentSequence = new float[numberOfTrials, DATA_COLUMNS];
        GenerateExperimentSequence();
    }
}
