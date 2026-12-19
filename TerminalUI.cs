using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The Dead Hour - Security room terminals.
//  Terminal A (P_Monitor_A): E10 cloud badge log, E13 CCTV frame + height ruler, E14 clock drift.
//  Terminal B (P_Monitor_B): E11 local door-controller log, E12 admin console.
// Also renders the CCTV frame once at start (hooded 1.85 m dummy in the back door), then hides the dummy.
// Put on "Systems".
public class TerminalUI : MonoBehaviour
{
    public static TerminalUI Instance;
    public KeyCode closeKey = KeyCode.Q;

    [Header("Height puzzle")]
    public float minValidHeight = 1.76f;
    public float maxValidHeight = 1.95f;

    GameObject panel, cctvGroup;
    TextMeshProUGUI title, body, cctvStamp, cctvInfo;
    Button tab1, tab2, actionBtn, measureBtn, syncBtn;
    TextMeshProUGUI tab1Label, tab2Label, actionLabel;
    RawImage cctvImage;
    HeightMeasure measure;
    RenderTexture cctvRT;

    string terminal = "A";
    string page = "";
    string pageEvidence = "";
    bool clockFixed;

    public bool IsOpen { get { return panel != null && panel.activeSelf; } }

    void Awake()
    {
        Instance = this;
        BuildUI();
    }

    void Start()
    {
        AddStation("P_Monitor_A", "A", "Use terminal A  (cloud log, CCTV)");
        AddStation("P_Monitor_B", "B", "Use terminal B  (door controller, admin)");
        StartCoroutine(CaptureCCTV());
    }

    void Update()
    {
        if (IsOpen && Input.GetKeyDown(closeKey) && (GameManager.Instance == null || !GameManager.Instance.Paused))
            Close();
    }

    void AddStation(string objName, string id, string prompt)
    {
        Transform t = PlayerController.FindByPrefix(objName);
        if (t == null) { Debug.LogWarning("TerminalUI: " + objName + " not found"); return; }
        var st = t.GetComponent<TerminalStation>();
        if (st == null) st = t.gameObject.AddComponent<TerminalStation>();
        st.terminalId = id;
        st.prompt = prompt;
    }

    // ---------------- open / close ----------------
    public void Open(string id)
    {
        terminal = id;
        panel.SetActive(true);
        if (PlayerController.Instance != null) PlayerController.Instance.Freeze(true);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(false);

        if (id == "A")
        {
            title.text = "SECURITY TERMINAL A   <size=22><color=#9FB3C8>MFI Access Cloud + CCTV</color></size>";
            SetTab(tab1, tab1Label, "Cloud badge log", () => ShowPage("cloud"));
            SetTab(tab2, tab2Label, "CCTV  CAM-03", () => ShowPage("cctv"));
            ShowPage("cloud");
        }
        else
        {
            title.text = "SECURITY TERMINAL B   <size=22><color=#9FB3C8>Door controller + Admin</color></size>";
            SetTab(tab1, tab1Label, "Door controller (local)", () => ShowPage("local"));
            SetTab(tab2, tab2Label, "Admin console", () => ShowPage("admin"));
            ShowPage("local");
        }
    }

    public void Close()
    {
        measure.Clear();
        panel.SetActive(false);
        if (PlayerController.Instance != null) PlayerController.Instance.Freeze(false);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(true);
    }

    void SetTab(Button b, TextMeshProUGUI label, string text, UnityEngine.Events.UnityAction a)
    {
        label.text = text;
        b.onClick.RemoveAllListeners();
        b.onClick.AddListener(a);
    }

    // ---------------- pages ----------------
    void ShowPage(string p)
    {
        page = p;
        measure.Clear();
        bool cctv = p == "cctv";
        cctvGroup.SetActive(cctv);
        body.rectTransform.sizeDelta = cctv ? new Vector2(740, 760) : new Vector2(1150, 760);
        actionBtn.gameObject.SetActive(!cctv);

        const string M = "<mspace=0.6em>";
        switch (p)
        {
            case "cloud":
                pageEvidence = "E10";
                body.text = "<b>MFI ACCESS CLOUD</b>   site: Meridian Forensic Institute   synced 00:29\n\n" + M +
                    "#4466  18:02  VALE, I.     VALE-0001  MAIN  IN\n" +
                    "#4467  19:40  HART, S.     HART-0233  MAIN  IN\n" +
                    "#4468  21:15  FROST, N.    FROST-0310 MAIN  IN\n" +
                    "#4469  22:10  SECURITY     GUARD-01   MAIN  OUT\n" +
                    "#4470  22:31  HART, S.     HART-0233  LAB2  IN\n" +
                    "#4472  23:05  HART, S.     HART-0233  MAIN  OUT\n" +
                    "#4473  23:12  DOYLE, M.    DOYLE-0471 BACK  IN\n" +
                    "#4474  00:05  MARSH, J.    MARSH-0102 MAIN  IN\n" +
                    "#4475  00:06  FROST, N.    FROST-0310 COLD  IN</mspace>\n\n" +
                    "<color=#9FB3C8>Card DOYLE-0471 status: ACTIVE.  Doyle's card was suspended on 03 Dec.\n" +
                    "Look at the row numbers carefully.</color>";
                break;

            case "local":
                pageEvidence = "E11";
                body.text = "<b>DOOR CONTROLLER  DC-MAIN-01</b>   local flash buffer (not editable from cloud)\n\n" + M +
                    "4466  18:02:11  VALE-0001   MAIN IN\n" +
                    "4467  19:40:52  HART-0233   MAIN IN\n" +
                    "4468  21:15:07  FROST-0310  MAIN IN\n" +
                    "4469  22:10:44  GUARD-01    MAIN OUT\n" +
                    "4470  22:31:19  HART-0233   LAB2 IN\n" +
                    "<color=#FFD070>4471  22:47:12  MARSH-0102  MAIN IN</color>\n" +
                    "4472  23:05:40  HART-0233   MAIN OUT\n" +
                    "4473  23:12:03  DOYLE-0471  BACK IN\n" +
                    "4474  00:05:31  MARSH-0102  MAIN IN\n" +
                    "4475  00:06:02  FROST-0310  COLD IN</mspace>\n\n" +
                    "<color=#9FB3C8>Compare with the cloud log on terminal A.</color>";
                break;

            case "admin":
                pageEvidence = "E12";
                body.text = "<b>ADMIN CONSOLE</b>   audit trail, last 24 h\n\n" + M +
                    "03 Dec 09:14  ADMIN-01  CARD DOYLE-0471   ACTIVE -> SUSPENDED\n" +
                    "11 Dec 17:30  ADMIN-01  BACKUP           nightly ok\n" +
                    "<color=#FFD070>11 Dec 22:48  ADMIN-02  CARD DOYLE-0471   SUSPENDED -> ACTIVE</color>\n" +
                    "<color=#FFD070>11 Dec 22:49  ADMIN-02  CLOUD LOG         row #4471 deleted</color>\n" +
                    "11 Dec 23:58  ADMIN-02  LOGOUT</mspace>\n\n" +
                    "ADMIN-01 = IT office (day shift)\nADMIN-02 = <b>J. Marsh, Deputy Director</b>";
                break;

            case "cctv":
                pageEvidence = "E13";
                body.text = "<b>CCTV  CAM-03</b>  back door, facing the door straight on.\n\n" +
                    "A hooded figure enters by the back door. The camera's time stamp reads <b>23:29:04</b>.\n\n" +
                    "<b>Height ruler</b>: the door opening is exactly <b>2.10 m</b>. Press <b>Measure height</b>, then click: door top, door bottom, head top, feet.\n\n" +
                    "<b>Clock</b>: CAM-03 is not synced to the network clock. Press <b>Sync camera clock</b>.\n\n" +
                    "<color=#9FB3C8>Known heights: Frost 1.60 m, Hart 1.62 m, Doyle 1.68 m, Marsh 1.85 m.</color>";
                UpdateStamp();
                cctvInfo.text = Has("E13") ? "Height already measured (E13 in notebook)." : "Press Measure height.";
                break;
        }
        RefreshActionButton();
    }

    void RefreshActionButton()
    {
        if (page == "cctv") return;
        bool have = Has(pageEvidence);
        actionLabel.text = have ? "Already in notebook (" + pageEvidence + ")" : "Copy record to notebook (" + pageEvidence + ")";
        actionBtn.interactable = !have;
    }

    void CopyRecord()
    {
        if (string.IsNullOrEmpty(pageEvidence) || EvidenceBag.Instance == null) return;
        if (EvidenceBag.Instance.Add(pageEvidence, false, "Copied from terminal " + terminal))
        {
            var d = EvidenceDatabase.Get(pageEvidence);
            if (HUD.Instance != null) HUD.Instance.ShowMessage(d.id + " " + d.displayName + " copied to notebook.", 3f);
        }
        RefreshActionButton();
    }

    // ---------------- CCTV: clock + height ----------------
    void SyncClock()
    {
        clockFixed = true;
        UpdateStamp();
        if (EvidenceBag.Instance != null && EvidenceBag.Instance.Add("E14", false, "Clock check CAM-03"))
        {
            string extra = Has("E10") ? " Same minute as the DOYLE-0471 swipe in the cloud log." : "";
            if (HUD.Instance != null)
                HUD.Instance.ShowMessage("CAM-03 clock was 00:17:04 fast. Real entry time: 23:12." + extra, 6f);
        }
    }

    void UpdateStamp()
    {
        cctvStamp.text = clockFixed
            ? "CAM-03   11-12   <color=#7CFC9A>23:12:00 (corrected)</color>   <size=16>was 23:29:04</size>"
            : "CAM-03   11-12   23:29:04";
    }

    void StartMeasure()
    {
        measure.Begin();
    }

    void OnMeasured(float h)
    {
        bool ok = h >= minValidHeight && h <= maxValidHeight;
        if (!ok)
        {
            cctvInfo.text += "\n<color=#FF7070>" + h.ToString("0.00") + " m does not look right. Measure again carefully.</color>";
            return;
        }
        var d = EvidenceDatabase.Get("E13");
        if (d != null)
            d.description = "Hooded figure at the back door (stamp 23:29). Measured " + h.ToString("0.00") +
                            " m against the 2.10 m door. Doyle is 1.68 m, Hart 1.62, Frost 1.60: only Marsh (1.85 m) fits.";
        cctvInfo.text += "\n<color=#7CFC9A>About " + h.ToString("0.00") + " m. Doyle is 1.68 m: it is NOT Doyle. Only Marsh is that tall.</color>";
        if (EvidenceBag.Instance != null) EvidenceBag.Instance.Add("E13", false, "Height measured, CCTV");
    }

    IEnumerator CaptureCCTV()
    {
        Transform frame = PlayerController.FindByPrefix("P_DoorFrame_Back");
        Transform dummy = PlayerController.FindByPrefix("P_HoodedDummy_CCTV");
        Transform start = PlayerController.FindByPrefix("PlayerStart");
        if (frame == null) { Debug.LogWarning("TerminalUI: P_DoorFrame_Back not found, no CCTV image"); yield break; }

        Transform bottom = EvidenceSetup.FindChild(frame, "Ref_DoorBottom");
        Vector3 basePos = bottom != null ? bottom.position : frame.position;
        Vector3 toCorridor = start != null ? start.position - basePos : -frame.forward;
        toCorridor.y = 0f;
        toCorridor.Normalize();

        var camGO = new GameObject("CCTV_RenderCam");
        var cam = camGO.AddComponent<Camera>();
        cam.transform.position = basePos + toCorridor * 5f + Vector3.up * 1.05f;
        cam.transform.LookAt(basePos + Vector3.up * 1.05f);   // level, perpendicular to the door
        cam.fieldOfView = 40f;
        cam.nearClipPlane = 0.05f;
        cctvRT = new RenderTexture(960, 540, 24);
        cam.targetTexture = cctvRT;

        var lightGO = new GameObject("CCTV_TempLight");
        var l = lightGO.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 8f;
        l.intensity = 3f;
        lightGO.transform.position = basePos + toCorridor * 2.5f + Vector3.up * 2.6f;

        if (dummy != null) dummy.gameObject.SetActive(true);
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        cam.enabled = false;
        Destroy(lightGO);
        if (dummy != null) dummy.gameObject.SetActive(false);   // the figure only exists on the recording
        cctvImage.texture = cctvRT;
    }

    bool Has(string id) { return EvidenceBag.Instance != null && EvidenceBag.Instance.Has(id); }

    // ---------------- UI ----------------
    void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas("Terminal_Canvas", 25);
        var bg = UIFactory.CreatePanel(canvas.transform, "TerminalPanel", new Color(0.02f, 0.05f, 0.06f, 0.97f));
        UIFactory.Stretch(bg.rectTransform, 50);
        panel = bg.gameObject;

        title = UIFactory.CreateText(panel.transform, "Title", "", 34, TextAlignmentOptions.TopLeft);
        UIFactory.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(40, -25), new Vector2(1500, 50));
        title.color = new Color(0.55f, 1f, 0.75f);

        tab1 = UIFactory.CreateButton(panel.transform, "Tab1", 24, null);
        UIFactory.Place((RectTransform)tab1.transform, new Vector2(0f, 1f), new Vector2(40, -85), new Vector2(380, 50));
        tab1Label = tab1.GetComponentInChildren<TextMeshProUGUI>();
        tab2 = UIFactory.CreateButton(panel.transform, "Tab2", 24, null);
        UIFactory.Place((RectTransform)tab2.transform, new Vector2(0f, 1f), new Vector2(440, -85), new Vector2(380, 50));
        tab2Label = tab2.GetComponentInChildren<TextMeshProUGUI>();

        var close = UIFactory.CreateButton(panel.transform, "Close (Q)", 24, Close);
        UIFactory.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-40, -25), new Vector2(240, 50));

        body = UIFactory.CreateText(panel.transform, "Body", "", 23, TextAlignmentOptions.TopLeft);
        UIFactory.Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(40, -160), new Vector2(1150, 760));
        body.color = new Color(0.8f, 1f, 0.85f);

        actionBtn = UIFactory.CreateButton(panel.transform, "Action", 24, CopyRecord);
        UIFactory.Place((RectTransform)actionBtn.transform, new Vector2(0f, 0f), new Vector2(40, 40), new Vector2(560, 60));
        actionLabel = actionBtn.GetComponentInChildren<TextMeshProUGUI>();

        // CCTV group (right side)
        var group = new GameObject("CCTVGroup", typeof(RectTransform));
        group.transform.SetParent(panel.transform, false);
        UIFactory.Stretch((RectTransform)group.transform, 0);
        cctvGroup = group;

        var imgGO = new GameObject("CCTVImage", typeof(RectTransform));
        imgGO.transform.SetParent(group.transform, false);
        var raw = imgGO.AddComponent<RawImage>();
        raw.color = new Color(0.82f, 0.95f, 0.85f);
        UIFactory.Place(raw.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -160), new Vector2(960, 540));
        cctvImage = raw;

        cctvStamp = UIFactory.CreateText(raw.transform, "Stamp", "", 22, TextAlignmentOptions.TopLeft);
        UIFactory.Place(cctvStamp.rectTransform, new Vector2(0f, 1f), new Vector2(12, -8), new Vector2(900, 40));

        measure = imgGO.AddComponent<HeightMeasure>();
        measure.imageRect = raw.rectTransform;
        measure.OnMeasured = OnMeasured;

        cctvInfo = UIFactory.CreateText(group.transform, "CCTVInfo", "", 22, TextAlignmentOptions.TopLeft);
        UIFactory.Place(cctvInfo.rectTransform, new Vector2(1f, 1f), new Vector2(-40, -780), new Vector2(960, 90));
        measure.info = cctvInfo;

        measureBtn = UIFactory.CreateButton(group.transform, "Measure height", 24, StartMeasure);
        UIFactory.Place((RectTransform)measureBtn.transform, new Vector2(1f, 0f), new Vector2(-40, 40), new Vector2(420, 60));
        syncBtn = UIFactory.CreateButton(group.transform, "Sync camera clock", 24, SyncClock);
        UIFactory.Place((RectTransform)syncBtn.transform, new Vector2(1f, 0f), new Vector2(-480, 40), new Vector2(420, 60));

        panel.SetActive(false);
    }
}
