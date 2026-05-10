using UnityEngine;

public enum CameraMode
{
    FirstPerson,
    ThirdPerson
}

public class CameraModeController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Renderer[] firstPersonHiddenRenderers;
    [SerializeField] private KeyCode toggleKey = KeyCode.V;
    [SerializeField] private CameraMode defaultMode = CameraMode.FirstPerson;

    [Header("First Person")]
    [SerializeField] private Vector3 firstPersonOffset = new Vector3(0f, 1.6f, 0.2f);
    [SerializeField] private float firstPersonMouseSensitivity = 4f;
    [SerializeField] private float firstPersonMinPitch = -80f;
    [SerializeField] private float firstPersonMaxPitch = 80f;

    [Header("Third Person")]
    [SerializeField] private float thirdPersonDistance = 5f;
    [SerializeField] private float thirdPersonHeight = 2f;
    [SerializeField] private float thirdPersonShoulderOffset = 0.5f;
    [SerializeField] private float thirdPersonMouseSensitivity = 4f;
    [SerializeField] private float thirdPersonMinPitch = -25f;
    [SerializeField] private float thirdPersonMaxPitch = 60f;
    [SerializeField] private float thirdPersonSmoothTime = 0.05f;

    private CameraMode currentMode;
    private Vector3 currentVelocity;
    private float yaw;
    private float pitch;

    public CameraMode CurrentMode => currentMode;
    public Transform Target => target;
    public float Yaw => yaw;

    private void Awake()
    {
        if (target == null)
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            target = player != null ? player.transform : null;
        }

        if (target != null && (firstPersonHiddenRenderers == null || firstPersonHiddenRenderers.Length == 0))
        {
            firstPersonHiddenRenderers = target.GetComponentsInChildren<Renderer>(true);
        }

        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = defaultMode == CameraMode.FirstPerson ? 0f : 20f;
        currentMode = defaultMode;
    }

    private void Start()
    {
        ApplyModeImmediate();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (Input.GetKeyDown(toggleKey))
        {
            ToggleMode();
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float sensitivity = currentMode == CameraMode.FirstPerson ? firstPersonMouseSensitivity : thirdPersonMouseSensitivity;
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch -= Input.GetAxis("Mouse Y") * sensitivity;
        }

        if (currentMode == CameraMode.FirstPerson)
        {
            UpdateFirstPerson();
        }
        else
        {
            UpdateThirdPerson();
        }
    }

    public Vector3 GetPlanarForward()
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        return rotation * Vector3.forward;
    }

    public Vector3 GetPlanarRight()
    {
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        return rotation * Vector3.right;
    }

    private void ToggleMode()
    {
        currentMode = currentMode == CameraMode.FirstPerson ? CameraMode.ThirdPerson : CameraMode.FirstPerson;
        ApplyModeImmediate();
        GameManager.Instance?.ShowFeedback(currentMode == CameraMode.FirstPerson ? "First-person camera" : "Third-person camera");
    }

    private void ApplyModeImmediate()
    {
        currentVelocity = Vector3.zero;

        if (target == null)
        {
            return;
        }

        if (currentMode == CameraMode.FirstPerson)
        {
            SetTargetRenderersVisible(false);
            pitch = Mathf.Clamp(pitch, firstPersonMinPitch, firstPersonMaxPitch);
            UpdateFirstPerson();
        }
        else
        {
            SetTargetRenderersVisible(true);
            pitch = Mathf.Clamp(Mathf.Approximately(pitch, 0f) ? 20f : pitch, thirdPersonMinPitch, thirdPersonMaxPitch);
            UpdateThirdPerson();
        }
    }

    private void UpdateFirstPerson()
    {
        pitch = Mathf.Clamp(pitch, firstPersonMinPitch, firstPersonMaxPitch);
        transform.position = target.position +
            Vector3.up * firstPersonOffset.y +
            GetPlanarRight() * firstPersonOffset.x +
            GetPlanarForward() * firstPersonOffset.z;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void UpdateThirdPerson()
    {
        pitch = Mathf.Clamp(pitch, thirdPersonMinPitch, thirdPersonMaxPitch);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 cameraTarget = target.position + Vector3.up * thirdPersonHeight;
        Vector3 desiredPosition = cameraTarget - rotation * Vector3.forward * thirdPersonDistance + rotation * Vector3.right * thirdPersonShoulderOffset;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, thirdPersonSmoothTime);
        transform.rotation = Quaternion.LookRotation(cameraTarget - transform.position, Vector3.up);
    }

    private void SetTargetRenderersVisible(bool visible)
    {
        if (firstPersonHiddenRenderers == null)
        {
            return;
        }

        for (int i = 0; i < firstPersonHiddenRenderers.Length; i++)
        {
            if (firstPersonHiddenRenderers[i] != null)
            {
                firstPersonHiddenRenderers[i].enabled = visible;
            }
        }
    }
}
