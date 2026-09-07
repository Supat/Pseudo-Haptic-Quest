using UnityEngine;
using TMPro;

public class ExperimentMessageTextMeshBehavior : MonoBehaviour
{
    [SerializeField] private GameObject controllerObject;

    private ExperimentController controller;
    private TMP_Text messageText;

    void Start()
    {
        controller = controllerObject.GetComponent<ExperimentController>();
        messageText = GetComponentInParent<TMP_Text>();
    }

    void Update()
    {
        ExperimentController.Stage stage = controller.GetStage();
        switch (stage)
        {
            case ExperimentController.Stage.Completed:
                messageText.text = "Completed";
                break;
            case ExperimentController.Stage.Ready:
                messageText.text = controller.IsWaitingForScanner
                    ? "Waiting for the scanner to start..."
                    : "Press 'Continue' when you are ready";
                break;
            case ExperimentController.Stage.PrepareWeight1:
            case ExperimentController.Stage.PrepareWeight2:
                messageText.text = "Level and relax your wrist";
                break;
            case ExperimentController.Stage.WaitForTilt1:
            case ExperimentController.Stage.WaitForTilt2:
                messageText.text = "Slowly flex your wrist up without moving your arm";
                break;
            case ExperimentController.Stage.PresentWeight1:
            case ExperimentController.Stage.PresentWeight2:
                messageText.text = "Observe the cube in your right hand";
                break;
            case ExperimentController.Stage.Respond:
                messageText.text = "Which cube feels heavier?";
                break;
            default:
                messageText.text = "";
                break;
        }
    }
}
