using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    private const string DEMO_SCENE = "Scenes/[Demo] PseudoHapticWeightPerception";
    private const string HOME_SCENE = "Scenes/Start Scene";
    private const string EXPERIMENT_SCENE = "Scenes/[Exp] PseudoHapticWeightPerception";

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
}
