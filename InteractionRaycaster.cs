using UnityEngine;

// The Dead Hour - put on Main Camera. Looks straight ahead, shows prompt, E = interact.
// v2: looks THROUGH prop colliders (bin, shelf, fridge) to small evidence inside them,
// but walls of DeadHour_Level still block the view.
public class InteractionRaycaster : MonoBehaviour
{
    public float range = 2.5f;
    public LayerMask mask = ~0;
    public KeyCode interactKey = KeyCode.E;

    IInteractable current;

    void Update()
    {
        current = null;
        var pc = PlayerController.Instance;
        bool blocked = pc != null && !pc.canMove;

        if (!blocked)
        {
            Ray ray = new Ray(transform.position, transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, range, mask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var it = h.collider.GetComponentInParent<IInteractable>();
                if (it != null && !string.IsNullOrEmpty(it.GetPrompt())) { current = it; break; }
                if (h.collider.name.StartsWith("DeadHour_Level")) break;   // walls stop the ray
            }
        }

        string prompt = current != null ? current.GetPrompt() : "";
        if (HUD.Instance != null)
            HUD.Instance.SetPrompt(string.IsNullOrEmpty(prompt) ? "" : "[E] " + prompt);

        if (current != null && !string.IsNullOrEmpty(prompt) && Input.GetKeyDown(interactKey))
            current.Interact();
    }
}
