using UnityEngine;
using TMPro;

public class VariableMassObjectBehavior : MonoBehaviour
{
    private const float OSCILLATION_HALF_PERIOD = 50f;
    private const float MAX_MASS = 0.8f;
    private const float MIN_MASS = 0.2f;
    private const float MASS_INCREMENT_RATE = 0.02f;
    private const float RESET_MASS = 0.05f;
    private const int MODE_COUNT = 3;

    [SerializeField] private Camera sceneCamera;
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private GameObject palm;

    private bool isIndexFingerPinching;
    private Rigidbody cubeRigidbody;
    private TMP_Text debugText;
    private Vector3 originalPos;
    private Quaternion originalRot;
    private Vector3 originalLocalScale;
    private float startTime;

    private int massVariationMode;
    private bool pinchResetEnabled = true;
    private bool showWeight;

    void Awake()
    {
        originalPos = transform.position;
        originalRot = transform.rotation;
        originalLocalScale = transform.localScale;
    }

    void Start()
    {
        debugText = GameObject.Find("DebugTextMesh").GetComponent<TextMeshProUGUI>();
        cubeRigidbody = GetComponent<Rigidbody>();
        startTime = Time.realtimeSinceStartup;
    }

    void Update()
    {
        if (showWeight)
        {
            debugText.text = "Cube mass : " + cubeRigidbody.mass.ToString("F2") + " kg";
        }

        UpdateMass();
        HandlePinchReset();
    }

    private void UpdateMass()
    {
        float t = Time.realtimeSinceStartup;
        switch (massVariationMode)
        {
            case 0:
                if (palm.transform.rotation.eulerAngles.x >= 0 && palm.transform.rotation.eulerAngles.x <= 90)
                {
                    cubeRigidbody.mass += MASS_INCREMENT_RATE * Time.deltaTime;
                }
                break;
            case 1:
            case 2:
                float newMass = CalculateOscillatingMass(t);
                cubeRigidbody.mass = newMass;
                if (massVariationMode == 2)
                {
                    transform.localScale = originalLocalScale * Mathf.Pow(newMass, 1f / 3f);
                }
                break;
        }
    }

    private float CalculateOscillatingMass(float t)
    {
        float halfRange = (MAX_MASS - MIN_MASS) / 2f;
        return (Mathf.Sin(Mathf.PI * (t - startTime) / OSCILLATION_HALF_PERIOD) + 1) * halfRange + MIN_MASS;
    }

    private void HandlePinchReset()
    {
        if (leftHand == null || !leftHand.IsTracked) return;

        isIndexFingerPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

        if (isIndexFingerPinching && pinchResetEnabled)
        {
            transform.position = originalPos;
            transform.rotation = originalRot;
            cubeRigidbody.mass = RESET_MASS;
            startTime = Time.realtimeSinceStartup;
            cubeRigidbody.useGravity = false;
        }
        else
        {
            cubeRigidbody.useGravity = true;
        }
    }

    public void SwitchBehavior()
    {
        cubeRigidbody.mass = RESET_MASS;
        transform.localScale = originalLocalScale;
        massVariationMode = (massVariationMode + 1) % MODE_COUNT;
    }

    public int GetBehaviorMode()
    {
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
