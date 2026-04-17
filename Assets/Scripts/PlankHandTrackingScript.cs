using UnityEngine;

public class PlankHandTrackingScript : MonoBehaviour
{
    private const float ANGLE_OFFSET = 360.0f;

    [SerializeField] private Camera sceneCamera;
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private OVRSkeleton rightSkeleton;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject pivot;

    private bool isIndexFingerPinching;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Rigidbody plankRigidbody;
    private HingeJoint hingeJoint;
    private bool pinchResetEnabled = true;

    void Awake()
    {
        originalPos = transform.position;
        originalRot = transform.rotation;
    }

    void Start()
    {
        plankRigidbody = palm.GetComponent<Rigidbody>();
        hingeJoint = pivot.GetComponent<HingeJoint>();
    }

    void Update()
    {
        if (leftHand.IsTracked)
        {
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            if (isIndexFingerPinching && pinchResetEnabled)
            {
                plankRigidbody.detectCollisions = false;
                transform.position = originalPos;
                transform.rotation = originalRot;
                JointSpring spring = hingeJoint.spring;
                spring.targetPosition = 0.0f;
                hingeJoint.spring = spring;
            }
            else
            {
                plankRigidbody.detectCollisions = true;
            }
        }

        if (rightHand.IsTracked)
        {
            if (!isIndexFingerPinching || !pinchResetEnabled)
            {
                float relativeAngle = rightSkeleton.transform.rotation.eulerAngles.x - ANGLE_OFFSET;
                JointSpring spring = hingeJoint.spring;
                spring.targetPosition = relativeAngle;
                hingeJoint.spring = spring;
            }
        }
    }

    public void DisablePinchReset()
    {
        pinchResetEnabled = false;
    }
}
