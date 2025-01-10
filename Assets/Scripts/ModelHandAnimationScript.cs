using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ModelHandAnimationScript : MonoBehaviour
{
    public OVRHand leftHand;
    public OVRHand rightHand;
    public GameObject palm;
    public GameObject pivot;

    private bool isIndexFingerPinching;
    private GameObject rightHandWristJoint;
    private GameObject rightHandThumbProx;
    private TMP_Text debugText;

    private Vector3 rightHandWristJointOriginalPos;
    private Quaternion rightHandWristJointOriginalRot;
    private Vector3 rightHandWristJointOriginalEulerAngles;
    private Vector3 rightHandThumbProxOriginalEulerAngles;

    // Start is called before the first frame update
    void Start()
    {
        debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
        rightHandWristJoint = GameObject.Find("/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/hand_joint");
        rightHandThumbProx = GameObject.Find("/Hand/SteamVR_male_hand_right/vr_hand_male_armature/forearm/thumb_prox");
        rightHandWristJointOriginalEulerAngles = rightHandWristJoint.transform.eulerAngles;
        rightHandThumbProxOriginalEulerAngles = rightHandThumbProx.transform.eulerAngles;
    }

    // Update is called once per frame
    void Update()
    {
        if (leftHand.IsTracked)
        {
            // Gather info whether left hand is pinching
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            // Proceed only if left hand is pinching
            if (isIndexFingerPinching)
            {
                // Reset the model hand to its initial state
                rightHandWristJoint.transform.eulerAngles = rightHandWristJointOriginalEulerAngles;
                rightHandThumbProx.transform.eulerAngles = rightHandThumbProxOriginalEulerAngles;
            } else {
                
            }
        }

        if (rightHand.IsTracked)
        {
            if (!isIndexFingerPinching)
            {
                //debugText.text = "R CG Hand Euler Angle (x) : " + rightHandWristJoint.transform.eulerAngles.x + " " + palm.transform.rotation.eulerAngles.x;
                rightHandWristJoint.transform.eulerAngles = new Vector3(rightHandWristJointOriginalEulerAngles.x - palm.transform.rotation.eulerAngles.x, rightHandWristJointOriginalEulerAngles.y, rightHandWristJointOriginalEulerAngles.z);
                //rightHandWristJoint.transform.eulerAngles = new Vector3(rightHandWristJointOriginalEulerAngles.x - palm.transform.rotation.eulerAngles.x, rightHandWristJointOriginalEulerAngles.y, rightHandWristJointOriginalEulerAngles.z);
                //rightHandThumbProx.transform.eulerAngles = new Vector3( 0.0f, rightHandThumbProxOriginalEulerAngles.y - (palm.transform.rotation.eulerAngles.x / 10), 0.0f);
           }
        }
    }
}
