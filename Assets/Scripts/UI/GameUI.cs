using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [Header("Overlay")]
    [SerializeField] private bool showStatusOverlay;

    [SerializeField] private Text interactionPromptText;
    [SerializeField] private Text carrotCountText;
    [SerializeField] private Text greenhouseText;
    [SerializeField] private Text goalText;
    [SerializeField] private Text climateText;
    [SerializeField] private Text tutorialText;
    [SerializeField] private Text feedbackText;
    [SerializeField] private Text victoryText;
    [SerializeField] private float tutorialDuration = 10f;
    [SerializeField] private float feedbackDuration = 3f;

    private ClimateZone climateZone;
    private Coroutine tutorialRoutine;
    private Coroutine feedbackRoutine;

    private void Awake()
    {
        EnsureUI();
        SetStatusOverlayVisible(showStatusOverlay);
        HideInteractionPrompt();
        HideFeedback();
        HideVictory();
    }

    private void Start()
    {
        climateZone = FindFirstObjectByType<ClimateZone>();
        if (climateZone == null)
        {
            Debug.LogError("GameUI could not find ClimateZone in the scene.", this);
            return;
        }

        climateZone.ClimateChanged += UpdateClimate;
        UpdateClimate();
        ShowTutorial();
    }

    private void OnDestroy()
    {
        if (climateZone != null)
        {
            climateZone.ClimateChanged -= UpdateClimate;
        }
    }

    public void SetInteractionPrompt(string prompt)
    {
        if (interactionPromptText == null)
        {
            return;
        }

        interactionPromptText.text = prompt;
        interactionPromptText.enabled = !string.IsNullOrWhiteSpace(prompt);
    }

    public void HideInteractionPrompt()
    {
        SetInteractionPrompt(string.Empty);
    }

    public void SetCarrotCount(int count)
    {
        if (carrotCountText != null)
        {
            carrotCountText.text = $"Total carrots: {count}";
        }
    }

    public void SetGoalProgress(int count, int goal)
    {
        if (goalText != null)
        {
            goalText.text = $"Goal: {count} / {goal} carrots";
        }
    }

    public void SetGreenhouseProgress(int currentGreenhouse, int maxGreenhouses)
    {
        if (greenhouseText != null)
        {
            greenhouseText.text = $"Greenhouse: {currentGreenhouse} / {maxGreenhouses}";
        }
    }

    public void ShowFeedback(string message)
    {
        if (feedbackText == null)
        {
            return;
        }

        feedbackText.text = message;
        feedbackText.enabled = !string.IsNullOrWhiteSpace(message);

        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
        }

        feedbackRoutine = StartCoroutine(HideFeedbackAfterDelay());
    }

    public void ShowVictory(string message)
    {
        if (victoryText == null)
        {
            return;
        }

        victoryText.text = $"{message}\nPress R to restart";
        victoryText.enabled = true;
    }

    public void HideVictory()
    {
        if (victoryText != null)
        {
            victoryText.enabled = false;
        }
    }

    public void UpdateClimate()
    {
        if (climateText == null || climateZone == null)
        {
            return;
        }

        climateText.text =
            "Climate:\n" +
            $"Temperature: {climateZone.Temperature:0}C | {climateZone.GetTemperatureStatus()}\n" +
            $"Humidity: {climateZone.Humidity:0}% | {climateZone.GetHumidityStatus()}\n" +
            $"Light: {climateZone.Light:0}% | {climateZone.GetLightStatus()}\n" +
            $"Growth: {FormatGrowthRate(climateZone.GetGrowthRate())}";
    }

    private void ShowTutorial()
    {
        if (tutorialText == null)
        {
            return;
        }

        tutorialText.text = "WASD - move\nMouse - look\nV - switch camera\nE - interact\nScroll on climate stand\nPass 3 greenhouse levels";
        tutorialText.enabled = true;

        if (tutorialRoutine != null)
        {
            StopCoroutine(tutorialRoutine);
        }

        tutorialRoutine = StartCoroutine(HideTutorialAfterDelay());
    }

    private void EnsureUI()
    {
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("UI Canvas");
            canvasObject.transform.SetParent(transform, false);

            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
        }
        else if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        EnsureEventSystem();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (carrotCountText == null)
        {
            carrotCountText = CreateText(canvas.transform, "Carrot Count", new Vector2(20f, -20f), TextAnchor.UpperLeft, font);
            carrotCountText.text = "Total carrots: 0";
        }

        if (greenhouseText == null)
        {
            greenhouseText = CreateText(canvas.transform, "Greenhouse Text", new Vector2(20f, -55f), TextAnchor.UpperLeft, font);
            greenhouseText.fontSize = 22;
            greenhouseText.rectTransform.sizeDelta = new Vector2(360f, 36f);
            greenhouseText.text = "Greenhouse: 1 / 2";
        }

        if (goalText == null)
        {
            goalText = CreateText(canvas.transform, "Goal Text", new Vector2(20f, -90f), TextAnchor.UpperLeft, font);
            goalText.fontSize = 22;
            goalText.rectTransform.sizeDelta = new Vector2(320f, 36f);
            goalText.text = "Goal: 0 / 5 carrots";
        }

        if (climateText == null)
        {
            climateText = CreateText(canvas.transform, "Climate Text", new Vector2(20f, -130f), TextAnchor.UpperLeft, font);
            climateText.fontSize = 22;
            climateText.rectTransform.sizeDelta = new Vector2(460f, 155f);
        }

        if (interactionPromptText == null)
        {
            interactionPromptText = CreateText(canvas.transform, "Interaction Prompt", new Vector2(0f, 80f), TextAnchor.LowerCenter, font);
            interactionPromptText.rectTransform.sizeDelta = new Vector2(820f, 160f);
        }

        if (tutorialText == null)
        {
            tutorialText = CreateText(canvas.transform, "Tutorial Text", new Vector2(-20f, -20f), TextAnchor.UpperRight, font);
            tutorialText.fontSize = 20;
            tutorialText.rectTransform.anchorMin = new Vector2(1f, 1f);
            tutorialText.rectTransform.anchorMax = new Vector2(1f, 1f);
            tutorialText.rectTransform.pivot = new Vector2(1f, 1f);
            tutorialText.rectTransform.sizeDelta = new Vector2(300f, 140f);
        }

        if (feedbackText == null)
        {
            feedbackText = CreateText(canvas.transform, "Feedback Text", new Vector2(0f, 155f), TextAnchor.LowerCenter, font);
            feedbackText.fontSize = 24;
            feedbackText.rectTransform.sizeDelta = new Vector2(640f, 45f);
        }

        if (victoryText == null)
        {
            victoryText = CreateText(canvas.transform, "Victory Text", Vector2.zero, TextAnchor.MiddleCenter, font);
            victoryText.fontSize = 36;
            victoryText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            victoryText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            victoryText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            victoryText.rectTransform.sizeDelta = new Vector2(820f, 140f);
        }

        DisableLegacyClimateButtons(canvas.transform);
        SetStatusOverlayVisible(showStatusOverlay);
    }

    private static Text CreateText(Transform parent, string name, Vector2 anchoredPosition, TextAnchor alignment, Font font)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = 24;
        text.color = Color.white;
        text.alignment = alignment;
        text.raycastTarget = false;

        RectTransform rectTransform = text.GetComponent<RectTransform>();
        rectTransform.anchorMin = alignment == TextAnchor.UpperLeft ? new Vector2(0f, 1f) : new Vector2(0.5f, 0f);
        rectTransform.anchorMax = rectTransform.anchorMin;
        rectTransform.pivot = alignment == TextAnchor.UpperLeft ? new Vector2(0f, 1f) : new Vector2(0.5f, 0f);
        rectTransform.anchoredPosition = anchoredPosition;
        rectTransform.sizeDelta = alignment == TextAnchor.UpperLeft ? new Vector2(260f, 40f) : new Vector2(640f, 60f);

        return text;
    }

    private void HideFeedback()
    {
        if (feedbackText != null)
        {
            feedbackText.enabled = false;
        }
    }

    private System.Collections.IEnumerator HideFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(feedbackDuration);
        HideFeedback();
        feedbackRoutine = null;
    }

    private System.Collections.IEnumerator HideTutorialAfterDelay()
    {
        yield return new WaitForSeconds(tutorialDuration);

        if (tutorialText != null)
        {
            tutorialText.enabled = false;
        }

        tutorialRoutine = null;
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private static void DisableLegacyClimateButtons(Transform parent)
    {
        string[] buttonNames =
        {
            "Temp Down Button",
            "Temp Up Button",
            "Humidity Down Button",
            "Humidity Up Button",
            "Light Down Button",
            "Light Up Button"
        };

        for (int i = 0; i < buttonNames.Length; i++)
        {
            Transform button = parent.Find(buttonNames[i]);
            if (button != null)
            {
                button.gameObject.SetActive(false);
            }
        }
    }

    private static string FormatGrowthRate(float growthRate)
    {
        string sign = growthRate >= 0f ? "+" : string.Empty;
        return $"{sign}x{growthRate:0.##}";
    }

    private void SetStatusOverlayVisible(bool visible)
    {
        SetTextVisible(carrotCountText, visible);
        SetTextVisible(greenhouseText, visible);
        SetTextVisible(goalText, visible);
        SetTextVisible(climateText, visible);
    }

    private static void SetTextVisible(Text text, bool visible)
    {
        if (text != null)
        {
            text.enabled = visible;
        }
    }
}
