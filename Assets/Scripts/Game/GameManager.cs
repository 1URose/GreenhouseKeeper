using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameUI gameUI;
    [SerializeField] private GreenhouseController[] greenhouses;
    [SerializeField] private GreenhouseBarrier[] greenhouseBarriers;
    [SerializeField] private GreenhouseBarrier greenhouse2Barrier;
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [SerializeField] private string victoryMessage = "MVP Complete! Both greenhouses are productive.";

    public int ActiveGreenhouseNumber { get; private set; } = 1;
    public int TotalGreenhouses => greenhouses != null && greenhouses.Length > 0 ? greenhouses.Length : 2;
    public int TotalCarrotsCollected { get; private set; }
    public int CarrotCount => TotalCarrotsCollected;

    private bool victoryShown;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple GameManager instances found. Disabling duplicate.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (gameUI == null)
        {
            gameUI = FindFirstObjectByType<GameUI>();
        }

        ResolveGreenhouses();
        ResolveBarriers();

        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] != null)
            {
                greenhouses[i].ProgressChanged += HandleGreenhouseProgressChanged;
                greenhouses[i].Completed += HandleGreenhouseCompleted;
            }
        }

        ApplyInitialUnlocks();
        UpdateProgressUI();
        gameUI?.HideVictory();
    }

    private void OnDestroy()
    {
        if (greenhouses == null)
        {
            return;
        }

        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] != null)
            {
                greenhouses[i].ProgressChanged -= HandleGreenhouseProgressChanged;
                greenhouses[i].Completed -= HandleGreenhouseCompleted;
            }
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(restartKey))
        {
            RestartScene();
        }
    }

    public void RegisterHarvest(GreenhouseController greenhouse, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        TotalCarrotsCollected += amount;
        ActiveGreenhouseNumber = greenhouse != null ? greenhouse.GreenhouseNumber : ActiveGreenhouseNumber;
        UpdateProgressUI();
        ShowFeedback("Carrot harvested");
    }

    public void NotifyGreenhouseCompleted(GreenhouseController greenhouse)
    {
        if (greenhouse == null)
        {
            return;
        }

        ActiveGreenhouseNumber = greenhouse.GreenhouseNumber;
        ShowFeedback($"Greenhouse {greenhouse.GreenhouseNumber} quota complete");

        GreenhouseController next = GetGreenhouse(greenhouse.GreenhouseNumber + 1);
        if (next != null)
        {
            next.SetUnlocked(true);
            next.ResetClimate();
            ActiveGreenhouseNumber = next.GreenhouseNumber;
            RefreshBarriers();
            ShowFeedback($"Greenhouse {next.GreenhouseNumber} unlocked");
            UpdateProgressUI();
            return;
        }

        if (!victoryShown)
        {
            victoryShown = true;
            gameUI?.ShowVictory(victoryMessage);
            ShowFeedback(victoryMessage);
        }

        UpdateProgressUI();
    }

    public void AddCarrots(int amount)
    {
        GreenhouseController active = GetGreenhouse(ActiveGreenhouseNumber);
        if (active != null)
        {
            active.AddHarvest(amount);
            return;
        }

        TotalCarrotsCollected += Mathf.Max(0, amount);
        UpdateProgressUI();
    }

    public void ShowFeedback(string message)
    {
        if (gameUI != null)
        {
            gameUI.ShowFeedback(message);
        }
    }

    public void RestartScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex);
    }

    private void ApplyInitialUnlocks()
    {
        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] == null)
            {
                continue;
            }

            bool unlocked = greenhouses[i].GreenhouseNumber == 1;
            greenhouses[i].SetUnlocked(unlocked);
        }

        greenhouse2Barrier?.Refresh();
        RefreshBarriers();
    }

    private void HandleGreenhouseProgressChanged(GreenhouseController greenhouse)
    {
        if (greenhouse != null && greenhouse.IsUnlocked)
        {
            ActiveGreenhouseNumber = greenhouse.GreenhouseNumber;
        }

        UpdateProgressUI();
    }

    private void HandleGreenhouseCompleted(GreenhouseController greenhouse)
    {
        UpdateProgressUI();
    }

    private void UpdateProgressUI()
    {
        if (gameUI == null)
        {
            return;
        }

        GreenhouseController active = GetGreenhouse(ActiveGreenhouseNumber) ?? GetFirstUnlockedGreenhouse();
        gameUI.SetCarrotCount(TotalCarrotsCollected);
        if (active != null)
        {
            gameUI.SetGreenhouseProgress(active.GreenhouseNumber, TotalGreenhouses);
            gameUI.SetGoalProgress(active.QuotaCurrent, active.QuotaTarget);
        }
    }

    private GreenhouseController GetFirstUnlockedGreenhouse()
    {
        if (greenhouses == null)
        {
            return null;
        }

        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] != null && greenhouses[i].IsUnlocked)
            {
                return greenhouses[i];
            }
        }

        return null;
    }

    private GreenhouseController GetGreenhouse(int greenhouseNumber)
    {
        if (greenhouses == null)
        {
            return null;
        }

        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] != null && greenhouses[i].GreenhouseNumber == greenhouseNumber)
            {
                return greenhouses[i];
            }
        }

        return null;
    }

    private void ResolveGreenhouses()
    {
        GreenhouseController[] foundGreenhouses = FindObjectsByType<GreenhouseController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (greenhouses == null || greenhouses.Length == 0 || greenhouses.Length != foundGreenhouses.Length)
        {
            greenhouses = foundGreenhouses;
        }

        if (greenhouses == null)
        {
            return;
        }

        System.Array.Sort(greenhouses, CompareGreenhousesBySceneOrder);

        int total = greenhouses.Length;
        for (int i = 0; i < greenhouses.Length; i++)
        {
            if (greenhouses[i] == null)
            {
                continue;
            }

            greenhouses[i].SetSetup(i + 1, total, greenhouses[i].QuotaTarget, i == 0);
        }

        ActiveGreenhouseNumber = 1;
    }

    private void ResolveBarriers()
    {
        List<GreenhouseBarrier> barriers = new List<GreenhouseBarrier>();

        AddUniqueBarrier(barriers, greenhouse2Barrier);

        if (greenhouseBarriers != null)
        {
            for (int i = 0; i < greenhouseBarriers.Length; i++)
            {
                AddUniqueBarrier(barriers, greenhouseBarriers[i]);
            }
        }

        GreenhouseBarrier[] foundBarriers = FindObjectsByType<GreenhouseBarrier>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < foundBarriers.Length; i++)
        {
            AddUniqueBarrier(barriers, foundBarriers[i]);
        }

        barriers.Sort((a, b) => GetBarrierGreenhouseNumber(a).CompareTo(GetBarrierGreenhouseNumber(b)));
        greenhouseBarriers = barriers.ToArray();

        for (int i = 0; i < greenhouseBarriers.Length; i++)
        {
            GreenhouseBarrier barrier = greenhouseBarriers[i];
            if (barrier == null)
            {
                continue;
            }

            int greenhouseNumberToUnlock = GetBarrierGreenhouseNumber(barrier);
            GreenhouseController required = GetGreenhouse(greenhouseNumberToUnlock - 1);
            if (greenhouseNumberToUnlock > 1 && required != null)
            {
                barrier.Configure(greenhouseNumberToUnlock, required);
            }

            barrier.Refresh();
        }
    }

    private void RefreshBarriers()
    {
        if (greenhouseBarriers != null)
        {
            for (int i = 0; i < greenhouseBarriers.Length; i++)
            {
                if (greenhouseBarriers[i] != null)
                {
                    greenhouseBarriers[i].Refresh();
                }
            }
        }

        greenhouse2Barrier?.Refresh();
    }

    private static void AddUniqueBarrier(List<GreenhouseBarrier> barriers, GreenhouseBarrier barrier)
    {
        if (barrier != null && !barriers.Contains(barrier))
        {
            barriers.Add(barrier);
        }
    }

    private static int CompareGreenhousesBySceneOrder(GreenhouseController a, GreenhouseController b)
    {
        if (a == b)
        {
            return 0;
        }

        if (a == null)
        {
            return 1;
        }

        if (b == null)
        {
            return -1;
        }

        int xCompare = a.transform.position.x.CompareTo(b.transform.position.x);
        if (xCompare != 0)
        {
            return xCompare;
        }

        int zCompare = a.transform.position.z.CompareTo(b.transform.position.z);
        if (zCompare != 0)
        {
            return zCompare;
        }

        return string.Compare(a.name, b.name, System.StringComparison.Ordinal);
    }

    private static int GetBarrierGreenhouseNumber(GreenhouseBarrier barrier)
    {
        if (barrier == null)
        {
            return int.MaxValue;
        }

        if (barrier.UnlocksGreenhouseNumber > 0)
        {
            return barrier.UnlocksGreenhouseNumber;
        }

        string objectName = barrier.name;
        int number = 0;
        for (int i = 0; i < objectName.Length; i++)
        {
            char character = objectName[i];
            if (character >= '0' && character <= '9')
            {
                number = number * 10 + character - '0';
            }
        }

        return number > 0 ? number : int.MaxValue;
    }
}
