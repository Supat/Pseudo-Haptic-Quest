using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlankHandTrackingScript : MonoBehaviour
{
    public Camera sceneCamera;
    public OVRHand leftHand;
    public OVRHand rightHand;
    public OVRSkeleton rightSkeleton;

    public GameObject palm;
    public GameObject pivot;

    private TMP_Text debugText;
    //private OVRBone bone;

    private bool isIndexFingerPinching;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Rigidbody plankRigidbody;
    private bool pinchResetEnabled = true;

    void Awake()
    {
        originalPos = transform.position;
        originalRot = transform.rotation; 
    }

    // Start is called before the first frame update
    void Start()
    {
        //debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
        //bone = rightSkeleton.GetComponent<OVRSkeleton>().Bones[11];
        plankRigidbody = palm.GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        //debugText.text = OVRSkeleton.BoneLabelFromBoneId(OVRSkeleton.SkeletonType.HandRight, bone.Id);
        //debugText.text = OVRSkeleton.BoneLabelFromBoneId(OVRSkeleton.SkeletonType.HandRight, bone.Id) + " Euler Angles(x): " +  bone.Transform.rotation.eulerAngles.x.ToString();
        //debugText.text = "R Skeleton Euler Angle (x) : " + rightSkeleton.transform.rotation.eulerAngles.x;
        //debugText.text = "Spring target position : " + pivot.GetComponent<HingeJoint>().spring.targetPosition;
        
        //debugText.text = "Plank palm Euler Angle : " + palm.transform.rotation.eulerAngles;
        
        if (leftHand.IsTracked)
        {
            // Gather info whether left hand is pinching
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            // Proceed only if left hand is pinching
            if (isIndexFingerPinching && pinchResetEnabled)
            {
                // Reset the plank hand to its initial state
                plankRigidbody.detectCollisions = false; // Disable detactCollisions so it can move through table back to position
                transform.position = transform.position;
                transform.rotation = transform.rotation;
                JointSpring spring = pivot.GetComponent<HingeJoint>().spring;
                spring.targetPosition = 0.0f;
                pivot.GetComponent<HingeJoint>().spring = spring;
            } else {
                plankRigidbody.detectCollisions = true;
            }
        }

        if (rightHand.IsTracked)
        {
            if (!isIndexFingerPinching || !pinchResetEnabled)
            {
                double relativeAngle = rightSkeleton.transform.rotation.eulerAngles.x - 360.0;
                //debugText.text = "R Skeleton Relative Euler Angle (x) : " + relativeAngle.ToString();
                JointSpring spring = pivot.GetComponent<HingeJoint>().spring;
                spring.targetPosition = (float)relativeAngle;
                pivot.GetComponent<HingeJoint>().spring = spring;
           }
        }
    }

    public void DisablePinchReset()
    {
        pinchResetEnabled = false;
    }
}
