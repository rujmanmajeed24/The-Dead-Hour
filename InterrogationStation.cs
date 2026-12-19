using UnityEngine;

// The Dead Hour - press E at the interrogation table to call in a suspect. Added automatically by DialogueRunner.
public class InterrogationStation : MonoBehaviour, IInteractable
{
    void Awake()
    {
        if (GetComponent<Collider>() == null) gameObject.AddComponent<BoxCollider>();
    }

    public string GetPrompt() { return "Call in a suspect"; }

    public void Interact()
    {
        if (DialogueRunner.Instance != null) DialogueRunner.Instance.OpenSelect();
    }
}
