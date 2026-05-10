using UnityEngine;

public class CarrotBed : MonoBehaviour, IInteractable
{
    [System.Serializable]
    private class CarrotSlot
    {
        public Transform plantingPoint;
        public CropStage stage = CropStage.Empty;
        public float progress;
        public float occupiedTime;
        public GameObject currentVisual;
    }

    [Header("Slots")]
    [SerializeField] private CarrotSlot[] slots = new CarrotSlot[3];

    [Header("Growth")]
    [SerializeField] private float baseGrowTime = 18f;
    [SerializeField] private float deathGraceTime = 2f;
    [SerializeField] private int harvestAmount = 1;

    [Header("Visual Templates")]
    [SerializeField] private GameObject stage1Template;
    [SerializeField] private GameObject stage2Template;
    [SerializeField] private GameObject stage3Template;

    [Header("Dependencies")]
    [SerializeField] private GreenhouseController greenhouseController;
    [SerializeField] private ClimateZone climateZone;
    [SerializeField, HideInInspector] private ClimateController climateController;

    private void Awake()
    {
        HideTemplates();
    }

    private void Start()
    {
        if (climateZone == null)
        {
            greenhouseController = greenhouseController != null ? greenhouseController : GetComponentInParent<GreenhouseController>();
            climateZone = greenhouseController != null ? greenhouseController.ClimateZone : climateController != null ? climateController : FindFirstObjectByType<ClimateZone>();
        }

        if (climateZone == null)
        {
            Debug.LogError("CarrotBed could not find ClimateZone. Carrots will grow at normal speed.", this);
        }

        ValidateSlots();
    }

    private void Update()
    {
        float growthRate = climateZone != null ? climateZone.GetGrowthRate() : 1f;

        for (int i = 0; i < slots.Length; i++)
        {
            GrowSlot(slots[i], growthRate);
        }
    }

    public string GetInteractionPrompt()
    {
        if (greenhouseController != null && !greenhouseController.IsUnlocked)
        {
            return "This greenhouse is locked";
        }

        string slotSummary = GetSlotSummary();

        if (FindReadySlot() >= 0)
        {
            return $"Press E to harvest carrot\n{slotSummary}";
        }

        if (FindEmptySlot() >= 0)
        {
            return $"Press E to plant carrot\n{slotSummary}";
        }

        if (HasGrowingCarrots())
        {
            return $"Carrot bed is full\nCarrots are growing...\n{slotSummary}";
        }

        return $"Carrot bed is full\n{slotSummary}";
    }

    public void Interact(InteractionController interactionController)
    {
        if (greenhouseController != null && !greenhouseController.IsUnlocked)
        {
            GameManager.Instance?.ShowFeedback("This greenhouse is locked");
            return;
        }

        int readySlot = FindReadySlot();
        if (readySlot >= 0)
        {
            Harvest(readySlot);
            return;
        }

        int emptySlot = FindEmptySlot();
        if (emptySlot >= 0)
        {
            Plant(emptySlot);
            return;
        }

        GameManager.Instance?.ShowFeedback(HasGrowingCarrots() ? "Carrots are growing" : "Carrot bed is full");
    }

    private void GrowSlot(CarrotSlot slot, float growthRate)
    {
        if (slot == null || slot.stage == CropStage.Empty || slot.stage == CropStage.Ready)
        {
            return;
        }

        slot.occupiedTime += Time.deltaTime;
        slot.progress += Time.deltaTime / Mathf.Max(0.1f, baseGrowTime) * growthRate;

        if (slot.progress <= 0f && slot.occupiedTime >= deathGraceTime)
        {
            DieAndClearSlot(slot);
            return;
        }

        slot.progress = Mathf.Clamp01(slot.progress);

        if (slot.progress >= 1f)
        {
            slot.stage = CropStage.Ready;
            SetSlotVisual(slot, stage3Template);
            GameManager.Instance?.ShowFeedback("Carrot is ready");
            return;
        }

        CropStage nextStage = slot.progress < 0.33f ? CropStage.Seeded : CropStage.Growing;
        GameObject nextVisual = slot.progress < 0.33f ? stage1Template : slot.progress < 0.66f ? stage2Template : stage3Template;

        if (slot.stage != nextStage || slot.currentVisual == null || !slot.currentVisual.name.StartsWith(nextVisual.name))
        {
            slot.stage = nextStage;
            SetSlotVisual(slot, nextVisual);
        }

        if (growthRate < 0f)
        {
            GameManager.Instance?.ShowFeedback("Plants are dying!");
        }
        else if (growthRate < 1f)
        {
            GameManager.Instance?.ShowFeedback("Growth slowed down");
        }
    }

    private void Plant(int slotIndex)
    {
        CarrotSlot slot = slots[slotIndex];
        if (slot == null || slot.plantingPoint == null)
        {
            Debug.LogError($"Cannot plant carrot in slot {slotIndex + 1}: planting point is missing.", this);
            return;
        }

        slot.stage = CropStage.Seeded;
        slot.progress = 0.02f;
        slot.occupiedTime = 0f;
        SetSlotVisual(slot, stage1Template);
        GameManager.Instance?.ShowFeedback("Carrot planted");

        if (climateZone != null && climateZone.GetGrowthRate() < 0f)
        {
            GameManager.Instance?.ShowFeedback("Plants are dying!");
        }
        else if (climateZone != null && climateZone.GetGrowthRate() < 1f)
        {
            GameManager.Instance?.ShowFeedback("Growth slowed down");
        }
    }

    private void Harvest(int slotIndex)
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("Cannot harvest carrot because GameManager is missing.", this);
            return;
        }

        if (greenhouseController != null)
        {
            greenhouseController.AddHarvest(harvestAmount);
        }
        else
        {
            gameManager.AddCarrots(harvestAmount);
        }

        CarrotSlot slot = slots[slotIndex];
        ClearSlotVisual(slot);
        slot.stage = CropStage.Empty;
        slot.progress = 0f;
        slot.occupiedTime = 0f;
    }

    private int FindReadySlot()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].stage == CropStage.Ready)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindEmptySlot()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].stage == CropStage.Empty && slots[i].plantingPoint != null)
            {
                return i;
            }
        }

        return -1;
    }

    private bool HasGrowingCarrots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null && slots[i].stage != CropStage.Empty)
            {
                return true;
            }
        }

        return false;
    }

    private string GetSlotSummary()
    {
        string summary = string.Empty;

        for (int i = 0; i < slots.Length; i++)
        {
            if (i > 0)
            {
                summary += "\n";
            }

            summary += $"Slot {i + 1}: {GetSlotStateText(slots[i])}";
        }

        return summary;
    }

    private static string GetSlotStateText(CarrotSlot slot)
    {
        if (slot == null)
        {
            return "Missing";
        }

        switch (slot.stage)
        {
            case CropStage.Seeded:
                return "Stage 1";
            case CropStage.Growing:
                return slot.progress >= 0.66f ? "Stage 3" : "Stage 2";
            case CropStage.Ready:
                return "Ready";
            default:
                return "Empty";
        }
    }

    private void SetSlotVisual(CarrotSlot slot, GameObject template)
    {
        ClearSlotVisual(slot);

        if (slot == null || slot.plantingPoint == null || template == null)
        {
            return;
        }

        slot.currentVisual = Instantiate(template, slot.plantingPoint);
        slot.currentVisual.name = $"{template.name}_Visual";
        slot.currentVisual.transform.localPosition = Vector3.zero;
        slot.currentVisual.transform.rotation = template.transform.rotation;
        SetWorldScale(slot.currentVisual.transform, template.transform.lossyScale);
        slot.currentVisual.SetActive(true);
    }

    private static void SetWorldScale(Transform target, Vector3 worldScale)
    {
        Vector3 parentScale = target.parent != null ? target.parent.lossyScale : Vector3.one;
        target.localScale = new Vector3(
            SafeDivide(worldScale.x, parentScale.x),
            SafeDivide(worldScale.y, parentScale.y),
            SafeDivide(worldScale.z, parentScale.z));
    }

    private static float SafeDivide(float value, float divisor)
    {
        return Mathf.Approximately(divisor, 0f) ? value : value / divisor;
    }

    private void ClearSlotVisual(CarrotSlot slot)
    {
        if (slot?.currentVisual == null)
        {
            return;
        }

        Destroy(slot.currentVisual);
        slot.currentVisual = null;
    }

    private void DieAndClearSlot(CarrotSlot slot)
    {
        ClearSlotVisual(slot);
        slot.stage = CropStage.Empty;
        slot.progress = 0f;
        slot.occupiedTime = 0f;
        GameManager.Instance?.ShowFeedback("Carrot died due to bad climate");
    }

    private void HideTemplates()
    {
        if (stage1Template != null)
        {
            stage1Template.SetActive(false);
        }

        if (stage2Template != null)
        {
            stage2Template.SetActive(false);
        }

        if (stage3Template != null)
        {
            stage3Template.SetActive(false);
        }
    }

    private void ValidateSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null || slots[i].plantingPoint == null)
            {
                Debug.LogError($"CarrotBed slot {i + 1} is not assigned.", this);
            }
        }
    }
}
