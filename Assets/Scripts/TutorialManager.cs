using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public List<TutorialStage> stages;
    private int currentStageIndex = -1;

    public bool IsTutorialActive => currentStageIndex != -1;

    [Header("UI Elements")]
    public GameObject tutorialOverlay;
    public TextMeshProUGUI instructionText;

    public Button leftButton;
    public Button rightButton;

    public Button nextButton;
    public Button backButton;

    private TextMeshProUGUI leftButtonText;
    private TextMeshProUGUI rightButtonText;
    private int currentPageIndex = 0;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (leftButton != null) leftButtonText = leftButton.GetComponentInChildren<TextMeshProUGUI>();
        if (rightButton != null) rightButtonText = rightButton.GetComponentInChildren<TextMeshProUGUI>();

        if (tutorialOverlay != null)
        {
            if (instructionText == null) instructionText = tutorialOverlay.GetComponentInChildren<TextMeshProUGUI>();

            if (nextButton == null || backButton == null)
            {
                FindOverlayButtons();
            }
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(ShowNextPage);
        }
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(ShowPreviousPage);
        }

        UpdateButtonsUI();
    }

    private void FindOverlayButtons()
    {
        Button[] buttons = tutorialOverlay.GetComponentsInChildren<Button>(true);
        foreach (var btn in buttons)
        {
            if (btn.gameObject.name == "NextButton") nextButton = btn;
            if (btn.gameObject.name == "BackButton") backButton = btn;
        }
    }

    public void OnPreviousButtonClicked()
    {
        if (currentStageIndex > 0)
        {
            currentStageIndex--;
            LoadStage(stages[currentStageIndex]);
            UpdateButtonsUI();
        }
        else
        {
            EndTutorial();
        }
    }

    public void OnTutorialButtonClicked()
    {
        if (currentStageIndex < stages.Count - 1)
        {
            currentStageIndex++;
            LoadStage(stages[currentStageIndex]);
        }
        else
        {
            EndTutorial();
        }
        UpdateButtonsUI();
    }

    public void ShowPreviousPage()
    {
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdateInstructionText();
        }
    }

    public void ShowNextPage()
    {
        var currentStage = stages[currentStageIndex];
        if (currentPageIndex < currentStage.instructionPages.Count - 1)
        {
            currentPageIndex++;
            UpdateInstructionText();
        }
        else
        {
            BattleLogger.Instance.LogMessage("Try next tutorial!", Color.cyan);
        }
    }

    private void UpdateInstructionText()
    {
        var currentStage = stages[currentStageIndex];
        if (instructionText != null && currentStage.instructionPages.Count > 0)
        {
            instructionText.text = currentStage.instructionPages[currentPageIndex];

            // No back button at first page
            backButton?.gameObject.SetActive(currentPageIndex > 0);

            if (nextButton != null)
            {
                var btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = (currentPageIndex < currentStage.instructionPages.Count - 1) ? "Next>" : "Got it!";
                }
            }
        }
    }

    private void UpdateButtonsUI()
    {
        if (leftButton == null || rightButton == null) return;

        leftButton.onClick.RemoveAllListeners();
        rightButton.onClick.RemoveAllListeners();

        // Left button logic (Generate -> Back to game -> Previous)
        if (currentStageIndex == -1)
        {
            if (leftButtonText != null) leftButtonText.text = "Generate a new maze";
            leftButton.onClick.AddListener(GameManager.Instance.maze.CreateMaze);
        }
        else if (currentStageIndex == 0)
        {
            if (leftButtonText != null) leftButtonText.text = "Back to game";
            leftButton.onClick.AddListener(OnPreviousButtonClicked);
        }
        else
        {
            if (leftButtonText != null) leftButtonText.text = "Previous tutorial";
            leftButton.onClick.AddListener(OnPreviousButtonClicked);
        }

        // Right button logic (Start -> Next -> End)
        if (currentStageIndex == -1)
        {
            if (rightButtonText != null) rightButtonText.text = "Start a tutorial";
            rightButton.onClick.AddListener(OnTutorialButtonClicked);
        }
        else if (currentStageIndex == stages.Count - 1)
        {
            if (rightButtonText != null) rightButtonText.text = "End a tutorial";
            rightButton.onClick.AddListener(OnTutorialButtonClicked);
        }
        else
        {
            if (rightButtonText != null) rightButtonText.text = "Next tutorial";
            rightButton.onClick.AddListener(OnTutorialButtonClicked);
        }
    }

    private void LoadStage(TutorialStage stage)
    {
        currentPageIndex = 0;
        tutorialOverlay?.SetActive(true);
        UpdateInstructionText();
        GameManager.Instance.maze.CreateTutorialMaze(stage);
    }

    public void EndTutorial()
    {
        currentStageIndex = -1;
        tutorialOverlay?.SetActive(false);
        UpdateButtonsUI();
        GameManager.Instance.maze.Reset();
    }
}

[System.Serializable]
public class TutorialStage
{
    public List<string> instructionPages;
    public int width = 8;
    public int height = 3;
    public Vector2Int playerPos;
    public Vector2Int exitPos;
    public List<TutorialObject> objects;
}

[System.Serializable]
public class TutorialObject
{
    public Vector2Int pos;
    public GameObject prefab;
}