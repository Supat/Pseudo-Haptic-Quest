using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExperimentController : MonoBehaviour
{
    private int numberOfTrials = 10;
    private int currentStage = 0;

    public GameObject palm;
    public GameObject cube;

    public GameObject continueButton;
    public GameObject weight1Button;
    public GameObject weight2Button;

    // Start is called before the first frame update
    void Start()
    {
        weight1Button.SetActive(false);
        weight2Button.SetActive(false);
        continueButton.SetActive(true);
    }

    // Update is called once per frame
    void Update()
    {
        switch(currentStage)
        {
            case 1:
                break;
            default:
                break;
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
}
