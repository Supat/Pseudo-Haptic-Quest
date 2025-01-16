using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExperimentController : MonoBehaviour
{
    private int numberOfTrials = 3;
    private int currentStage = 0;
    private int currentTrial = 0;

    public GameObject palm;

    public GameObject cube;
    private VariableMassObjectBehavior cubeBehavior;
    private MeshRenderer cubeMeshRenderer;

    public GameObject continueButton;
    public GameObject weight1Button;
    public GameObject weight2Button;

    // Start is called before the first frame update
    void Start()
    {
        cubeBehavior = cube.GetComponent<VariableMassObjectBehavior>();
        cubeMeshRenderer = cube.GetComponent<MeshRenderer>();

        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);
        cubeBehavior.SetMass(0.0f);
        cubeMeshRenderer.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if(currentTrial < numberOfTrials)
        {
            switch(currentStage)
            {
                case 1:
                    PresentWeightSample(0.8f);
                    break;
                case 2:
                    HideWeightSample();
                    break;
                case 3:
                    PresentWeightSample(0.2f);
                    break;
                case 4:
                    HideWeightSample();
                    ShowResponseButtons();
                    break;
                case 5:
                    HideResponseButtons();
                    break;
                case 6:
                    AdvanceTrial();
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

    public void PresentWeightSample(float mass)
    {
        cubeBehavior.SetMass(mass);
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

    public void AdvanceTrial()
    {
        currentStage = 0;
        currentTrial += 1;
    }
}
