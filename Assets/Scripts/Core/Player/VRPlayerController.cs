
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class VRPlayerController : MonoBehaviour
{
    [Header("References")]
    public Transform vrCamera;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float gravity = -9.81f;
    public float deadZone = 0.15f;

    [Header("Snap Turn")]
    public bool enableSnapTurn = true;
    public float snapAngle = 30f;
    public float turnThreshold = 0.7f;

    [Header("Control")]
    public bool controlEnabled = true;

    private CharacterController controller;
    private float verticalVelocity;
    private bool canTurn = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.IsLoading)
        {
            return;
        }
        Vector2 moveInput = Vector2.zero;
        float turnInput = 0f;

        Gamepad pad = Gamepad.current;

        if (controlEnabled)
        {
            if (pad != null)
            {
                moveInput = pad.leftStick.ReadValue();
                turnInput = pad.rightStick.ReadValue().x;
            }
            else if (Application.isEditor)
            {
                Keyboard kb = Keyboard.current;

                if (kb != null)
                {
                    moveInput.x =
                        (kb.dKey.isPressed ? 1f : 0f) -
                        (kb.aKey.isPressed ? 1f : 0f);

                    moveInput.y =
                        (kb.wKey.isPressed ? 1f : 0f) -
                        (kb.sKey.isPressed ? 1f : 0f);

                    turnInput =
                        (kb.eKey.isPressed ? 1f : 0f) -
                        (kb.qKey.isPressed ? 1f : 0f);
                }
            }
        }

        if (moveInput.magnitude < deadZone)
            moveInput = Vector2.zero;

        moveInput = Vector2.ClampMagnitude(moveInput, 1f);

        if (controlEnabled && enableSnapTurn)
            HandleSnapTurn(turnInput);

        MovePlayer(moveInput);
    }

    void MovePlayer(Vector2 input)
    {
        Vector3 forward = Vector3.ProjectOnPlane(
            vrCamera.forward, Vector3.up
        );

        if (forward.sqrMagnitude < 0.001f)
            forward = transform.forward;

        forward.Normalize();

        Vector3 right = Vector3.Cross(
            Vector3.up, forward
        ).normalized;

        Vector3 movement =
            forward * input.y +
            right * input.x;

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = movement * moveSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    void HandleSnapTurn(float input)
    {
        if (Mathf.Abs(input) < 0.3f)
            canTurn = true;

        if (canTurn && Mathf.Abs(input) >= turnThreshold)
        {
            float angle = Mathf.Sign(input) * snapAngle;

            transform.Rotate(0f, angle, 0f);

            canTurn = false;
        }
    }

    public void SetControlEnabled(bool enabled)
    {
        controlEnabled = enabled;
        canTurn = false;
    }
}
