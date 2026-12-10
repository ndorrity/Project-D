using UnityEngine;
using TMPro;

public class MissionObjective : MonoBehaviour
{
    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public float interactDistance = 3f;
    public string promptMessage = "Press [E] to Extract Intel";
    public int objectiveBonusPoints = 500;

    [Header("Optional UI Prompt")]
    public TextMeshProUGUI promptText;

    private Transform playerTransform;
    private PlayerHealth playerHealth;
    private bool isCompleted = false;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            playerHealth = player.GetComponent<PlayerHealth>();
        }
        else
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
                playerTransform = playerHealth.transform;
        }

        if (promptText != null)
            promptText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (isCompleted || Time.timeScale == 0f || playerTransform == null)
        {
            if (promptText != null && promptText.gameObject.activeSelf)
                promptText.gameObject.SetActive(false);
            return;
        }

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        bool inRange = dist <= interactDistance;

        if (promptText != null)
        {
            promptText.gameObject.SetActive(inRange);
            if (inRange)
                promptText.text = promptMessage;
        }

        if (inRange && Input.GetKeyDown(interactKey))
        {
            CompleteObjective();
        }
    }

    void CompleteObjective()
    {
        isCompleted = true;

        if (promptText != null)
            promptText.gameObject.SetActive(false);

        if (ScoreManager.Instance != null && objectiveBonusPoints > 0)
        {
            ScoreManager.Instance.AddScore(objectiveBonusPoints);
        }

        if (playerHealth != null)
        {
            playerHealth.Win();
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}
