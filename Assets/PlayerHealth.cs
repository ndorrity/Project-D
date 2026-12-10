using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public static bool isGameOver = false;
    public static bool playerWon = false;

    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI & Scene Flow")]
    public TextMeshProUGUI hpText;
    public string menuSceneName = "Menus";

    private bool isDead = false;

    void Start()
    {
        isGameOver = false;
        playerWon = false;
        currentHealth = maxHealth;
        UpdateHPUI();
    }

    void Update()
    {
        if (isDead || playerWon) return;

        // Win Path 1: Eliminate all active guards
        if (FindObjectsByType<GuardAI>(FindObjectsSortMode.None).Length == 0)
        {
            Win();
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead || playerWon) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHPUI();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead || playerWon) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        UpdateHPUI();
    }

    // Win Path 2: Called by MissionObjective.cs when interacting with the control room object
    public void Win()
    {
        if (isDead || playerWon) return;
        isGameOver = true;
        playerWon = true;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(menuSceneName);
    }

    void Die()
    {
        if (isDead || playerWon) return;
        isDead = true;
        isGameOver = true;
        playerWon = false;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.RegisterDeath();
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(menuSceneName);
    }

    void UpdateHPUI()
    {
        if (hpText != null)
            hpText.text = $"{Mathf.CeilToInt(currentHealth)} HP";
    }
}
