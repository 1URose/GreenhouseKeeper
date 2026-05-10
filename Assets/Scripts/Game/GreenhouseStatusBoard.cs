using UnityEngine;

public class GreenhouseStatusBoard : MonoBehaviour
{
    [SerializeField] private ClimateZone climateZone;
    [SerializeField, HideInInspector] private ClimateController climateController;
    [SerializeField] private GreenhouseController greenhouseController;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Color readableTextColor = Color.white;

    [Header("Board Text")]
    [SerializeField] private TextMesh titleText;
    [SerializeField] private TextMesh greenhouseText;
    [SerializeField] private TextMesh goalText;
    [SerializeField] private TextMesh totalCarrotsText;
    [SerializeField] private TextMesh temperatureText;
    [SerializeField] private TextMesh humidityText;
    [SerializeField] private TextMesh lightText;
    [SerializeField] private TextMesh growthText;

    private void Start()
    {
        ResolveReferences();
        ApplyReadableTextColor();
        UpdateBoard();
    }

    private void Update()
    {
        UpdateBoard();
    }

    private void ResolveReferences()
    {
        if (greenhouseController == null)
        {
            greenhouseController = GetComponentInParent<GreenhouseController>();
        }

        if (greenhouseController != null && greenhouseController.ClimateZone != null)
        {
            climateZone = greenhouseController.ClimateZone;
        }

        if (climateZone == null)
        {
            climateZone = GetComponentInParent<ClimateZone>();
        }

        if (climateZone == null)
        {
            climateZone = climateController != null ? climateController : FindFirstObjectByType<ClimateZone>();
        }

        if (gameManager == null)
        {
            gameManager = GameManager.Instance != null ? GameManager.Instance : FindFirstObjectByType<GameManager>();
        }

        if (climateZone == null)
        {
            Debug.LogError("GreenhouseStatusBoard could not find ClimateZone.", this);
        }

        if (gameManager == null)
        {
            Debug.LogError("GreenhouseStatusBoard could not find GameManager.", this);
        }
    }

    private void ApplyReadableTextColor()
    {
        TextMesh[] textMeshes = GetComponentsInChildren<TextMesh>(true);
        for (int i = 0; i < textMeshes.Length; i++)
        {
            if (textMeshes[i] != null)
            {
                textMeshes[i].color = readableTextColor;
            }
        }
    }

    private void UpdateBoard()
    {
        if (titleText != null)
        {
            titleText.text = "Greenhouse Panel";
        }

        if (greenhouseController != null)
        {
            SetText(greenhouseText, $"Greenhouse: {greenhouseController.GreenhouseNumber} / {greenhouseController.TotalGreenhouses}");
            SetText(goalText, greenhouseController.IsUnlocked
                ? $"Quota: {greenhouseController.QuotaCurrent} / {greenhouseController.QuotaTarget}"
                : "Quota: locked");
        }

        if (gameManager != null)
        {
            SetText(totalCarrotsText, $"Total: {gameManager.TotalCarrotsCollected}");
        }

        if (climateZone != null)
        {
            SetText(temperatureText, $"Temp: {climateZone.Temperature:0}C {GetShortStatus(climateZone.TemperatureState, "Cold", "Hot")}");
            SetText(humidityText, $"Hum: {climateZone.Humidity:0}% {GetShortStatus(climateZone.HumidityState, "Dry", "Humid")}");
            SetText(lightText, $"Light: {climateZone.Light:0}% {GetShortStatus(climateZone.LightState, "Dark", "Bright")}");
            SetText(growthText, $"Growth: {FormatGrowthRate(climateZone.GetGrowthRate())}");
        }
    }

    private static void SetText(TextMesh textMesh, string value)
    {
        if (textMesh != null)
        {
            textMesh.text = value;
        }
    }

    private static string FormatGrowthRate(float growthRate)
    {
        string sign = growthRate >= 0f ? "+" : string.Empty;
        return $"{sign}x{growthRate:0.##}";
    }

    private static string GetShortStatus(ClimateState state, string lowText, string highText)
    {
        switch (state)
        {
            case ClimateState.TooLow:
                return lowText;
            case ClimateState.TooHigh:
                return highText;
            default:
                return "Good";
        }
    }
}
