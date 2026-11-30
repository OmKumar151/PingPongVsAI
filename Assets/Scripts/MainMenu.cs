using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Main menu scene: the home screen (Play, Skins & Themes, Settings, Quit)
// and the mode select screen. Mode buttons call PlayMode with
// 0 = 1 Player, 1 = 2 Players, 2 = 2 vs 2, 3 = 4 Players.
public class MainMenu : MonoBehaviour
{
    // Read by GameManager when the Game scene starts
    public static GameManager.Mode SelectedMode = GameManager.Mode.OnePlayer;

    public string gameScene = "Game";
    public GameObject homePanel;
    public GameObject modesPanel;
    public TMP_Text coinsLabel;

    public AudioSource sfx;
    public AudioClip clickSound;

    void Start()
    {
        homePanel.SetActive(true);
        modesPanel.SetActive(false);
    }

    void Update()
    {
        if (coinsLabel != null) coinsLabel.text = Progress.Coins.ToString();
    }

    public void ShowModes()
    {
        Click();
        homePanel.SetActive(false);
        modesPanel.SetActive(true);
    }

    public void ShowHome()
    {
        Click();
        modesPanel.SetActive(false);
        homePanel.SetActive(true);
    }

    public void PlayMode(int mode)
    {
        Click();
        SelectedMode = (GameManager.Mode)mode;
        SceneManager.LoadScene(gameScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Click()
    {
        if (sfx != null && clickSound != null) sfx.PlayOneShot(clickSound);
    }
}
