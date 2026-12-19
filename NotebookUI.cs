using System.Text;
using UnityEngine;
using TMPro;

// The Dead Hour - Tab opens the case notebook: evidence list + chain of custody. Put on "Systems".
public class NotebookUI : MonoBehaviour
{
    public static NotebookUI Instance;
    public KeyCode toggleKey = KeyCode.Tab;

    GameObject panel;
    TextMeshProUGUI header, evidenceText, custodyText;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Awake()
    {
        Instance = this;
        Canvas canvas = UIFactory.CreateCanvas("Notebook_Canvas", 20);
        var bg = UIFactory.CreatePanel(canvas.transform, "NotebookPanel", new Color(0.05f, 0.06f, 0.08f, 0.95f));
        UIFactory.Stretch(bg.rectTransform, 50);
        panel = bg.gameObject;

        header = UIFactory.CreateText(panel.transform, "Header", "", 32, TextAlignmentOptions.TopLeft);
        UIFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(40, -25), new Vector2(1700, 50));

        evidenceText = UIFactory.CreateText(panel.transform, "Evidence", "", 20, TextAlignmentOptions.TopLeft);
        UIFactory.Place(evidenceText.rectTransform, new Vector2(0f, 1f), new Vector2(40, -95), new Vector2(1080, 860));

        custodyText = UIFactory.CreateText(panel.transform, "Custody", "", 18, TextAlignmentOptions.TopLeft);
        UIFactory.Place(custodyText.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -95), new Vector2(620, 860));

        var footer = UIFactory.CreateText(panel.transform, "Footer", "Tab = close", 20, TextAlignmentOptions.BottomRight);
        UIFactory.Place(footer.rectTransform, new Vector2(1f, 0f), new Vector2(-40, 20), new Vector2(400, 40));

        panel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) Toggle();
    }

    public void Toggle()
    {
        bool open = !IsOpen;
        var pc = PlayerController.Instance;
        // don't open on top of a dialogue/terminal that already froze the player
        if (open && pc != null && !pc.canMove) return;

        panel.SetActive(open);
        if (open) Refresh();
        if (pc != null) pc.Freeze(open);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(!open);
    }

    public void Refresh()
    {
        var bag = EvidenceBag.Instance;
        if (bag == null) return;

        header.text = "<b>CASE NOTEBOOK</b>   Time " + GameClock.Now() +
                      "   Bag " + bag.PhysicalCount + "/" + bag.physicalSlots +
                      "   Contaminated " + bag.ContaminatedCount;

        var sb = new StringBuilder();
        if (bag.collected.Count == 0)
            sb.Append("<color=#9FB3C8>No evidence yet. Put on gloves, then examine the body in the Cold Room.</color>");
        foreach (var d in bag.collected)
        {
            sb.Append("<b>").Append(d.id).Append("  ").Append(d.displayName).Append("</b>  <size=15>[").Append(d.kind).Append("]</size>");
            if (d.contaminated) sb.Append("  <color=#FF6060>CONTAMINATED</color>");
            sb.Append("\n<size=17><color=#B8C4D0>").Append(d.description).Append("</color></size>\n");
        }
        evidenceText.text = sb.ToString();

        custodyText.text = "<b>CHAIN OF CUSTODY</b>\n" +
                           (ChainOfCustodyLog.Instance != null ? ChainOfCustodyLog.Instance.AsText(26) : "");
    }
}
