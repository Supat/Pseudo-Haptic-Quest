using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const string DEMO_SCENE = "Scenes/[Demo] PseudoHapticWeightPerception";
    private const string HOME_SCENE = "Scenes/Start Scene";
    private const string EXPERIMENT_SCENE = "Scenes/[Exp] PseudoHapticWeightPerception";
    private const string MRI_SCENE = "Scenes/[MRI] PseudoHapticWeightPerception";
    private const string MRI_FULL_SCENE = "Scenes/[MRI_Full] PseudoHapticWeightPerception";

    [Tooltip("Enable keyboard shortcuts (M = MRI scene, F = MRI_Full scene with wrist gating). Only turn this on in the Start Scene; the controller also lives in the other scenes for the Home button.")]
    [SerializeField] private bool enableKeyboardShortcuts = false;

    void Update()
    {
        if (!enableKeyboardShortcuts) return;

        if (Input.GetKeyDown(KeyCode.M))
            LaunchMriScene();
        else if (Input.GetKeyDown(KeyCode.F))
            LaunchMriFullScene();
    }

    public void LaunchDemoScene()
    {
        SceneManager.LoadScene(DEMO_SCENE, LoadSceneMode.Single);
    }

    public void LaunchHomeScreen()
    {
        SceneManager.LoadScene(HOME_SCENE, LoadSceneMode.Single);
    }

    public void LaunchExperimentScene()
    {
        SceneManager.LoadScene(EXPERIMENT_SCENE, LoadSceneMode.Single);
    }

    public void LaunchMriScene()
    {
        SceneManager.LoadScene(MRI_SCENE, LoadSceneMode.Single);
    }

    public void LaunchMriFullScene()
    {
        SceneManager.LoadScene(MRI_FULL_SCENE, LoadSceneMode.Single);
    }
}
