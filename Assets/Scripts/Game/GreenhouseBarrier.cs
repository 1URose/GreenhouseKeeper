using UnityEngine;

public class GreenhouseBarrier : MonoBehaviour
{
    [SerializeField] private int unlocksGreenhouseNumber;
    [SerializeField] private GreenhouseController requiredGreenhouse;
    [SerializeField] private Collider blockingCollider;
    [SerializeField] private Collider messageTrigger;
    [SerializeField] private GameObject[] blockedVisuals;
    [SerializeField] private TextMesh lockedText;
    [SerializeField] private Color lockedTextColor = Color.white;
    [SerializeField] private string lockedMessage = "\u0421\u043d\u0430\u0447\u0430\u043b\u0430 \u0432\u044b\u043f\u043e\u043b\u043d\u0438\u0442\u0435 \u043a\u0432\u043e\u0442\u0443 \u0432 \u043f\u0440\u0435\u0434\u044b\u0434\u0443\u0449\u0435\u0439 \u0442\u0435\u043f\u043b\u0438\u0446\u0435";

    public int UnlocksGreenhouseNumber => unlocksGreenhouseNumber;
    public GreenhouseController RequiredGreenhouse => requiredGreenhouse;

    private GreenhouseController subscribedGreenhouse;

    private void Awake()
    {
        CacheColliders();
    }

    private void OnEnable()
    {
        SubscribeToRequiredGreenhouse();
        Refresh();
    }

    private void OnDisable()
    {
        UnsubscribeFromRequiredGreenhouse();
    }

    private void Start()
    {
        CacheColliders();
        Refresh();
    }

    private void CacheColliders()
    {
        if (blockingCollider == null)
        {
            blockingCollider = GetComponent<Collider>() ?? GetComponentInParent<Collider>();
        }

        if (messageTrigger == null)
        {
            Collider ownCollider = GetComponent<Collider>();
            if (ownCollider != null && ownCollider.isTrigger)
            {
                messageTrigger = ownCollider;
            }
        }
    }

    private void Update()
    {
        Refresh();
    }

    public void Configure(int greenhouseNumberToUnlock, GreenhouseController greenhouseRequiredToUnlock)
    {
        unlocksGreenhouseNumber = greenhouseNumberToUnlock;
        SetRequiredGreenhouse(greenhouseRequiredToUnlock);
    }

    public void SetRequiredGreenhouse(GreenhouseController greenhouse)
    {
        if (requiredGreenhouse == greenhouse)
        {
            Refresh();
            return;
        }

        UnsubscribeFromRequiredGreenhouse();
        requiredGreenhouse = greenhouse;
        SubscribeToRequiredGreenhouse();
        Refresh();
    }

    public void Refresh()
    {
        CacheColliders();

        bool blocked = requiredGreenhouse == null || !requiredGreenhouse.IsCompleted;

        if (blockingCollider != null)
        {
            blockingCollider.enabled = blocked;
        }

        if (messageTrigger != null)
        {
            messageTrigger.enabled = blocked;
        }

        if (blockedVisuals != null)
        {
            for (int i = 0; i < blockedVisuals.Length; i++)
            {
                if (blockedVisuals[i] != null)
                {
                    blockedVisuals[i].SetActive(blocked);
                }
            }
        }

        UpdateLockedText(blocked);
    }

    private void UpdateLockedText(bool blocked)
    {
        if (lockedText == null)
        {
            return;
        }

        lockedText.text = GetLockedDisplayText();
        lockedText.color = lockedTextColor;
        lockedText.gameObject.SetActive(blocked);
    }

    private void SubscribeToRequiredGreenhouse()
    {
        if (requiredGreenhouse == null || subscribedGreenhouse == requiredGreenhouse)
        {
            return;
        }

        requiredGreenhouse.Completed += HandleRequiredGreenhouseCompleted;
        subscribedGreenhouse = requiredGreenhouse;
    }

    private void UnsubscribeFromRequiredGreenhouse()
    {
        if (subscribedGreenhouse == null)
        {
            return;
        }

        subscribedGreenhouse.Completed -= HandleRequiredGreenhouseCompleted;
        subscribedGreenhouse = null;
    }

    private void HandleRequiredGreenhouseCompleted(GreenhouseController greenhouse)
    {
        Refresh();
    }

    private void OnTriggerEnter(Collider other)
    {
        ShowLockedMessage(other);
    }

    private void OnTriggerStay(Collider other)
    {
        ShowLockedMessage(other);
    }

    private void ShowLockedMessage(Collider other)
    {
        if (requiredGreenhouse != null && requiredGreenhouse.IsCompleted)
        {
            return;
        }

        if (other.GetComponentInParent<PlayerController>() != null)
        {
            GameManager.Instance?.ShowFeedback(GetLockedMessageText());
        }
    }

    private string GetLockedMessageText()
    {
        if (!string.IsNullOrWhiteSpace(lockedMessage))
        {
            return lockedMessage;
        }

        int requiredNumber = requiredGreenhouse != null ? requiredGreenhouse.GreenhouseNumber : unlocksGreenhouseNumber - 1;
        if (requiredNumber > 0)
        {
            return $"\u0421\u043d\u0430\u0447\u0430\u043b\u0430 \u0432\u044b\u043f\u043e\u043b\u043d\u0438\u0442\u0435 \u043a\u0432\u043e\u0442\u0443 \u0432 \u0442\u0435\u043f\u043b\u0438\u0446\u0435 {requiredNumber}";
        }

        return "\u0421\u043d\u0430\u0447\u0430\u043b\u0430 \u0432\u044b\u043f\u043e\u043b\u043d\u0438\u0442\u0435 \u043a\u0432\u043e\u0442\u0443 \u0432 \u043f\u0440\u0435\u0434\u044b\u0434\u0443\u0449\u0435\u0439 \u0442\u0435\u043f\u043b\u0438\u0446\u0435";
    }

    private string GetLockedDisplayText()
    {
        return GetLockedMessageText().Replace(
            "\u0421\u043d\u0430\u0447\u0430\u043b\u0430 \u0432\u044b\u043f\u043e\u043b\u043d\u0438\u0442\u0435 \u043a\u0432\u043e\u0442\u0443",
            "\u0421\u043d\u0430\u0447\u0430\u043b\u0430 \u0432\u044b\u043f\u043e\u043b\u043d\u0438\u0442\u0435\n\u043a\u0432\u043e\u0442\u0443");
    }
}
