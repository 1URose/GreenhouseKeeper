using System.Collections;
using UnityEngine;

public class CropBed : MonoBehaviour, IInteractable
{
    [Header("Growth")]
    [SerializeField] private float seededDuration = 6f;
    [SerializeField] private float growingDuration = 12f;
    [SerializeField] private int harvestAmount = 1;

    [Header("Visual Stages")]
    [SerializeField] private GameObject seededVisual;
    [SerializeField] private GameObject growingVisual;
    [SerializeField] private GameObject readyVisual;

    private CropStage stage = CropStage.Empty;
    private Coroutine growthCoroutine;

    private void Awake()
    {
        UpdateVisuals();
    }

    public string GetInteractionPrompt()
    {
        switch (stage)
        {
            case CropStage.Empty:
                return "Press E to plant carrot";
            case CropStage.Seeded:
                return "Carrot seeded";
            case CropStage.Growing:
                return "Growing...";
            case CropStage.Ready:
                return "Press E to harvest carrot";
            default:
                return "Press E to interact";
        }
    }

    public void Interact(InteractionController interactionController)
    {
        if (stage == CropStage.Empty)
        {
            Plant();
            return;
        }

        if (stage == CropStage.Ready)
        {
            Harvest();
        }
    }

    private void Plant()
    {
        stage = CropStage.Seeded;
        UpdateVisuals();

        if (growthCoroutine != null)
        {
            StopCoroutine(growthCoroutine);
        }

        growthCoroutine = StartCoroutine(GrowRoutine());
    }

    private IEnumerator GrowRoutine()
    {
        yield return new WaitForSeconds(seededDuration);
        stage = CropStage.Growing;
        UpdateVisuals();

        yield return new WaitForSeconds(growingDuration);
        stage = CropStage.Ready;
        UpdateVisuals();
        growthCoroutine = null;
    }

    private void Harvest()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("Cannot harvest carrot because GameManager is missing.", this);
            return;
        }

        gameManager.AddCarrots(harvestAmount);
        stage = CropStage.Empty;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        SetActive(seedbed: stage == CropStage.Seeded, growing: stage == CropStage.Growing, ready: stage == CropStage.Ready);
    }

    private void SetActive(bool seedbed, bool growing, bool ready)
    {
        if (seededVisual != null)
        {
            seededVisual.SetActive(seedbed);
        }

        if (growingVisual != null)
        {
            growingVisual.SetActive(growing);
        }

        if (readyVisual != null)
        {
            readyVisual.SetActive(ready);
        }
    }
}
