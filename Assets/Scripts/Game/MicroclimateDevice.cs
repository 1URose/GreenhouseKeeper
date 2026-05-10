using UnityEngine;

public enum MicroclimateDeviceType
{
    Sprinkler,
    Lamp,
    Fan
}

public class MicroclimateDevice : MonoBehaviour, IInteractable
{
    [SerializeField] private ClimateZone climateZone;
    [SerializeField] private MicroclimateDeviceType deviceType;
    [SerializeField] private float effectStep = 1f;

    private void Start()
    {
        GreenhouseController greenhouse = GetComponentInParent<GreenhouseController>();
        if (greenhouse != null && greenhouse.ClimateZone != null)
        {
            climateZone = greenhouse.ClimateZone;
        }
        else if (climateZone == null)
        {
            climateZone = FindFirstObjectByType<ClimateZone>();
        }

        if (climateZone == null)
        {
            Debug.LogError("MicroclimateDevice could not find ClimateZone.", this);
        }
    }

    public string GetInteractionPrompt()
    {
        return $"Press E to use {GetDeviceName()}";
    }

    public void Interact(InteractionController interactionController)
    {
        if (climateZone == null)
        {
            return;
        }

        switch (deviceType)
        {
            case MicroclimateDeviceType.Sprinkler:
                climateZone.SetHumidity(climateZone.Humidity + effectStep);
                break;
            case MicroclimateDeviceType.Lamp:
                climateZone.SetLight(climateZone.Light + effectStep);
                climateZone.SetTemperature(climateZone.Temperature + effectStep);
                break;
            case MicroclimateDeviceType.Fan:
                climateZone.SetTemperature(climateZone.Temperature - effectStep);
                climateZone.SetHumidity(climateZone.Humidity - effectStep);
                break;
        }

        GameManager.Instance?.ShowFeedback($"{GetDeviceName()} adjusted climate");
    }

    private string GetDeviceName()
    {
        switch (deviceType)
        {
            case MicroclimateDeviceType.Sprinkler:
                return "sprinkler";
            case MicroclimateDeviceType.Lamp:
                return "lamp";
            case MicroclimateDeviceType.Fan:
                return "fan";
            default:
                return "device";
        }
    }
}
