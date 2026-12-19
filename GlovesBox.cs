using UnityEngine;

// The Dead Hour - global glove state (touching evidence without gloves = contaminated)
public static class Gloves
{
    public static bool On;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { On = false; }
}

// Put on P_GlovesBox_Lab and P_GlovesBox_Cold
public class GlovesBox : MonoBehaviour, IInteractable
{
    void Awake()
    {
        if (GetComponent<Collider>() == null) gameObject.AddComponent<BoxCollider>();
    }

    public string GetPrompt()
    {
        return Gloves.On ? "Take off gloves" : "Put on nitrile gloves";
    }

    public void Interact()
    {
        Gloves.On = !Gloves.On;
        if (HUD.Instance != null)
            HUD.Instance.ShowMessage(Gloves.On
                ? "Gloves ON. You can handle evidence safely."
                : "Gloves OFF. Touching evidence now will CONTAMINATE it.");
    }
}
