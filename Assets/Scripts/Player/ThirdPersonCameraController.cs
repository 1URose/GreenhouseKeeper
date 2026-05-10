using UnityEngine;

public class ThirdPersonCameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float distance = 5f;
    [SerializeField] private float height = 2f;
    [SerializeField] private float shoulderOffset = 0.5f;
    [SerializeField] private float mouseSensitivity = 4f;
    [SerializeField] private float minPitch = -25f;
    [SerializeField] private float maxPitch = 60f;
    [SerializeField] private float smoothTime = 0.05f;

    private Vector3 currentVelocity;
    private float yaw;
    private float pitch = 20f;

    public Transform Target => target;
    public float Yaw => yaw;

    private void Awake()
    {
        if (target == null)
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            target = player != null ? player.transform : null;
        }

        if (target != null)
        {
            Vector3 angles = transform.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.Clamp(angles.x, minPitch, maxPitch);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 cameraTarget = target.position + Vector3.up * height;
        Vector3 desiredPosition = cameraTarget - rotation * Vector3.forward * distance + rotation * Vector3.right * shoulderOffset;

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);
        transform.rotation = Quaternion.LookRotation(cameraTarget - transform.position, Vector3.up);
    }
}
