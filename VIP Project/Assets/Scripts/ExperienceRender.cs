using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using VIPProject.Core.GameManager;

public class ExperienceRender : MonoBehaviour
{
    private void Start()
    {
        if (PlayerPrefs.HasKey("SetExperience"))
        {
            Debug.Log("Triggered setexperience");
            int i = PlayerPrefs.GetInt("Experience");
            GameManager.instance.DecideExperience(i);
            PlayerPrefs.SetInt("SetExperience", 0);
        }
    }
}
