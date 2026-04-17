using UnityEngine;
using TMPro;

public class MassVariableModeTextMeshBehavior : MonoBehaviour
{
    [SerializeField] private GameObject cube;

    private VariableMassObjectBehavior variableMass;
    private TMP_Text modeText;

    void Start()
    {
        variableMass = cube.GetComponent<VariableMassObjectBehavior>();
        modeText = GetComponentInParent<TMP_Text>();
    }

    void Update()
    {
        switch (variableMass.GetBehaviorMode())
        {
            case 0:
                modeText.text = "Linear";
                break;
            case 1:
                modeText.text = "Periodic 1";
                break;
            case 2:
                modeText.text = "Periodic 2";
                break;
            default:
                modeText.text = "Error";
                break;
        }
    }
}
