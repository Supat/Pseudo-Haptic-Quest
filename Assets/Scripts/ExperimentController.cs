using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using TMPro;

public class ExperimentController : MonoBehaviour
{
    private int numberOfTrials = 10;
    private int currentStage = 0;
    private int currentTrial = 0;

    public GameObject hand;
    private PlankHandTrackingScript handScript;
    public GameObject palm;
    public GameObject cube;
    public GameObject uiCanvas;
    public GameObject handModel;

    public OVRHand rightHand;
    public OVRSkeleton rightSkeleton;

    private VariableMassObjectBehavior cubeBehavior;
    private MeshRenderer cubeMeshRenderer;

    public GameObject continueButton;
    public GameObject weight1Button;
    public GameObject weight2Button;

    private float stageHoldStartTime;
    private bool holdStage = false;

    private const float CONTROL_WEIGHT = 0.5f;
    private List<float> EXPERIMENT_WEIGHT = new List<float> { 0.20f, 0.40f, 0.45f, 0.50f, 0.55f, 0.60f, 0.80f };
    private float[,] experimentSequence;
    private int numberOfEntries = 3;
    private bool dataExported = false;

    private int minPalmAngle = 27;
    private int maxPalmAngle = 30;

    private TMP_Text debugText;

    // Start is called before the first frame update
    void Start()
    {
        cubeBehavior = cube.GetComponent<VariableMassObjectBehavior>();
        cubeMeshRenderer = cube.GetComponent<MeshRenderer>();

        handScript = hand.GetComponent<PlankHandTrackingScript>();
        handScript.DisablePinchReset();

        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);
        cubeBehavior.SetMass(0.0f);
        cubeBehavior.DisablePinchReset();
        cubeMeshRenderer.enabled = false;
                
        experimentSequence = new float[numberOfTrials, numberOfEntries];
        for (int i = 0; i < numberOfEntries; i++)
        {
            for (int j = 0; j < numberOfTrials; j++)
            {
                experimentSequence[j, i] = 0.0f;
            }
        }
        GenerateExperimentSequence();

        stageHoldStartTime = System.DateTime.Now.TimeOfDay.Ticks;

        dataExported = false;

        //debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
    }

    // Update is called once per frame
    void Update()
    {
        double wristRelativeAngle = 0.0;
        if (rightHand.IsTracked)
        {
            wristRelativeAngle = (rightSkeleton.transform.rotation.eulerAngles.x - 360) * -1;
            //debugText.text = "R Skeleton Relative Euler Angle (x) : " + wristRelativeAngle.ToString("F2");
        }

        if(currentTrial < numberOfTrials)
        {
            switch(currentStage)
            {
                case 1:
                    HideContinueButton();
                    HideWeightSample();
                    HideHandModel();
                    AdvanceStage();
                    break;
                case 2:
                    PrepareWeightSample(experimentSequence[currentTrial, 0]);
                    HoldStage(10000000f);
                    if (!((wristRelativeAngle >= 0 && wristRelativeAngle <= 10) || (wristRelativeAngle >= 270 && wristRelativeAngle <= 360)))
                    {
                        ResetHoldStage();
                    }
                    break;
                case 3:
                    if (wristRelativeAngle >= minPalmAngle && wristRelativeAngle <= maxPalmAngle)
                    {
                        AdvanceStage();
                    }
                    break;
                case 4:
                    ShowHandModel();
                    PresentWeightSample();
                    HoldStage(50000000f);
                    break;
                case 5:
                    HideWeightSample();
                    HideHandModel();
                    AdvanceStage();
                    break;
                case 6:
                    PrepareWeightSample(experimentSequence[currentTrial, 0]);
                    HoldStage(10000000f);
                    if (!((wristRelativeAngle >= 0 && wristRelativeAngle <= 10) || (wristRelativeAngle >= 270 && wristRelativeAngle <= 360)))
                    {
                        ResetHoldStage();
                    }
                    break;
                case 7:
                    if (wristRelativeAngle >= minPalmAngle && wristRelativeAngle <= maxPalmAngle)
                    {
                        AdvanceStage();
                    }
                    break;
                case 8:
                    ShowHandModel();
                    PresentWeightSample();
                    HoldStage(50000000f);
                    break;
                case 9:
                    HideWeightSample();
                    HideHandModel();
                    uiCanvas.SetActive(true);
                    ShowResponseButtons();
                    break;
                case 10:
                    HideResponseButtons();
                    AdvanceTrial();
                    break;
                default:
                    break;
            }
        }
        else
        {
            if (!dataExported)
            {
                ExportExperimentData();
                dataExported = true;
            }
            currentStage = -1;
        }
    }

    public int GetStage()
    {
        return currentStage;
    }

    public void AdvanceStage()
    {
        if (currentStage == -1)
        {
            Restart();
        }
        else
        {
            currentStage += 1;
        }
    }

    public void RespondWeight1()
    {
        experimentSequence[currentTrial, 2] = 1.0f;
        currentStage += 1;
    }

    public void RespondWeight2()
    {
        experimentSequence[currentTrial, 2] = 2.0f;
        currentStage += 1;
    }

    public void PrepareWeightSample(float mass)
    {
        cubeBehavior.SetMass(mass);
        //cubeBehavior.ResetPosition();
    }

    public void PresentWeightSample()
    {
        cubeMeshRenderer.enabled = true;
    }

    public void HideWeightSample()
    {
        cubeBehavior.SetMass(1.0f);
        cubeMeshRenderer.enabled = false;
    }

    public void ShowResponseButtons()
    {
        weight1Button.SetActive(true);
        weight2Button.SetActive(true);
        continueButton.SetActive(false);
    }

    public void HideResponseButtons()
    {
        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);
    }

    public void ShowContinueButton()
    {
        continueButton.SetActive(true);
    }

    public void HideContinueButton()
    {
        continueButton.SetActive(false);
    }

    public void HideHandModel()
    {
        handModel.SetActive(false);
    }

    public void ShowHandModel()
    {
        handModel.SetActive(true);
    }

    public void AdvanceTrial()
    {
        currentStage = 1;
        currentTrial += 1;
    }

    public void HoldStage(float ticks)
    {
        if (!holdStage)
        {
            holdStage = true;
            stageHoldStartTime = System.DateTime.Now.TimeOfDay.Ticks;
        }
        else
        {
            if (System.DateTime.Now.TimeOfDay.Ticks - stageHoldStartTime >= ticks)
            {
                holdStage = false;
                AdvanceStage();
            }
        }
    }

    public void ResetHoldStage()
    {
        holdStage = false;
    }

    private void GenerateExperimentSequence()
    {

        // Shuffle experiment weight list
        int count = EXPERIMENT_WEIGHT.Count;
        int last = count - 1;
        for (int i = 0; i < last; i++)
        {
            int r = UnityEngine.Random.Range(i, count);
            float tmp = EXPERIMENT_WEIGHT[i];
            EXPERIMENT_WEIGHT[i] = EXPERIMENT_WEIGHT[r];
            EXPERIMENT_WEIGHT[r] = tmp;
        }

        for (int n = 0; n < numberOfTrials; n++)
        {
            int r = UnityEngine.Random.Range(0, 2);
            if (r == 0)
            {
                experimentSequence[n, 0] = EXPERIMENT_WEIGHT[n % count];
                experimentSequence[n, 1] = CONTROL_WEIGHT;
            }
            else
            {
                experimentSequence[n, 0] = CONTROL_WEIGHT;
                experimentSequence[n, 1] = EXPERIMENT_WEIGHT[n % count];
            }
        }
    }

    private void ExportExperimentData()
    {
        string filename = System.DateTime.Now.ToString("yyyyMMddHHmmss") + ".csv";
        string path =Path.Combine(Application.persistentDataPath, filename); 
        using (StreamWriter writer = new StreamWriter(path, true))
        {
            for (int i = 0; i < numberOfTrials; i++)
            {
                writer.WriteLine(experimentSequence[i, 0]+ ", " + experimentSequence[i, 1] + ", " + experimentSequence[i, 2]);
            }
        }
    }

    private void Restart()
    {
        currentTrial = 0;
        currentStage = 0;
        dataExported =false;
        for (int i = 0; i < numberOfEntries; i++)
        {
            for (int j = 0; j < numberOfTrials; j++)
            {
                experimentSequence[j, i] = 0.0f;
            }
        }
        GenerateExperimentSequence();
    }
}
