using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Camera Relative Movement")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private CameraModeController cameraModeController;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameter = "Speed";

    private CharacterController characterController;
    private Vector3 verticalVelocity;
    private bool cursorLocked = true;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            cameraTransform = childCamera != null ? childCamera.transform : Camera.main != null ? Camera.main.transform : null;
        }

        if (cameraModeController == null && cameraTransform != null)
        {
            cameraModeController = cameraTransform.GetComponent<CameraModeController>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        SetCursorLocked(true);

        if (cameraTransform == null)
        {
            Debug.LogError("PlayerController needs a camera assigned or parented under Player.", this);
        }

        if (cameraModeController == null && cameraTransform != null)
        {
            cameraModeController = cameraTransform.GetComponent<CameraModeController>();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SetCursorLocked(!cursorLocked);
        }

        Move();
    }

    private void Move()
    {
        if (characterController.isGrounded && verticalVelocity.y < 0f)
        {
            verticalVelocity.y = -2f;
        }

        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");
        Vector3 forward = cameraModeController != null ? cameraModeController.GetPlanarForward() : cameraTransform != null ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraModeController != null ? cameraModeController.GetPlanarRight() : cameraTransform != null ? cameraTransform.right : transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 move = right * moveX + forward * moveZ;
        if (move.sqrMagnitude > 1f)
        {
            move.Normalize();
        }

        characterController.Move(move * moveSpeed * Time.deltaTime);

        if (cameraModeController != null && cameraModeController.CurrentMode == CameraMode.FirstPerson)
        {
            Vector3 lookForward = cameraModeController.GetPlanarForward();
            if (lookForward.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(lookForward, Vector3.up);
            }
        }
        else if (move.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        characterController.Move(verticalVelocity * Time.deltaTime);
        UpdateAnimation(move);
    }

    private void UpdateAnimation(Vector3 move)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        animator.SetFloat(speedParameter, move.magnitude);
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
