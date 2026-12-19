using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The Dead Hour - interrogation. Pick a suspect, they make a claim, you present evidence.
// Right evidence breaks the claim and moves to the next node; wrong evidence = strike.
// Suspects are placeholder capsules at their exact heights until Mixamo characters arrive.
// Put on "Systems".
public class DialogueRunner : MonoBehaviour
{
    public static DialogueRunner Instance;

    readonly Dictionary<string, DialogueNode> progress = new Dictionary<string, DialogueNode>();
    readonly HashSet<string> visited = new HashSet<string>();
    readonly HashSet<string> broken = new HashSet<string>();

    GameObject selectPanel, dialoguePanel;
    TextMeshProUGUI speakerText, lineText;
    RectTransform evidenceGrid;
    readonly List<Button> selectButtons = new List<Button>();

    SuspectProfile current;
    GameObject placeholder;
    Transform table, chair;

    public bool IsOpen { get { return selectPanel.activeSelf || dialoguePanel.activeSelf; } }
    public bool IsBroken(string suspectId) { return broken.Contains(suspectId); }

    void Awake()
    {
        Instance = this;
        BuildUI();
    }

    void Start()
    {
        table = PlayerController.FindByPrefix("P_InterrogationTable");
        chair = PlayerController.FindByPrefix("P_Chair_Suspect");
        if (table != null && table.GetComponent<InterrogationStation>() == null) table.gameObject.AddComponent<InterrogationStation>();
        if (chair != null && chair.GetComponent<InterrogationStation>() == null) chair.gameObject.AddComponent<InterrogationStation>();
        if (table == null) Debug.LogWarning("DialogueRunner: P_InterrogationTable not found");

        foreach (var id in DialogueDatabase.Order)
            progress[id] = DialogueDatabase.Get(id).first;
    }

    // ---------------- open / close ----------------
    public void OpenSelect()
    {
        Freeze(true);
        if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Interrogation);
        for (int i = 0; i < DialogueDatabase.Order.Length; i++)
        {
            var p = DialogueDatabase.Get(DialogueDatabase.Order[i]);
            string status = broken.Contains(p.id) ? "  <color=#7CFC9A>(statement broken)</color>" : "";
            selectButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = p.displayName + "  <size=20>" + p.role + "</size>" + status;
        }
        selectPanel.SetActive(true);
        dialoguePanel.SetActive(false);
    }

    public void CloseAll()
    {
        selectPanel.SetActive(false);
        dialoguePanel.SetActive(false);
        if (placeholder != null) Destroy(placeholder);
        current = null;
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Interrogation)
            GameManager.Instance.SetState(GameState.Investigation);
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Ending) Freeze(false);
    }

    void ChooseSuspect(string id)
    {
        current = DialogueDatabase.Get(id);
        selectPanel.SetActive(false);
        dialoguePanel.SetActive(true);
        SpawnPlaceholder(current);

        speakerText.text = current.displayName + "   <size=22><color=#9FB3C8>" + current.role + "</color></size>";
        string first = visited.Contains(id) ? "" : current.intro + "\n\n";
        visited.Add(id);

        var node = progress[id];
        if (node == null) lineText.text = current.finalText;
        else lineText.text = first + "\"" + node.text + "\"\n\n<color=#FFD070>Present evidence that contradicts this, or leave.</color>";
        RebuildEvidenceButtons();
    }

    void BackToSelect()
    {
        if (placeholder != null) Destroy(placeholder);
        OpenSelect();
    }

    // ---------------- presenting evidence ----------------
    void Present(string evId)
    {
        if (current == null) return;
        var node = progress[current.id];
        var bag = EvidenceBag.Instance;
        var ev = EvidenceDatabase.Get(evId);
        if (node == null)
        {
            lineText.text = current.finalText;
            return;
        }

        bool match = System.Array.IndexOf(node.requiredEvidenceIds, evId) >= 0;
        if (match)
        {
            if (bag != null && !bag.IsValid(evId))
            {
                lineText.text = "<color=#FF7070>You show " + ev.displayName + ", but it is contaminated. It won't stand up.</color>\n\n\"" + node.text + "\"";
                return;
            }
            if (!string.IsNullOrEmpty(node.alsoRequiredId) && (bag == null || !bag.IsValid(node.alsoRequiredId)))
            {
                lineText.text = "\"" + node.missingAlsoText + "\"";
                return;
            }

            string line = "<color=#7CFC9A>[" + evId + " " + ev.displayName + "]</color>\n\"" + node.successText + "\"";
            if (!string.IsNullOrEmpty(node.givesEvidenceId) && bag != null && bag.Add(node.givesEvidenceId, false, "Handed over by " + current.displayName))
            {
                var g = EvidenceDatabase.Get(node.givesEvidenceId);
                line += "\n\n<color=#7CFC9A>Received " + g.id + " " + g.displayName + ".</color>";
            }

            progress[current.id] = node.nextNode;
            if (node.nextNode != null)
            {
                line += "\n\n\"" + node.nextNode.text + "\"";
            }
            else
            {
                broken.Add(current.id);
                line += "\n\n<b>" + current.displayName + "'s story has collapsed.</b>\n\"" + current.finalText + "\"";
                if (HUD.Instance != null) HUD.Instance.ShowMessage(current.displayName + ": all three pressure points broken.", 4f);
            }
            lineText.text = line;
            RebuildEvidenceButtons();
        }
        else
        {
            lineText.text = "<color=#FF7070>[" + evId + " " + ev.displayName + "]</color>\n\"That proves nothing.\"\n\n\"" + node.text + "\"";
            if (node.strikeOnWrong && GameManager.Instance != null)
            {
                GameManager.Instance.AddStrike("Wrong evidence shown to " + current.displayName + ".");
                if (GameManager.Instance.State == GameState.Ending) CloseAll();
            }
        }
    }

    // ---------------- placeholder suspect ----------------
    void SpawnPlaceholder(SuspectProfile p)
    {
        if (placeholder != null) Destroy(placeholder);
        Transform anchor = chair != null ? chair : table;
        if (anchor == null) return;

        placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        placeholder.name = "Suspect_" + p.id;
        Destroy(placeholder.GetComponent<Collider>());
        placeholder.transform.localScale = new Vector3(0.45f, p.height / 2f, 0.45f);   // capsule is 2 m tall at scale 1

        Vector3 pos = anchor.position;
        if (table != null && chair != null)
        {
            Vector3 away = chair.position - table.position;
            away.y = 0f;
            pos += away.normalized * 0.45f;   // stand just behind the chair
        }
        pos.y = anchor.position.y + p.height / 2f;
        placeholder.transform.position = pos;
        if (table != null)
        {
            Vector3 look = table.position; look.y = pos.y;
            placeholder.transform.LookAt(look);
        }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader != null)
        {
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", p.color);
            placeholder.GetComponent<Renderer>().material = mat;
        }
    }

    // ---------------- UI ----------------
    void RebuildEvidenceButtons()
    {
        foreach (Transform c in evidenceGrid) Destroy(c.gameObject);
        var bag = EvidenceBag.Instance;
        if (bag == null) return;
        foreach (var d in bag.collected)
        {
            string id = d.id;
            string label = id + "  " + d.displayName + (d.contaminated ? "  <color=#FF6060>(C)</color>" : "");
            var b = UIFactory.CreateButton(evidenceGrid, label, 17, () => Present(id));
        }
    }

    void Freeze(bool f)
    {
        if (PlayerController.Instance != null) PlayerController.Instance.Freeze(f);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(!f);
    }

    void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas("Dialogue_Canvas", 26);

        // ---- suspect select ----
        var sp = UIFactory.CreatePanel(canvas.transform, "SelectPanel", new Color(0.03f, 0.03f, 0.05f, 0.92f));
        UIFactory.Place(sp.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 560));
        selectPanel = sp.gameObject;
        var st = UIFactory.CreateText(selectPanel.transform, "Title", "<b>INTERROGATION</b>\n<size=22>Who do you want to question?</size>", 34, TextAlignmentOptions.Center);
        UIFactory.Place(st.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(860, 100));
        for (int i = 0; i < DialogueDatabase.Order.Length; i++)
        {
            string id = DialogueDatabase.Order[i];
            var b = UIFactory.CreateButton(selectPanel.transform, id, 26, () => ChooseSuspect(id));
            UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0, -140 - i * 78), new Vector2(780, 66));
            selectButtons.Add(b);
        }
        var close = UIFactory.CreateButton(selectPanel.transform, "Leave room", 24, CloseAll);
        UIFactory.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0, 24), new Vector2(300, 56));
        selectPanel.SetActive(false);

        // ---- dialogue ----
        var dp = UIFactory.CreatePanel(canvas.transform, "DialoguePanel", new Color(0.03f, 0.03f, 0.05f, 0.9f));
        RectTransform drt = dp.rectTransform;
        drt.anchorMin = new Vector2(0f, 0f);
        drt.anchorMax = new Vector2(1f, 0f);
        drt.pivot = new Vector2(0.5f, 0f);
        drt.offsetMin = new Vector2(40, 30);
        drt.offsetMax = new Vector2(-40, 30);
        drt.sizeDelta = new Vector2(-80, 560);
        dialoguePanel = dp.gameObject;

        speakerText = UIFactory.CreateText(dialoguePanel.transform, "Speaker", "", 32, TextAlignmentOptions.TopLeft);
        UIFactory.Place(speakerText.rectTransform, new Vector2(0f, 1f), new Vector2(30, -18), new Vector2(1300, 46));
        speakerText.color = new Color(1f, 0.85f, 0.6f);

        lineText = UIFactory.CreateText(dialoguePanel.transform, "Line", "", 24, TextAlignmentOptions.TopLeft);
        UIFactory.Place(lineText.rectTransform, new Vector2(0f, 1f), new Vector2(30, -70), new Vector2(1780, 230));

        var gridGO = new GameObject("EvidenceGrid", typeof(RectTransform));
        gridGO.transform.SetParent(dialoguePanel.transform, false);
        evidenceGrid = (RectTransform)gridGO.transform;
        UIFactory.Place(evidenceGrid, new Vector2(0f, 0f), new Vector2(30, 20), new Vector2(1500, 240));
        var grid = gridGO.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(365, 42);
        grid.spacing = new Vector2(8, 8);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.UpperLeft;

        var back = UIFactory.CreateButton(dialoguePanel.transform, "Other suspect", 22, BackToSelect);
        UIFactory.Place((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(-30, 90), new Vector2(240, 52));
        var leave = UIFactory.CreateButton(dialoguePanel.transform, "Leave", 22, CloseAll);
        UIFactory.Place((RectTransform)leave.transform, new Vector2(1f, 0f), new Vector2(-30, 24), new Vector2(240, 52));
        dialoguePanel.SetActive(false);
    }
}
