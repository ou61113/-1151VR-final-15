
using UnityEngine;
using UnityEngine.InputSystem;

public class VRInteraction : MonoBehaviour
{
    public Transform vrCamera;
    public VRPlayerController playerController;

    public float interactDistance = 3f;
    public LayerMask interactionLayer = ~0;

    void Update()
    {
        if (GameFlowManager.Instance != null &&
            GameFlowManager.Instance.IsLoading)
        {
            return;
        }
        if (DialogueManager.Instance != null &&
            DialogueManager.Instance.IsPlaying)
        {
            return;
        }
        if (playerController != null &&
            !playerController.controlEnabled)
            return;

        Gamepad pad = Gamepad.current;

        bool pressed = pad != null &&
            pad.buttonSouth.wasPressedThisFrame;

        if (Application.isEditor && Keyboard.current != null)
        {
            pressed |= Keyboard.current.fKey.wasPressedThisFrame;
        }

        if (pressed)
            TryInteract();
    }

    void TryInteract()
    {
        Ray ray = new Ray(
            vrCamera.position,
            vrCamera.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactDistance,
            interactionLayer,
            QueryTriggerInteraction.Ignore))
        {
            VRInteractable target =
                hit.collider.GetComponentInParent<VRInteractable>();

            if (target != null)
                target.Interact();
        }
    }
}
