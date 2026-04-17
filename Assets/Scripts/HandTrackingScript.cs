using UnityEngine;
using TMPro;

public class HandTrackingScript : MonoBehaviour
{
    private const float ANIMATION_SPEED = 5.0f;
    private const float FORWARD_OFFSET = 0.1f;

    [SerializeField] private Camera sceneCamera;
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private OVRSkeleton skeleton;

    private bool isIndexFingerPinching;
    private float step;
    private LineRenderer line;
    private TMP_Text debugText;

    void Start()
    {
        transform.position = sceneCamera.transform.position + sceneCamera.transform.forward * 1.0f;
        line = GetComponent<LineRenderer>();
        debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
    }

    void Update()
    {
        step = ANIMATION_SPEED * Time.deltaTime;

        if (leftHand.IsTracked)
        {
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            if (isIndexFingerPinching)
            {
                debugText.text = "Pinch";
                MoveTowardsRightHand();
            }
            else
            {
                line.enabled = false;
            }
        }
    }

    private void MoveTowardsRightHand()
    {
        Vector3 targetPosition = rightHand.transform.position + rightHand.transform.forward * FORWARD_OFFSET;
        Quaternion targetRotation = Quaternion.LookRotation(transform.position - rightHand.transform.position);

        transform.position = Vector3.Lerp(transform.position, targetPosition, step);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, step);
    }
}
