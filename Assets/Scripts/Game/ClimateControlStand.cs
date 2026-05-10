using UnityEngine;

public class ClimateControlStand : MonoBehaviour
{
    [SerializeField] private ClimateZone climateZone;
    [SerializeField, HideInInspector] private ClimateController climateController;
    [SerializeField] private TextMesh temperatureValueText;
    [SerializeField] private TextMesh humidityValueText;
    [SerializeField] private TextMesh lightValueText;

    private void Start()
    {
        ResolveClimateZone();

        if (climateZone == null)
        {
            Debug.LogError("ClimateControlStand could not find ClimateZone.", this);
            return;
        }

        climateZone.ClimateChanged += UpdateValues;
        UpdateValues();
    }

    private void OnDestroy()
    {
        if (climateZone != null)
        {
            climateZone.ClimateChanged -= UpdateValues;
        }
    }

    private void Update()
    {
        UpdateValues();
    }

    private void UpdateValues()
    {
        if (climateZone == null)
        {
            return;
        }

        if (temperatureValueText != null)
        {
            temperatureValueText.text = $"{climateZone.Temperature:0}C";
        }

        if (humidityValueText != null)
        {
            humidityValueText.text = $"{climateZone.Humidity:0}%";
        }

        if (lightValueText != null)
        {
            lightValueText.text = $"{climateZone.Light:0}%";
        }
    }

    private void ResolveClimateZone()
    {
        GreenhouseController greenhouse = GetComponentInParent<GreenhouseController>();
        if (greenhouse != null && greenhouse.ClimateZone != null)
        {
            climateZone = greenhouse.ClimateZone;
            return;
        }

        if (climateZone == null)
        {
            climateZone = GetComponentInParent<ClimateZone>();
        }

        if (climateZone == null)
        {
            climateZone = climateController != null ? climateController : FindFirstObjectByType<ClimateZone>();
        }
    }
}
