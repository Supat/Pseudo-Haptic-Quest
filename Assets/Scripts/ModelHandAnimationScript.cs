using UnityEngine;

/// <summary>
/// Rotates the wrist joint of the skinned SteamVR hand model to follow the palm
/// (plank) tilt. Tracking is gated on <see cref="wristSource"/> when one is
/// assigned (Quest or TCP feed, so this also works on a flat-screen PC build);
/// otherwise it falls back to the right <see cref="OVRHand"/> as before.
/// </summary>
public class ModelHandAnimationScript : MonoBehaviour
{
    private const string WRIST_JOINT_PATH = "/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/hand_joint";
    private const string THUMB_PROX_PATH = "/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/thumb_prox";

    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;
    [Tooltip("Optional. When assigned, tracking is gated on this source instead of the right OVRHand.")]
    [SerializeField] private WristAngleSource wristSource;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject pivot;

    private bool isIndexFingerPinching;
    private GameObject rightHandWristJoint;
    private GameObject rightHandThumbProx;
    private Vector3 wristJointOriginalAngles;
    private Vector3 thumbProxOriginalAngles;

    private bool IsRightHandTracked =>
        wristSource != null ? wristSource.IsTracked : (rightHand != null && rightHand.IsTracked);

    void Start()
    {
        rightHandWristJoint = GameObject.Find(WRIST_JOINT_PATH);
        rightHandThumbProx = GameObject.Find(THUMB_PROX_PATH);
        wristJointOriginalAngles = rightHandWristJoint.transform.eulerAngles;
        thumbProxOriginalAngles = rightHandThumbProx.transform.eulerAngles;
    }

    void Update()
    {
        if (leftHand != null && leftHand.IsTracked)
        {
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            if (isIndexFingerPinching)
            {
                rightHandWristJoint.transform.eulerAngles = wristJointOriginalAngles;
                rightHandThumbProx.transform.eulerAngles = thumbProxOriginalAngles;
            }
        }

        if (IsRightHandTracked && !isIndexFingerPinching)
        {
            rightHandWristJoint.transform.eulerAngles = new Vector3(
                wristJointOriginalAngles.x - palm.transform.rotation.eulerAngles.x,
                wristJointOriginalAngles.y,
                wristJointOriginalAngles.z
            );
        }
    }
}
