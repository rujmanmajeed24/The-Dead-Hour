using UnityEngine;

// The Dead Hour - press E on a security monitor to open TerminalUI. Added automatically by TerminalUI.
public class TerminalStation : MonoBehaviour, IInteractable
{
    public string terminalId = "A";
    public string prompt = "Use terminal";

    void Awake()
    {
        if (GetComponent<Collider>() == null) gameObject.AddComponent<BoxCollider>();
    }

    public string GetPrompt() { return prompt; }

    public void Interact()
    {
        if (TerminalUI.Instance != null) TerminalUI.Instance.Open(terminalId);
    }
}
