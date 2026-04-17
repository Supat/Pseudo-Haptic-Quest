using UnityEngine;

public class ModelHandAnimationScript : MonoBehaviour
{
    private const string WRIST_JOINT_PATH = "/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/hand_joint";
    private const string THUMB_PROX_PATH = "/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/thumb_prox";

    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;
    [SerializeField] private GameObject palm;
    [SerializeField] private GameObject pivot;

    private bool isIndexFingerPinching;
    private GameObject rightHandWristJoint;
    private GameObject rightHandThumbProx;
    private Vector3 wristJointOriginalAngles;
    private Vector3 thumbProxOriginalAngles;

    void Start()
    {
        rightHandWristJoint = GameObject.Find(WRIST_JOINT_PATH);
        rightHandThumbProx = GameObject.Find(THUMB_PROX_PATH);
        wristJointOriginalAngles = rightHandWristJoint.transform.eulerAngles;
        thumbProxOriginalAngles = rightHandThumbProx.transform.eulerAngles;
    }

    void Update()
    {
        if (leftHand.IsTracked)
        {
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            if (isIndexFingerPinching)
            {
                rightHandWristJoint.transform.eulerAngles = wristJointOriginalAngles;
                rightHandThumbProx.transform.eulerAngles = thumbProxOriginalAngles;
            }
        }

        if (rightHand.IsTracked && !isIndexFingerPinching)
        {
            rightHandWristJoint.transform.eulerAngles = new Vector3(
                wristJointOriginalAngles.x - palm.transform.rotation.eulerAngles.x,
                wristJointOriginalAngles.y,
                wristJointOriginalAngles.z
            );
        }
    }
}
