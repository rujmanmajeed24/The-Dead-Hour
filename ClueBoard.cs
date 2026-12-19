using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The Dead Hour - evidence board in the Interrogation room.
// Four claims (WHO / HOW / WHEN / WHY), each with an answer and up to 2 pieces of evidence.
// Red strings (LineRenderer) are drawn on the 3D board from Slot_WHO... to evidence cards.
// Accuse -> Case Closed / Case Collapses / Wrong Man. Put on "Systems".
public class ClueBoard : MonoBehaviour, IInteractable
{
    public static ClueBoard Instance;

    static readonly string[] Claims = { "WHO", "HOW", "WHEN", "WHY" };
    static readonly string[][] Options =
    {
        new[] { "Dr. Selene Hart", "Marcus Doyle", "Nadia Frost", "Julian Marsh" },
        new[] { "Blunt force to the head", "Poisoned coffee", "Injected insulin overdose", "Locked in the cold room (hypothermia)" },
        new[] { "20:30 - 21:00 (tablet estimate)", "23:10 - 23:40", "23:29 exactly (CCTV stamp)", "00:00 - 00:05" },
        new[] { "Revenge for a suspension", "Silence the case 0412 audit (falsified results)", "Rivalry over a promotion", "Stealing drugs" }
    };
    static readonly int[] Correct = { 3, 2, 1, 1 };
    static readonly string[][] Supports =
    {
        new[] { "E09", "E11", "E12", "E13" },
        new[] { "E01", "E04", "E05", "E06", "E07" },
        new[] { "E02", "E10", "E11", "E14" },
        new[] { "E15", "E17" }
    };

    readonly int[] answer = { -1, -1, -1, -1 };
    readonly string[,] slots = new string[4, 2];

    GameObject panel;
    TextMeshProUGUI[] answerLabels = new TextMeshProUGUI[4];
    TextMeshProUGUI[,] slotLabels = new TextMeshProUGUI[4, 2];
    TextMeshProUGUI accuseLabel, hintText;
    bool confirmAccuse;

    Transform board;
    readonly Transform[] slotMarkers = new Transform[4];
    readonly List<GameObject> strings = new List<GameObject>();
    Material redMat, cardMat;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Awake()
    {
        Instance = this;
        BuildUI();
    }

    void Start()
    {
        board = PlayerController.FindByPrefix("P_EvidenceBoard");
        if (board == null) { Debug.LogWarning("ClueBoard: P_EvidenceBoard not found"); return; }
        var proxy = board.gameObject.AddComponent<ClueBoardProxy>();
        proxy.target = this;
        for (int i = 0; i < 4; i++) slotMarkers[i] = EvidenceSetup.FindChild(board, "Slot_" + Claims[i]);

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null)
        {
            redMat = new Material(shader); redMat.SetColor("_BaseColor", new Color(0.8f, 0.05f, 0.05f));
            cardMat = new Material(shader); cardMat.SetColor("_BaseColor", new Color(0.95f, 0.93f, 0.85f));
        }
    }

    // IInteractable (used through ClueBoardProxy on the board object)
    public string GetPrompt() { return "Build the case on the evidence board"; }
    public void Interact() { Open(); }

    public void Open()
    {
        panel.SetActive(true);
        confirmAccuse = false;
        RefreshLabels();
        if (PlayerController.Instance != null) PlayerController.Instance.Freeze(true);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(false);
        if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Accusation);
    }

    public void Close()
    {
        panel.SetActive(false);
        DrawStrings();
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Accusation)
            GameManager.Instance.SetState(GameState.Investigation);
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Ending)
        {
            if (PlayerController.Instance != null) PlayerController.Instance.Freeze(false);
            if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(true);
        }
    }

    void CycleAnswer(int claim)
    {
        answer[claim] = (answer[claim] + 1) % Options[claim].Length;
        confirmAccuse = false;
        RefreshLabels();
    }

    void CycleSlot(int claim, int slot)
    {
        var bag = EvidenceBag.Instance;
        if (bag == null) return;
        var ids = new List<string>();
        foreach (var d in bag.collected) ids.Add(d.id);
        int idx = slots[claim, slot] == null ? -1 : ids.IndexOf(slots[claim, slot]);
        idx++;
        slots[claim, slot] = idx < ids.Count ? ids[idx] : null;
        confirmAccuse = false;
        RefreshLabels();
    }

    void RefreshLabels()
    {
        for (int i = 0; i < 4; i++)
        {
            answerLabels[i].text = answer[i] < 0 ? "<color=#9FB3C8>(click to choose)</color>" : Options[i][answer[i]];
            for (int j = 0; j < 2; j++)
            {
                string id = slots[i, j];
                if (id == null) slotLabels[i, j].text = "<color=#9FB3C8>+ evidence</color>";
                else
                {
                    var d = EvidenceDatabase.Get(id);
                    slotLabels[i, j].text = id + " " + d.displayName + (d.contaminated ? " <color=#FF6060>(C)</color>" : "");
                }
            }
        }
        accuseLabel.text = confirmAccuse ? "CLICK AGAIN TO CONFIRM (final)" : "ACCUSE";
    }

    void Accuse()
    {
        for (int i = 0; i < 4; i++)
            if (answer[i] < 0) { hintText.text = "<color=#FF7070>Choose an answer for " + Claims[i] + " first.</color>"; return; }
        if (!confirmAccuse) { confirmAccuse = true; RefreshLabels(); return; }

        var bag = EvidenceBag.Instance;
        int rightClaims = 0;
        bool allStrong = true;
        var weak = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            bool right = answer[i] == Correct[i];
            int valid = 0;
            for (int j = 0; j < 2; j++)
            {
                string id = slots[i, j];
                if (id == null) continue;
                if (j == 1 && id == slots[i, 0]) continue;   // same card twice counts once
                if (System.Array.IndexOf(Supports[i], id) >= 0 && bag != null && bag.IsValid(id)) valid++;
            }
            if (right) rightClaims++;
            if (!right || valid < 2) { allStrong = false; weak.Add(Claims[i]); }
        }

        DrawStrings();
        panel.SetActive(false);
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (answer[0] != Correct[0])
            gm.EndGame(EndingType.WrongMan, "You accused " + Options[0][answer[0]] + ". The real killer walks out of the building at dawn.");
        else if (rightClaims == 4 && allStrong)
            gm.EndGame(EndingType.CaseClosed, "Every claim is right and backed by two clean pieces of evidence. Julian Marsh is arrested for the murder of Dr. Idris Vale.");
        else
            gm.EndGame(EndingType.CaseCollapses, "You named the right man, but the case is weak on: " + string.Join(", ", weak) +
                       ". Marsh's lawyer tears it apart in court.");
    }

    void DrawStrings()
    {
        foreach (var g in strings) if (g != null) Destroy(g);
        strings.Clear();
        if (board == null || slotMarkers[0] == null || slotMarkers[3] == null) return;

        Vector3 right = (slotMarkers[3].position - slotMarkers[0].position);
        right.y = 0f;
        right = right.sqrMagnitude > 0.0001f ? right.normalized : board.right;
        Vector3 up = Vector3.up;
        Vector3 normal = Vector3.Cross(right, up);

        for (int i = 0; i < 4; i++)
        {
            if (slotMarkers[i] == null) continue;
            for (int j = 0; j < 2; j++)
            {
                if (slots[i, j] == null) continue;
                Vector3 cardPos = slotMarkers[i].position + up * (-0.25f - 0.17f * j) + right * (j == 0 ? -0.08f : 0.08f);

                var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                card.name = "BoardCard_" + slots[i, j];
                Destroy(card.GetComponent<Collider>());
                card.transform.position = cardPos;
                card.transform.rotation = Quaternion.LookRotation(normal, up);
                card.transform.localScale = new Vector3(0.12f, 0.08f, 0.006f);
                if (cardMat != null) card.GetComponent<Renderer>().material = cardMat;
                strings.Add(card);

                var lineGO = new GameObject("String_" + Claims[i] + "_" + j);
                var lr = lineGO.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.SetPosition(0, slotMarkers[i].position);
                lr.SetPosition(1, cardPos + up * 0.04f);
                lr.startWidth = lr.endWidth = 0.006f;
                if (redMat != null) lr.material = redMat;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                strings.Add(lineGO);
            }
        }
    }

    void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas("Board_Canvas", 27);
        var bg = UIFactory.CreatePanel(canvas.transform, "BoardPanel", new Color(0.12f, 0.08f, 0.05f, 0.96f));
        UIFactory.Stretch(bg.rectTransform, 60);
        panel = bg.gameObject;

        var title = UIFactory.CreateText(panel.transform, "Title",
            "<b>EVIDENCE BOARD</b>   <size=22>Pick an answer for each claim and pin 2 pieces of supporting evidence.</size>", 34, TextAlignmentOptions.TopLeft);
        UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(40, -25), new Vector2(1700, 60));

        for (int i = 0; i < 4; i++)
        {
            float y = -120 - i * 165;
            int claim = i;
            var lbl = UIFactory.CreateText(panel.transform, "Claim" + i, "<b>" + Claims[i] + "</b>", 40, TextAlignmentOptions.TopLeft);
            UIFactory.Place(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(40, y), new Vector2(200, 60));
            lbl.color = new Color(1f, 0.4f, 0.35f);

            var ab = UIFactory.CreateButton(panel.transform, "Answer" + i, 24, () => CycleAnswer(claim));
            UIFactory.Place((RectTransform)ab.transform, new Vector2(0f, 1f), new Vector2(230, y), new Vector2(660, 60));
            answerLabels[i] = ab.GetComponentInChildren<TextMeshProUGUI>();

            for (int j = 0; j < 2; j++)
            {
                int slot = j;
                var sb = UIFactory.CreateButton(panel.transform, "Slot" + i + j, 20, () => CycleSlot(claim, slot));
                UIFactory.Place((RectTransform)sb.transform, new Vector2(0f, 1f), new Vector2(910 + j * 450, y), new Vector2(430, 60));
                slotLabels[i, j] = sb.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        hintText = UIFactory.CreateText(panel.transform, "Hint",
            "<color=#C8B89A>Click an answer to cycle choices. Click an evidence slot to cycle through your notebook. Contaminated (C) evidence does not count.</color>",
            20, TextAlignmentOptions.TopLeft);
        UIFactory.Place(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(40, 120), new Vector2(1500, 60));

        var acc = UIFactory.CreateButton(panel.transform, "ACCUSE", 30, Accuse);
        UIFactory.Place((RectTransform)acc.transform, new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(560, 70));
        acc.GetComponent<Image>().color = new Color(0.5f, 0.08f, 0.08f, 0.95f);
        accuseLabel = acc.GetComponentInChildren<TextMeshProUGUI>();

        var close = UIFactory.CreateButton(panel.transform, "Close", 24, Close);
        UIFactory.Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(240, 60));
        panel.SetActive(false);
    }
}
