using UnityEngine;

public class ClimateControlColumn : MonoBehaviour, IInteractable, IScrollableInteractable
{
    [SerializeField] private ClimateZone climateZone;
    [SerializeField, HideInInspector] private ClimateController climateController;
    [SerializeField] private ClimateParameter parameter;

    private void Start()
    {
        ResolveClimateZone();

        if (climateZone == null)
        {
            Debug.LogError("ClimateControlColumn could not find ClimateZone.", this);
        }
    }

    public void OnScroll(float scrollDelta)
    {
        if (climateZone == null || Mathf.Approximately(scrollDelta, 0f))
        {
            return;
        }

        float oldValue = GetParameterValue();
        if (scrollDelta > 0f)
        {
            climateZone.Increase(parameter);
        }
        else
        {
            climateZone.Decrease(parameter);
        }

        float newValue = GetParameterValue();
        Debug.Log($"ClimateControlColumn '{name}' adjusted {GetParameterLabel()} in zone '{climateZone.name}' from {oldValue:0.##} to {newValue:0.##}.", this);
        GameManager.Instance?.ShowFeedback($"{GetParameterLabel()} adjusted");
    }

    private float GetParameterValue()
    {
        switch (parameter)
        {
            case ClimateParameter.Humidity:
                return climateZone != null ? climateZone.Humidity : 0f;
            case ClimateParameter.Light:
                return climateZone != null ? climateZone.Light : 0f;
            default:
                return climateZone != null ? climateZone.Temperature : 0f;
        }
    }

    public string GetInteractionPrompt()
    {
        return $"Scroll to adjust {GetParameterName()}";
    }

    public void Interact(InteractionController interactionController)
    {
        GameManager.Instance?.ShowFeedback($"Scroll to adjust {GetParameterName()}");
    }

    private string GetParameterLabel()
    {
        switch (parameter)
        {
            case ClimateParameter.Humidity:
                return "Humidity";
            case ClimateParameter.Light:
                return "Light";
            default:
                return "Temperature";
        }
    }

    private string GetParameterName()
    {
        switch (parameter)
        {
            case ClimateParameter.Humidity:
                return "humidity";
            case ClimateParameter.Light:
                return "light";
            default:
                return "temperature";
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
