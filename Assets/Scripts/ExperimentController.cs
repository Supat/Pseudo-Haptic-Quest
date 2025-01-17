using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExperimentController : MonoBehaviour
{
    private int numberOfTrials = 5;
    private int currentStage = 0;
    private int currentTrial = 0;

    public GameObject hand;
    private PlankHandTrackingScript handScript;
    public GameObject palm;
    public GameObject cube;
    public GameObject uiCanvas;

    private VariableMassObjectBehavior cubeBehavior;
    private MeshRenderer cubeMeshRenderer;

    public GameObject continueButton;
    public GameObject weight1Button;
    public GameObject weight2Button;

    private float stageHoldStartTime;
    private bool holdStage = false;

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

        stageHoldStartTime = System.DateTime.Now.TimeOfDay.Ticks;
    }

    // Update is called once per frame
    void Update()
    {
        if(currentTrial < numberOfTrials)
        {
            switch(currentStage)
            {
                case 1:
                    HideContinueButton();
                    HideWeightSample();
                    uiCanvas.SetActive(false);
                    HoldStage(30000000f);
                    if (!(palm.transform.rotation.eulerAngles.x >= 0 && palm.transform.rotation.eulerAngles.x <= 15))
                    {
                        uiCanvas.SetActive(true);
                        ResetHoldStage();
                    }
                    break;
                case 2:
                    PrepareWeightSample(0.8f);
                    AdvanceStage();
                    break;
                case 3:
                    PresentWeightSample();
                    HoldStage(50000000f);
                    break;
                case 4:
                    HideWeightSample();
                    uiCanvas.SetActive(false);
                    HoldStage(30000000f);
                    if (!(palm.transform.rotation.eulerAngles.x >= 0 && palm.transform.rotation.eulerAngles.x <= 15))
                    {
                        uiCanvas.SetActive(true);
                        ResetHoldStage();
                    }
                    break;
                case 5:
                    PrepareWeightSample(0.2f);
                    AdvanceStage();
                    break;
                case 6:
                    PresentWeightSample();
                    HoldStage(50000000f);
                    break;
                case 7:
                    HideWeightSample();
                    uiCanvas.SetActive(true);
                    ShowResponseButtons();
                    break;
                case 8:
                    HideResponseButtons();
                    AdvanceTrial();
                    break;
                case 9:
                    break;
                default:
                    break;
            }
        }
        else
        {
            currentStage = -1;
        }
    }

    public int GetStage()
    {
        return currentStage;
    }

    public void AdvanceStage()
    {
        currentStage += 1;
    }

    public void RespondWeight1()
    {
        currentStage += 1;
    }

    public void RespondWeight2()
    {
        currentStage += 1;
    }

    public void PrepareWeightSample(float mass)
    {
        cubeBehavior.SetMass(mass);
        cubeBehavior.ResetPosition();
    }

    public void PresentWeightSample()
    {
        cubeMeshRenderer.enabled = true;
    }

    public void HideWeightSample()
    {
        cubeBehavior.SetMass(0.0f);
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
}
