using UnityEngine;
using TMPro;

public class Score : MonoBehaviour
{
    public static Score Instance;

    public TextMeshProUGUI scoreText;
    public int currentScore = 0;
    public int maxLevelScore = 0;

    public void UpdateMaxLevelScore()
    {
        if (currentScore > maxLevelScore)
        {
            maxLevelScore = currentScore;
        }
    }

    private void Awake()
    {
        Instance = this;
        currentScore = 0;
    }

    public void RegisterText(TextMeshProUGUI text)
    {
        scoreText = text;
        UpdateUI();
    }

    public void AddScore(int amount)
    {
        currentScore += amount;

        // Score always >= 0
        if (currentScore < 0) currentScore = 0;

        UpdateUI();
    }

    private void UpdateUI()
    {
        // D6 makes 1230 => 001230
        scoreText.text = $"Score: {currentScore:D6}";
    }

    public void ResetScore()
    {
        currentScore = 0;
        UpdateUI();
    }
}