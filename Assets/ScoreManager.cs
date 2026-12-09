using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("Score Settings")]
    public int currentScore = 0;
    public int maxLeaderboardEntries = 5;

    [Header("Optional Scene UI References")]
    public TextMeshProUGUI hudScoreText;
    public TextMeshProUGUI leaderboardText;

    private const string HighScoreKeyPrefix = "PrototypeD_HighScore_";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Transfer scene-specific UI references from the new scene's manager before destroying duplicate
            if (hudScoreText != null) Instance.hudScoreText = hudScoreText;
            if (leaderboardText != null) Instance.leaderboardText = leaderboardText;
            Instance.RefreshUI();
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        RefreshUI();
    }

    void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Reset score automatically when entering the gameplay arena (any scene not named "Menus")
        if (scene.name != "Menus")
        {
            currentScore = 0;
        }
        RefreshUI();
    }

    public void AddScore(int points)
    {
        currentScore += points;
        SaveScoreToLeaderboard(currentScore);
        RefreshUI();
    }

    public void ResetCurrentScore()
    {
        currentScore = 0;
        RefreshUI();
    }

    public void SaveScoreToLeaderboard(int score)
    {
        if (score <= 0) return;

        List<int> scores = GetTopScores();

        // Update top entry if current run beat an existing slot or add new run score
        scores.Add(score);
        scores.Sort((a, b) => b.CompareTo(a));

        // Remove duplicate consecutive identical scores from mid-run updates
        List<int> uniqueTop = new List<int>();
        for (int i = 0; i < scores.Count; i++)
        {
            if (uniqueTop.Count == 0 || uniqueTop[uniqueTop.Count - 1] != scores[i])
                uniqueTop.Add(scores[i]);
            if (uniqueTop.Count >= maxLeaderboardEntries)
                break;
        }

        for (int i = 0; i < maxLeaderboardEntries; i++)
        {
            int val = i < uniqueTop.Count ? uniqueTop[i] : 0;
            PlayerPrefs.SetInt(HighScoreKeyPrefix + i, val);
        }
        PlayerPrefs.Save();
    }

    public List<int> GetTopScores()
    {
        List<int> scores = new List<int>();
        for (int i = 0; i < maxLeaderboardEntries; i++)
        {
            int saved = PlayerPrefs.GetInt(HighScoreKeyPrefix + i, 0);
            if (saved > 0)
                scores.Add(saved);
        }
        return scores;
    }

    public void RefreshUI()
    {
        if (hudScoreText != null)
            hudScoreText.text = $"Score: {currentScore}";

        if (leaderboardText != null)
        {
            List<int> topScores = GetTopScores();
            if (topScores.Count == 0)
            {
                leaderboardText.text = "HIGH SCORES\n1. ---\n2. ---\n3. ---\n4. ---\n5. ---";
            }
            else
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder("HIGH SCORES\n");
                for (int i = 0; i < maxLeaderboardEntries; i++)
                {
                    string entry = i < topScores.Count ? $"{topScores[i]} pts" : "---";
                    sb.AppendLine($"{i + 1}. {entry}");
                }
                leaderboardText.text = sb.ToString();
            }
        }
    }
}
