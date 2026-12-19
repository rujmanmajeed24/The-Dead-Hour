using UnityEngine;
using UnityEngine.Events;

// The Dead Hour - generic "press E" object (intercom, notes, switches).
// Shows a message and/or fires events you hook up in the Inspector.
public class SimpleInteractable : MonoBehaviour, IInteractable
{
    public string prompt = "Use";
    [TextArea(2, 6)] public string message = "";
    public float messageSeconds = 5f;
    public bool oneShot = false;
    public UnityEvent onInteract;

    bool used;

    void Awake()
    {
        if (GetComponent<Collider>() == null) gameObject.AddComponent<BoxCollider>();
    }

    public string GetPrompt() { return (oneShot && used) ? "" : prompt; }

    public void Interact()
    {
        if (oneShot && used) return;
        used = true;
        if (!string.IsNullOrEmpty(message) && HUD.Instance != null)
            HUD.Instance.ShowMessage(message, messageSeconds);
        onInteract.Invoke();
    }
}
