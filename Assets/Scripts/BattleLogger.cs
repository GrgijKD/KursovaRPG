using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class BattleLogger : MonoBehaviour
{
    public static BattleLogger Instance;

    [SerializeField] private GameObject logTextPrefab;
    [SerializeField] private Transform contentTransform; // Content inside Scroll View
    [SerializeField] private ScrollRect scrollRect;

    private void Awake()
    {
        Instance = this;
    }

    public void LogMessage(string message, Color color)
    {
        // New log
        GameObject newLog = Instantiate(logTextPrefab, contentTransform);
        newLog.SetActive(true);

        var textComp = newLog.GetComponent<TextMeshProUGUI>();
        if (textComp != null)
        {
            textComp.text = $"> {message}";
            textComp.color = color;
        }

        // Аuto scrolls dawn
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}