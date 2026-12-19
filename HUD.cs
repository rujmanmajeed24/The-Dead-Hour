using UnityEngine;
using TMPro;

// The Dead Hour - crosshair, "[E] ..." prompt, message toasts, status corner.
public class HUD : MonoBehaviour
{
    public static HUD Instance;

    [HideInInspector] public Canvas canvas;
    [HideInInspector] public string timerLine = "";   // GameManager fills this later

    TextMeshProUGUI crosshair, promptText, messageText, statusText;
    float messageTimer;

    void Awake()
    {
        Instance = this;
        canvas = UIFactory.CreateCanvas("HUD_Canvas", 10);
        Transform root = canvas.transform;

        crosshair = UIFactory.CreateText(root, "Crosshair", "+", 32, TextAlignmentOptions.Center);
        UIFactory.Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));

        promptText = UIFactory.CreateText(root, "Prompt", "", 28, TextAlignmentOptions.Center);
        UIFactory.Place(promptText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1000, 50));
        promptText.color = new Color(1f, 0.95f, 0.7f);

        messageText = UIFactory.CreateText(root, "Message", "", 30, TextAlignmentOptions.Center);
        UIFactory.Place(messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(1500, 140));

        statusText = UIFactory.CreateText(root, "Status", "", 26, TextAlignmentOptions.TopLeft);
        UIFactory.Place(statusText.rectTransform, new Vector2(0f, 1f), new Vector2(30, -25), new Vector2(700, 220));
    }

    void Update()
    {
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f) messageText.text = "";
        }
        statusText.text = timerLine + "\nGloves: " + (Gloves.On ? "<color=#7CFC9A>ON</color>" : "<color=#FF7070>OFF</color>");
    }

    public void SetPrompt(string text) { promptText.text = text; }

    public void ShowMessage(string text, float seconds = 3.5f)
    {
        messageText.text = text;
        messageTimer = seconds;
    }

    public void SetCrosshairVisible(bool visible) { crosshair.enabled = visible; promptText.enabled = visible; }
}
