using UnityEngine;

public enum ClimateAdjustmentDirection
{
    Increase,
    Decrease
}

public class ClimateControlButton : MonoBehaviour, IInteractable, IScrollableInteractable
{
    [SerializeField] private ClimateZone climateZone;
    [SerializeField, HideInInspector] private ClimateController climateController;
    [SerializeField] private ClimateParameter parameter;
    [SerializeField] private ClimateAdjustmentDirection direction;

    private void Start()
    {
        ResolveClimateZone();

        if (climateZone == null)
        {
            Debug.LogError("ClimateControlButton could not find ClimateZone.", this);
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

    public void OnMouseDown()
    {
        Interact(null);
    }

    public void OnScroll(float scrollDelta)
    {
        if (climateZone == null || Mathf.Approximately(scrollDelta, 0f))
        {
            return;
        }

        if (scrollDelta > 0f)
        {
            climateZone.Increase(parameter);
        }
        else
        {
            climateZone.Decrease(parameter);
        }

        ShowClimateFeedback();
    }

    private void ShowClimateFeedback()
    {
        if (climateZone == null)
        {
            return;
        }

        float growthRate = climateZone.GetGrowthRate();
        if (growthRate < 0f)
        {
            GameManager.Instance?.ShowFeedback("Plants are dying!");
        }
        else if (growthRate < 1f)
        {
            GameManager.Instance?.ShowFeedback("Growth slowed down");
        }
        else
        {
            GameManager.Instance?.ShowFeedback("Climate is optimal");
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
