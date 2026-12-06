using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuController : MonoBehaviour
{
    [Header("Menu Panels")]
    public GameObject startMenuPanel;
    public GameObject optionsMenuPanel;
    public GameObject creditsMenuPanel;
    public GameObject gameOverMenuPanel;

    [Header("Game-Over UI")]
    public TMP_Text gameOverResultText; // Displays "MISSION COMPLETE" or "OPERATIVE KIA"

    [Header("Options UI (Optional)")]
    public Slider volumeSlider;
    public TMP_Dropdown difficultyDropdown;

    public static int guardDifficulty = 1; // 0 = Easy, 1 = Normal, 2 = Hard

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (PlayerHealth.isGameOver)
        {
            PlayerHealth.isGameOver = false;
            ShowGameOverMenu();
        }
        else
        {
            ShowStartMenu();
        }
    }

    // --- PANEL NAVIGATION ---

    public void ShowStartMenu()
    {
        SetAllPanelsFalse();
        if (startMenuPanel != null) startMenuPanel.SetActive(true);
    }

    public void ShowOptionsMenu()
    {
        SetAllPanelsFalse();
        if (optionsMenuPanel != null) optionsMenuPanel.SetActive(true);
    }

    public void ShowCreditsMenu()
    {
        SetAllPanelsFalse();
        if (creditsMenuPanel != null) creditsMenuPanel.SetActive(true);
    }

    public void ShowGameOverMenu()
    {
        SetAllPanelsFalse();
        if (gameOverMenuPanel != null) gameOverMenuPanel.SetActive(true);

        if (gameOverResultText != null)
            gameOverResultText.text = PlayerHealth.playerWon ? "MISSION COMPLETE" : "MISSION FAILED";
    }

    private void SetAllPanelsFalse()
    {
        if (startMenuPanel != null) startMenuPanel.SetActive(false);
        if (optionsMenuPanel != null) optionsMenuPanel.SetActive(false);
        if (creditsMenuPanel != null) creditsMenuPanel.SetActive(false);
        if (gameOverMenuPanel != null) gameOverMenuPanel.SetActive(false);
    }

    // --- SCENE & OPTIONS ACTIONS ---

    public void PlayGame()
    {
        SceneManager.LoadScene("Arena");
    }

    public void SetMasterVolume(float volume)
    {
        AudioListener.volume = volume;
    }

    public void SetDifficulty(int index)
    {
        guardDifficulty = index;
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
