using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MassVariableModeTextMeshBehavior : MonoBehaviour
{
    public GameObject cube;

    private int mode = 0;
    private VariableMassObjectBehavior variableMass;
    private TMP_Text modeText;

    // Start is called before the first frame update
    void Start()
    {
        variableMass = cube.GetComponent<VariableMassObjectBehavior>();
        modeText = GetComponentInParent<TMP_Text>();
    }

    // Update is called once per frame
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
