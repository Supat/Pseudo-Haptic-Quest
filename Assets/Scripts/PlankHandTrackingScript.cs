using UnityEngine;

public class PlankHandTrackingScript : MonoBehaviour
{
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private WristAngleSource wristSource;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject pivot;
    [Tooltip("Log the hinge target angle every frame. For debugging the wrist feed.")]
    [SerializeField] private bool logAngle = false;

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
        if (leftHand != null && leftHand.IsTracked)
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

        if (wristSource.IsTracked)
        {
            if (!isIndexFingerPinching || !pinchResetEnabled)
            {
                // Sources report a [0, 360) euler x; the hinge spring wants a plain
                // signed angle, so map 332 -> -28 rather than winding a full turn.
                float relativeAngle = Mathf.DeltaAngle(0f, wristSource.WristAngleX);
                if (logAngle)
                    Debug.Log($"[Plank] hinge target = {relativeAngle:0.0}");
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
