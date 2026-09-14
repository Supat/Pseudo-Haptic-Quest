using UnityEngine;
using TMPro;

public class ExperimentMessageTextMeshBehavior : MonoBehaviour
{
    [SerializeField] private GameObject controllerObject;
    [Header("Stage cues (optional)")]
    [Tooltip("Shown while the message reads 'Level and relax your wrist' (PrepareWeight stages), hidden otherwise.")]
    [SerializeField] private GameObject fixationObject;
    [Tooltip("Shown while the message reads 'Slowly flex your wrist up...' (WaitForTilt stages), hidden otherwise.")]
    [SerializeField] private GameObject raiseObject;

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
        bool showFixation = false;
        bool showRaise = false;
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
                showFixation = true;
                break;
            case ExperimentController.Stage.WaitForTilt1:
            case ExperimentController.Stage.WaitForTilt2:
                messageText.text = "Slowly flex your wrist up without moving your arm";
                showRaise = true;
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

        SetCueActive(fixationObject, showFixation);
        SetCueActive(raiseObject, showRaise);
    }

    private static void SetCueActive(GameObject cue, bool active)
    {
        if (cue != null && cue.activeSelf != active)
            cue.SetActive(active);
    }
}
