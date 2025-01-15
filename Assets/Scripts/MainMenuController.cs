using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void LaunchDemoScene()
    {
        SceneManager.LoadScene (sceneName:"Scenes/[Demo] PseudoHapticWeightPerception", LoadSceneMode.Single);
    }

    public void LaunchHomeScreen()
    {
        SceneManager.LoadScene (sceneName:"Scenes/Start Scene", LoadSceneMode.Single);
    }

    public void LaunchExpermentScene()
    {
        SceneManager.LoadScene (sceneName:"Scenes/[Exp] PseudoHapticWeightPerception", LoadSceneMode.Single);
    }
}
