using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Main menu scene: the home screen (Play, Skins & Themes, Settings, Quit)
// and the mode select screen (with the Abilities on/off switch). Mode buttons call PlayMode with
// 0 = 1 Player, 1 = 2 Players, 2 = 2 vs 2, 3 = 4 Players.
public class MainMenu : MonoBehaviour
{
    // Read by GameManager when the Game scene starts
    public static GameManager.Mode SelectedMode = GameManager.Mode.OnePlayer;

    public string gameScene = "Game";
    public GameObject homePanel;
    public GameObject modesPanel;
    public TMP_Text abilitiesLabel;

    [Tooltip("Pop-ups closed by the Android Back button")]
    public ShopPanel shop;
    public SettingsPanel settings;

    public AudioSource sfx;
    public AudioClip clickSound;

    void Start()
    {
        homePanel.SetActive(true);
        modesPanel.SetActive(false);
        RefreshAbilities();
    }

    // Android Back button (Escape on a keyboard): close the top screen, or quit from home
    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
        if (shop != null && shop.gameObject.activeSelf) shop.Close();
        else if (settings != null && settings.gameObject.activeSelf) settings.Close();
        else if (modesPanel.activeSelf) ShowHome();
        else Quit();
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

    public void ToggleAbilities()
    {
        Click();
        Settings.Abilities = !Settings.Abilities;
        RefreshAbilities();
    }

    void RefreshAbilities()
    {
        if (abilitiesLabel == null) return;
        abilitiesLabel.text = "ABILITIES: " + (Settings.Abilities ? "ON" : "OFF")
                            + "\n<size=55%><alpha=#AA>power-ups on the table";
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
