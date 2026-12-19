// The Dead Hour - anything the player can press E on.
public interface IInteractable
{
    string GetPrompt();   // text after "[E] ", return "" to hide
    void Interact();
}
