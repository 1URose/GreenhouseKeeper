using System;
using UnityEngine;

public class ClimateZone : MonoBehaviour
{
    public event Action ClimateChanged;

    [Header("Current Climate")]
    [SerializeField] private float temperature = 22f;
    [SerializeField] private float humidity = 50f;
    [SerializeField] private float lightLevel = 70f;

    [Header("Random Start")]
    [SerializeField] private bool randomizeOnStart = true;
    [SerializeField] private Vector2 startTemperatureRange = new Vector2(14f, 30f);
    [SerializeField] private Vector2 startHumidityRange = new Vector2(35f, 80f);
    [SerializeField] private Vector2 startLightRange = new Vector2(45f, 100f);

    [Header("Carrot Optimal Ranges")]
    [SerializeField] private Vector2 optimalTemperature = new Vector2(20f, 23f);
    [SerializeField] private Vector2 optimalHumidity = new Vector2(52f, 58f);
    [SerializeField] private Vector2 optimalLight = new Vector2(70f, 80f);

    [Header("Controls")]
    [SerializeField] private float temperatureStep = 1f;
    [SerializeField] private float humidityStep = 1f;
    [SerializeField] private float lightStep = 1f;
    [SerializeField] private Vector2 temperatureLimits = new Vector2(0f, 40f);
    [SerializeField] private Vector2 humidityLimits = new Vector2(0f, 100f);
    [SerializeField] private Vector2 lightLimits = new Vector2(0f, 100f);

    [Header("Natural Drift")]
    [SerializeField] private bool enableNaturalDrift = true;
    [SerializeField] private float outsideTemperature = 16f;
    [SerializeField] private float temperatureReturnRate = 0.04f;
    [SerializeField] private float temperatureNoiseStrength = 0.12f;
    [SerializeField] private float humidityDryingRate = 0.18f;
    [SerializeField] private float humidityNoiseStrength = 0.1f;
    [SerializeField] private float driftNoiseInterval = 2f;

    private float temperatureNoise;
    private float humidityNoise;
    private float driftNoiseTimer;

    public float Temperature => temperature;
    public float Humidity => humidity;
    public float Light => lightLevel;
    public ClimateState TemperatureState => GetState(temperature, optimalTemperature);
    public ClimateState HumidityState => GetState(humidity, optimalHumidity);
    public ClimateState LightState => GetState(lightLevel, optimalLight);
    public bool AreConditionsGood => GetBadParameterCount() == 0;
    public float GrowthModifier => GetGrowthRate();

    protected virtual void Awake()
    {
        if (randomizeOnStart)
        {
            RandomizeClimate();
        }
    }

    protected virtual void Start()
    {
        NotifyChanged();
    }

    protected virtual void Update()
    {
        UpdateNaturalDrift();
    }

    public void RandomizeClimate()
    {
        temperature = ClampRoundedRandom(startTemperatureRange, temperatureLimits);
        humidity = ClampRoundedRandom(startHumidityRange, humidityLimits);
        lightLevel = ClampRoundedRandom(startLightRange, lightLimits);
        PickNewDriftNoise();

        if (AreConditionsGood)
        {
            temperature = Mathf.Clamp(optimalTemperature.x - 2f, temperatureLimits.x, temperatureLimits.y);
        }

        NotifyChanged();
    }

    public float GetGrowthRate()
    {
        int badParameters = GetBadParameterCount();

        if (badParameters == 0)
        {
            return 1f;
        }

        if (badParameters == 1)
        {
            return 0.5f;
        }

        return badParameters == 2 ? -0.25f : -0.6f;
    }

    public int GetBadParameterCount()
    {
        int badParameters = 0;

        if (TemperatureState != ClimateState.Good)
        {
            badParameters++;
        }

        if (HumidityState != ClimateState.Good)
        {
            badParameters++;
        }

        if (LightState != ClimateState.Good)
        {
            badParameters++;
        }

        return badParameters;
    }

    public void IncreaseTemperature()
    {
        SetTemperature(temperature + temperatureStep);
    }

    public void DecreaseTemperature()
    {
        SetTemperature(temperature - temperatureStep);
    }

    public void IncreaseHumidity()
    {
        SetHumidity(humidity + humidityStep);
    }

    public void DecreaseHumidity()
    {
        SetHumidity(humidity - humidityStep);
    }

    public void IncreaseLight()
    {
        SetLight(lightLevel + lightStep);
    }

    public void DecreaseLight()
    {
        SetLight(lightLevel - lightStep);
    }

    public void Increase(ClimateParameter parameter)
    {
        Adjust(parameter, 1f);
    }

    public void Decrease(ClimateParameter parameter)
    {
        Adjust(parameter, -1f);
    }

    public void Adjust(ClimateParameter parameter, float direction)
    {
        switch (parameter)
        {
            case ClimateParameter.Humidity:
                SetHumidity(humidity + humidityStep * direction);
                break;
            case ClimateParameter.Light:
                SetLight(lightLevel + lightStep * direction);
                break;
            default:
                SetTemperature(temperature + temperatureStep * direction);
                break;
        }
    }

    public void SetTemperature(float value)
    {
        float oldValue = temperature;
        temperature = Mathf.Clamp(value, temperatureLimits.x, temperatureLimits.y);
        if (!Mathf.Approximately(oldValue, temperature))
        {
            Debug.Log($"ClimateZone '{name}': Temperature changed from {oldValue:0.##}C to {temperature:0.##}C.", this);
        }
        NotifyChanged();
    }

    public void SetHumidity(float value)
    {
        float oldValue = humidity;
        humidity = Mathf.Clamp(value, humidityLimits.x, humidityLimits.y);
        if (!Mathf.Approximately(oldValue, humidity))
        {
            Debug.Log($"ClimateZone '{name}': Humidity changed from {oldValue:0.##}% to {humidity:0.##}%.", this);
        }
        NotifyChanged();
    }

    public void SetLight(float value)
    {
        float oldValue = lightLevel;
        lightLevel = Mathf.Clamp(value, lightLimits.x, lightLimits.y);
        if (!Mathf.Approximately(oldValue, lightLevel))
        {
            Debug.Log($"ClimateZone '{name}': Light changed from {oldValue:0.##}% to {lightLevel:0.##}%.", this);
        }
        NotifyChanged();
    }

    public string GetTemperatureStatus()
    {
        return GetStatusText(TemperatureState, "Too Cold", "Good Temperature", "Too Hot");
    }

    public string GetHumidityStatus()
    {
        return GetStatusText(HumidityState, "Too Dry", "Good Humidity", "Too Humid");
    }

    public string GetLightStatus()
    {
        return GetStatusText(LightState, "Too Dark", "Good Light", "Too Bright");
    }

    private static ClimateState GetState(float value, Vector2 optimalRange)
    {
        if (value < optimalRange.x)
        {
            return ClimateState.TooLow;
        }

        if (value > optimalRange.y)
        {
            return ClimateState.TooHigh;
        }

        return ClimateState.Good;
    }

    private static string GetStatusText(ClimateState state, string lowText, string goodText, string highText)
    {
        switch (state)
        {
            case ClimateState.TooLow:
                return lowText;
            case ClimateState.TooHigh:
                return highText;
            default:
                return goodText;
        }
    }

    private void NotifyChanged()
    {
        ClimateChanged?.Invoke();
    }

    private void UpdateNaturalDrift()
    {
        if (!enableNaturalDrift || Time.deltaTime <= 0f)
        {
            return;
        }

        driftNoiseTimer -= Time.deltaTime;
        if (driftNoiseTimer <= 0f)
        {
            PickNewDriftNoise();
        }

        float oldTemperature = temperature;
        float oldHumidity = humidity;

        float temperatureDelta = ((outsideTemperature - temperature) * temperatureReturnRate + temperatureNoise) * Time.deltaTime;
        float humidityDelta = (-humidityDryingRate + humidityNoise) * Time.deltaTime;

        temperature = Mathf.Clamp(temperature + temperatureDelta, temperatureLimits.x, temperatureLimits.y);
        humidity = Mathf.Clamp(humidity + humidityDelta, humidityLimits.x, humidityLimits.y);

        if (Mathf.Abs(oldTemperature - temperature) > 0.01f || Mathf.Abs(oldHumidity - humidity) > 0.01f)
        {
            NotifyChanged();
        }
    }

    private void PickNewDriftNoise()
    {
        temperatureNoise = UnityEngine.Random.Range(-temperatureNoiseStrength, temperatureNoiseStrength);
        humidityNoise = UnityEngine.Random.Range(-humidityNoiseStrength, humidityNoiseStrength);
        driftNoiseTimer = Mathf.Max(0.5f, driftNoiseInterval);
    }

    private static float ClampRoundedRandom(Vector2 randomRange, Vector2 limits)
    {
        float min = Mathf.Min(randomRange.x, randomRange.y);
        float max = Mathf.Max(randomRange.x, randomRange.y);
        float value = Mathf.Round(UnityEngine.Random.Range(min, max + 1f));
        return Mathf.Clamp(value, limits.x, limits.y);
    }
}
