using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ExperimentMessageTextMeshBehavior : MonoBehaviour
{
    public GameObject controllerObject;

    private ExperimentController controller;
    private TMP_Text messageText;

    private int experimentStage = 0;

    // Start is called before the first frame update
    void Start()
    {
        controller = controllerObject.GetComponent<ExperimentController>();
        messageText = GetComponentInParent<TMP_Text>();
    }

    // Update is called once per frame
    void Update()
    {
        experimentStage = controller.GetStage();
        switch(experimentStage)
        {
            case -1:
                messageText.text = "Completed";
                break;
            case 0:
                messageText.text = "Press 'Continue' when you are ready";
                break;
            case 1:
                messageText.text = "Hold your right palm up until this message disappear";
                break;
            case 3:
                messageText.text = "Observe the cube in your right hand";
                break;
            case 4:
                messageText.text = "Hold your right palm up until this message disappear";
                break;
            case 6:
                messageText.text = "Observe the cube in your right hand";
                break;
            case 7:
                messageText.text = "Which cube feels heavier?";
                break;
            default:
                messageText.text = "";
                break;
        }
        //messageText.text = experimentStage.ToString();
    }
}
