
using UnityEngine;
using UnityEngine.Events;

public class VRInteractable : MonoBehaviour
{
    public UnityEvent onInteract;

    public void Interact()
    {
        onInteract?.Invoke();
    }
}
