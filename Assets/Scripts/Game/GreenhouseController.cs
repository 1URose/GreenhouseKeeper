using System;
using UnityEngine;

public class GreenhouseController : MonoBehaviour
{
    public event Action<GreenhouseController> ProgressChanged;
    public event Action<GreenhouseController> Completed;

    [SerializeField] private int greenhouseNumber = 1;
    [SerializeField] private int totalGreenhouses = 2;
    [SerializeField] private int quotaTarget = 5;
    [SerializeField] private bool unlockedOnStart = true;
    [SerializeField] private ClimateZone climateZone;
    [SerializeField] private CarrotBed[] carrotBeds;

    public int GreenhouseNumber => greenhouseNumber;
    public int TotalGreenhouses => totalGreenhouses;
    public int QuotaTarget => quotaTarget;
    public int QuotaCurrent { get; private set; }
    public bool IsUnlocked { get; private set; }
    public bool IsCompleted { get; private set; }
    public ClimateZone ClimateZone => climateZone;

    private void Awake()
    {
        IsUnlocked = unlockedOnStart;

        if (climateZone == null)
        {
            climateZone = GetComponent<ClimateZone>() ?? GetComponentInChildren<ClimateZone>(true);
        }
    }

    private void Start()
    {
        if (carrotBeds == null || carrotBeds.Length == 0)
        {
            carrotBeds = GetComponentsInChildren<CarrotBed>(true);
        }

        if (climateZone == null)
        {
            Debug.LogError($"Greenhouse {greenhouseNumber} has no ClimateZone.", this);
        }
    }

    public void SetSetup(int number, int total, int quota, bool unlocked)
    {
        greenhouseNumber = number;
        totalGreenhouses = total;
        quotaTarget = Mathf.Max(1, quota);
        unlockedOnStart = unlocked;
        SetUnlocked(unlocked);
    }

    public void SetUnlocked(bool unlocked)
    {
        IsUnlocked = unlocked;
        ProgressChanged?.Invoke(this);
    }

    public void AddHarvest(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        if (!IsUnlocked)
        {
            GameManager.Instance?.ShowFeedback("This greenhouse is locked");
            return;
        }

        QuotaCurrent += amount;
        GameManager.Instance?.RegisterHarvest(this, amount);
        ProgressChanged?.Invoke(this);

        if (!IsCompleted && QuotaCurrent >= quotaTarget)
        {
            IsCompleted = true;
            Completed?.Invoke(this);
            GameManager.Instance?.NotifyGreenhouseCompleted(this);
        }
    }

    public void ResetClimate()
    {
        if (climateZone != null)
        {
            climateZone.RandomizeClimate();
        }
    }
}
