using UnityEngine;

// The Dead Hour - sits on P_EvidenceBoard and forwards E-presses to ClueBoard (on Systems).
public class ClueBoardProxy : MonoBehaviour, IInteractable
{
    public ClueBoard target;

    void Awake()
    {
        if (GetComponent<Collider>() == null) gameObject.AddComponent<BoxCollider>();
    }

    public string GetPrompt() { return target != null ? target.GetPrompt() : ""; }
    public void Interact() { if (target != null) target.Interact(); }
}
