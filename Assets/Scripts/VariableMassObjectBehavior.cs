using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class VariableMassObjectBehavior : MonoBehaviour
{
    public Camera sceneCamera;
    public OVRHand leftHand;

    public GameObject palm;

    private bool isIndexFingerPinching;

    private Rigidbody cubeRigidbody;
    private TMP_Text debugText;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalLocScale;
    private float originalMass;
    private float start_time;

    private int massVariationMode = 0;
    private bool pinchResetEnabled = true;

    private bool showWeight = false;

    void Awake()
    {
        originalPos = transform.position;
        originalRot = transform.rotation; 
        originalLocScale = transform.localScale;
    }

    // Start is called before the first frame update
    void Start()
    {
        debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
        cubeRigidbody = GetComponent<Rigidbody>();
        originalMass = cubeRigidbody.mass;
        start_time = System.DateTime.Now.TimeOfDay.Ticks / 100000;
    }

    // Update is called once per frame
    void Update()
    {
        //debugText.text = "Cube position : " + transform.position;
        if (showWeight)
        {
            debugText.text = "Cube mass : " + cubeRigidbody.mass.ToString("F2") + " kg";
        }
        
        float resolution = 5000;
        float maxLimit = 0.8f; // kg
        float minLimit = 0.2f; // kg
        float newMass = 0;
        //float t = System.DateTime.Now.TimeOfDay.Ticks / 10000000;
        float t = System.DateTime.Now.TimeOfDay.Ticks / 100000;
        switch(massVariationMode)
        {
            case 0:
                if (palm.transform.rotation.eulerAngles.x >= 0 && palm.transform.rotation.eulerAngles.x <= 90)
                {
                    // Increase mass of the cube rigidbody by 0.02 kg. per second
                    cubeRigidbody.mass = cubeRigidbody.mass + (0.02f * Time.deltaTime);
                }
                break;
            case 1:
                newMass = (Mathf.Sin(Mathf.PI * (t - start_time) / resolution) + 1) * ((maxLimit - minLimit) / 2) + minLimit;
                cubeRigidbody.mass = newMass;
                break;
            case 2:
                newMass = (Mathf.Sin(Mathf.PI * (t - start_time) / resolution) + 1) * ((maxLimit - minLimit) / 2) + minLimit;
                cubeRigidbody.mass = newMass;
                transform.localScale = originalLocScale * Mathf.Pow(newMass, (1.0f / 3.0f));
                break;
            default:
                // Constant mass
                break;
        }

        if (leftHand.IsTracked)
        {
            // Gather info whether left hand is pinching
            isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

            // Proceed only if left hand is pinching
            if (isIndexFingerPinching && pinchResetEnabled)
            {
                // Reset cube to its initial state
                transform.position = originalPos;
                transform.rotation = originalRot;
                cubeRigidbody.mass = 0.05f;
                start_time = System.DateTime.Now.TimeOfDay.Ticks / 100000;
                cubeRigidbody.useGravity = false; // Disable useGravity so that it will stay in its initial position
            }
            else
            {
                cubeRigidbody.useGravity = true;
            }
        }
    }

    public void SwitchBehavior()
    {
        cubeRigidbody.mass = 0.05f;
        transform.localScale = originalLocScale;
        switch (massVariationMode)
        {
            case 0:
                massVariationMode = 1;
                break;
            case 1:
                massVariationMode = 2;
                break;
            case 2:
                massVariationMode = 0;
                break;
            default:
                massVariationMode = 0;
                break;
        }
    }

    public int GetBehaviorMode() {
        return massVariationMode;
    }

    public void SetMass(float mass)
    {
        cubeRigidbody.mass = mass;
    }

    public void ResetPosition()
    {
        transform.position = originalPos;
    }

    public void DisablePinchReset()
    {
        pinchResetEnabled = false;
    }

    public void ToggleWeightDisplay()
    {
        showWeight = !showWeight;
        debugText.text = "";
    }
}
