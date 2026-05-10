using UnityEngine;

public class InteractionController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float interactionDistance = 7f;
    [SerializeField, Min(0f)] private float interactionRadius = 0.35f;
    [SerializeField] private LayerMask interactionMask = ~0;
    [SerializeField] private GameUI gameUI;

    private IInteractable currentInteractable;
    private IScrollableInteractable currentScrollable;
    private Collider currentInteractionCollider;
    private float currentInteractionDistance = -1f;

    private void Awake()
    {
        if (interactionMask.value == ~0)
        {
            interactionMask = Physics.DefaultRaycastLayers;
        }

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
    }

    private void Start()
    {
        if (gameUI == null)
        {
            gameUI = FindFirstObjectByType<GameUI>();
        }

        if (playerCamera == null)
        {
            Debug.LogError("InteractionController needs a camera for raycast interaction.", this);
        }
    }

    private void Update()
    {
        FindInteractable();

        float scrollDelta = Input.mouseScrollDelta.y;
        if (!Mathf.Approximately(scrollDelta, 0f))
        {
            bool scrollStarted = currentScrollable != null;
            LogInteractionAttempt("scroll", scrollStarted);

            if (scrollStarted)
            {
                currentScrollable.OnScroll(scrollDelta);
            }
        }

        if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
        {
            bool interactionStarted = currentInteractable != null;
            LogInteractionAttempt("activate", interactionStarted);

            if (interactionStarted)
            {
                currentInteractable.Interact(this);
            }
        }
    }

    private void FindInteractable()
    {
        currentInteractable = null;
        currentScrollable = null;
        currentInteractionCollider = null;
        currentInteractionDistance = -1f;

        if (playerCamera == null)
        {
            gameUI?.HideInteractionPrompt();
            return;
        }

        if (TryFindInteractable(out currentInteractable, out currentScrollable, out currentInteractionCollider, out currentInteractionDistance))
        {
            gameUI?.SetInteractionPrompt(currentInteractable.GetInteractionPrompt());
        }
        else
        {
            gameUI?.HideInteractionPrompt();
        }
    }

    private bool TryFindInteractable(out IInteractable interactable, out IScrollableInteractable scrollable, out Collider interactionCollider, out float interactionDistanceToTarget)
    {
        interactable = null;
        scrollable = null;
        interactionCollider = null;
        interactionDistanceToTarget = -1f;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (TryCast(ray, out interactable, out scrollable, out interactionCollider, out interactionDistanceToTarget))
        {
            return interactable != null || scrollable != null;
        }

        ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        if (TryCast(ray, out interactable, out scrollable, out interactionCollider, out interactionDistanceToTarget))
        {
            return interactable != null || scrollable != null;
        }

        return TryFindByOverlap(out interactable, out scrollable, out interactionCollider, out interactionDistanceToTarget);
    }

    private bool TryFindByOverlap(out IInteractable interactable, out IScrollableInteractable scrollable, out Collider interactionCollider, out float interactionDistanceToTarget)
    {
        interactable = null;
        scrollable = null;
        interactionCollider = null;
        interactionDistanceToTarget = -1f;

        Collider[] colliders = Physics.OverlapSphere(playerCamera.transform.position, interactionDistance, interactionMask, QueryTriggerInteraction.Collide);
        if (colliders.Length == 0)
        {
            return false;
        }

        float bestScore = float.MaxValue;
        Collider bestCollider = null;
        float bestDistance = -1f;

        foreach (Collider collider in colliders)
        {
            IInteractable candidateInteractable = collider.GetComponentInParent<IInteractable>();
            IScrollableInteractable candidateScrollable = collider.GetComponentInParent<IScrollableInteractable>();
            if (candidateInteractable == null && candidateScrollable == null)
            {
                continue;
            }

            Vector3 closestPoint = collider.ClosestPointOnBounds(playerCamera.transform.position);
            float distance = Vector3.Distance(playerCamera.transform.position, closestPoint);
            if (distance > interactionDistance)
            {
                continue;
            }

            Vector3 directionToCollider = (closestPoint - playerCamera.transform.position).normalized;
            float dot = Vector3.Dot(playerCamera.transform.forward, directionToCollider);
            if (dot < 0.2f)
            {
                continue;
            }

            float score = (1f - dot) * 10f + distance;
            if (score < bestScore)
            {
                bestScore = score;
                bestCollider = collider;
                bestDistance = distance;
            }
        }

        if (bestCollider == null)
        {
            return false;
        }

        interactable = bestCollider.GetComponentInParent<IInteractable>();
        scrollable = bestCollider.GetComponentInParent<IScrollableInteractable>();
        interactionCollider = bestCollider;
        interactionDistanceToTarget = bestDistance;
        return interactable != null || scrollable != null;
    }

    private bool TryCast(Ray ray, out IInteractable interactable, out IScrollableInteractable scrollable, out Collider interactionCollider, out float interactionDistanceToTarget)
    {
        interactable = null;
        scrollable = null;
        interactionCollider = null;
        interactionDistanceToTarget = -1f;

        float bestDistance = float.PositiveInfinity;
        RaycastHit[] rayHits = Physics.RaycastAll(ray, interactionDistance, interactionMask, QueryTriggerInteraction.Collide);
        TryFindBestHit(rayHits, ref interactable, ref scrollable, ref interactionCollider, ref interactionDistanceToTarget, ref bestDistance);

        if (interactionRadius > 0f)
        {
            RaycastHit[] sphereHits = Physics.SphereCastAll(ray, interactionRadius, interactionDistance, interactionMask, QueryTriggerInteraction.Collide);
            TryFindBestHit(sphereHits, ref interactable, ref scrollable, ref interactionCollider, ref interactionDistanceToTarget, ref bestDistance);
        }

        return interactable != null || scrollable != null;
    }

    private static void TryFindBestHit(RaycastHit[] hits, ref IInteractable interactable, ref IScrollableInteractable scrollable, ref Collider interactionCollider, ref float interactionDistanceToTarget, ref float bestDistance)
    {
        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.collider == null || hit.distance >= bestDistance)
            {
                continue;
            }

            IInteractable candidateInteractable = hit.collider.GetComponentInParent<IInteractable>();
            IScrollableInteractable candidateScrollable = hit.collider.GetComponentInParent<IScrollableInteractable>();
            if (candidateInteractable == null && candidateScrollable == null)
            {
                continue;
            }

            bestDistance = hit.distance;
            interactable = candidateInteractable;
            scrollable = candidateScrollable;
            interactionCollider = hit.collider;
            interactionDistanceToTarget = hit.distance;
        }
    }

    private void LogInteractionAttempt(string action, bool started)
    {
        string distanceText = currentInteractionDistance >= 0f ? $"{currentInteractionDistance:0.00}m" : "none";
        string targetText = "none";
        UnityEngine.Object interactableObject = currentInteractable as UnityEngine.Object;
        if (interactableObject != null)
        {
            targetText = $"{interactableObject.name} ({currentInteractable.GetType().Name})";
        }
        else
        {
            UnityEngine.Object scrollableObject = currentScrollable as UnityEngine.Object;
            if (scrollableObject != null)
            {
                targetText = $"{scrollableObject.name} ({currentScrollable.GetType().Name})";
            }
            else if (currentInteractionCollider != null)
            {
                targetText = currentInteractionCollider.name;
            }

        }

        Debug.Log(
            $"Interaction attempt ({action}): distance={distanceText}, maxDistance={interactionDistance:0.00}m, interactiveObject={targetText}, started={started}.",
            GetCurrentInteractableContext());
    }

    private UnityEngine.Object GetCurrentInteractableContext()
    {
        UnityEngine.Object interactableObject = currentInteractable as UnityEngine.Object;
        if (interactableObject != null)
        {
            return interactableObject;
        }

        UnityEngine.Object scrollableObject = currentScrollable as UnityEngine.Object;
        if (scrollableObject != null)
        {
            return scrollableObject;
        }

        return this;
    }
}
