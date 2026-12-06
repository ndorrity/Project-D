using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    public static bool isGameOver = false;
    public static bool playerWon = false;

    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("HUD References")]
    public Slider hpSlider;
    public TMP_Text hpText;
    public string menusSceneName = "Menus";

    private bool isDead;

    void Start()
    {
        isGameOver = false;
        playerWon = false;
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0f, maxHealth);
        UpdateHealthUI();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void UpdateHealthUI()
    {
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHealth;
            hpSlider.value = currentHealth;
        }
        if (hpText != null)
        {
            hpText.text = $"{Mathf.CeilToInt(currentHealth)} HP";
        }
    }

    void Die()
    {
        isDead = true;
        isGameOver = true;
        playerWon = false;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(menusSceneName);
    }
}
