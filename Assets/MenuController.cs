using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuController : MonoBehaviour
{
    [Header("Menu Scene Panels")]
    public GameObject mainMenuPanel;
    public GameObject optionsMenuPanel;
    public GameObject creditMenuPanel;
    public GameObject gameOverPanel;
    public TextMeshProUGUI gameOverTitleText;

    [Header("Gameplay Pause Panel")]
    public GameObject pausePanel;

    [Header("Scene Names")]
    public string gameSceneName = "Arena";
    public string menuSceneName = "Menus";

    private bool isPaused = false;

    void Start()
    {
        Time.timeScale = 1f;
        isPaused = false;

        string activeScene = SceneManager.GetActiveScene().name;

        if (activeScene == menuSceneName)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (optionsMenuPanel != null) optionsMenuPanel.SetActive(false);
            if (creditMenuPanel != null) creditMenuPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);

            if (PlayerHealth.isGameOver)
            {
                if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
                if (gameOverPanel != null) gameOverPanel.SetActive(true);

                if (gameOverTitleText != null)
                {
                    gameOverTitleText.text = PlayerHealth.playerWon ? "MISSION ACCOMPLISHED" : "MISSION FAILED";
                }
            }
            else
            {
                if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
                if (gameOverPanel != null) gameOverPanel.SetActive(false);
            }
        }
        else
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        if (SceneManager.GetActiveScene().name == menuSceneName) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PlayGame()
    {
        PlayerHealth.isGameOver = false;
        PlayerHealth.playerWon = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenOptions()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (optionsMenuPanel != null) optionsMenuPanel.SetActive(true);
    }

    public void OpenCredits()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (creditMenuPanel != null) creditMenuPanel.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        PlayerHealth.isGameOver = false;
        PlayerHealth.playerWon = false;
        Time.timeScale = 1f;

        if (SceneManager.GetActiveScene().name == menuSceneName)
        {
            if (optionsMenuPanel != null) optionsMenuPanel.SetActive(false);
            if (creditMenuPanel != null) creditMenuPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        }
        else
        {
            SceneManager.LoadScene(menuSceneName);
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
