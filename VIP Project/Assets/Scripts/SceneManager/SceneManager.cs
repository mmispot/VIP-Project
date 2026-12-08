using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameSceneManager : MonoBehaviour
{
    public RectTransform disabilityScreen;
    public RectTransform mainUIscreen;

    public static GameSceneManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void LoadStart() => SceneManager.LoadScene("Start");
    public void LoadGame() => SceneManager.LoadScene("Main");
    public void LoadEnd() => SceneManager.LoadScene("End");

    public void Quit() => Application.Quit();

    public void SpawnDisabilityScreen()
    {
        disabilityScreen.gameObject.SetActive(true);
        mainUIscreen.gameObject.SetActive(false);
    }
}