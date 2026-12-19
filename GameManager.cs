using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// The Dead Hour - game states, 45-minute clock, intro screen, pause menu, strikes, score.
// Put on "Systems".
public enum GameState { Intro, Investigation, Interrogation, Accusation, Ending }
public enum EndingType { CaseClosed, CaseCollapses, WrongMan }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // EndingController (later task) listens to this. Args: ending, reason text.
    public static event System.Action<EndingType, string> OnGameEnded;

    [Header("Time")]
    public float totalGameMinutes = 45f;
    public float realSecondsPerGameMinute = 20f;   // 45 game min = 15 real min

    [Header("Rules")]
    public int maxStrikes = 3;

    [Header("Testing")]
    public bool skipIntro = false;

    public GameState State { get; private set; }
    public int Strikes { get; private set; }
    public bool Paused { get; private set; }
    public EndingType LastEnding { get; private set; }
    public float MinutesLeft { get { return Mathf.Max(0f, totalGameMinutes - GameClock.elapsedMinutes); } }

    GameObject introPanel, pausePanel, fallbackEndPanel;
    TextMeshProUGUI fallbackEndText;
    bool frozenBeforePause;

    void Awake()
    {
        Instance = this;
        // reset static data (also needed when the scene is restarted)
        Time.timeScale = 1f;
        GameClock.elapsedMinutes = 0f;
        Gloves.On = false;
        foreach (var d in EvidenceDatabase.All.Values) d.contaminated = false;
        State = GameState.Intro;
        BuildUI();
    }

    IEnumerator Start()
    {
        yield return null;   // let PlayerController finish its Start first
        if (skipIntro) StartInvestigation();
        else ShowIntro();
    }

    void Update()
    {
        bool running = State == GameState.Investigation || State == GameState.Interrogation;

        if (State == GameState.Intro && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            StartInvestigation();

        if (running || State == GameState.Accusation)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (NotebookUI.Instance != null && NotebookUI.Instance.IsOpen) NotebookUI.Instance.Toggle();
                else TogglePause();
            }
        }

        if (running && !Paused)
        {
            GameClock.elapsedMinutes += Time.deltaTime / realSecondsPerGameMinute;
            if (MinutesLeft <= 0f)
                EndGame(EndingType.CaseCollapses, "Time ran out at " + GameClock.Now() + ". The case was handed to the day shift, unsolved.");
        }

        UpdateHud();
    }

    // ---------------- states ----------------
    public void SetState(GameState s)
    {
        if (State == GameState.Ending) return;
        State = s;
    }

    void ShowIntro()
    {
        State = GameState.Intro;
        introPanel.SetActive(true);
        Freeze(true);
    }

    public void StartInvestigation()
    {
        introPanel.SetActive(false);
        State = GameState.Investigation;
        Freeze(false);
        if (HUD.Instance != null)
            HUD.Instance.ShowMessage("Answer the intercom in the lobby, then find gloves before touching anything.", 6f);
    }

    // ---------------- pause ----------------
    public void TogglePause()
    {
        var pc = PlayerController.Instance;
        if (!Paused)
        {
            frozenBeforePause = pc != null && !pc.canMove;
            Paused = true;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
            Freeze(true);
        }
        else
        {
            Paused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            if (frozenBeforePause)
            {
                // a dialogue/terminal was open: keep player frozen, keep cursor free
                if (pc != null) { pc.canMove = false; pc.canLook = false; pc.SetCursorLocked(false); }
            }
            else Freeze(false);
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------- strikes / ending / score ----------------
    public void AddStrike(string reason)
    {
        if (State == GameState.Ending) return;
        Strikes++;
        if (HUD.Instance != null)
            HUD.Instance.ShowMessage("<color=#FF7070>" + reason + "  Credibility " + (maxStrikes - Strikes) + "/" + maxStrikes + "</color>", 4f);
        if (Strikes >= maxStrikes)
            EndGame(EndingType.WrongMan, "Three wrong presentations. Your credibility is gone, and the Deputy Director's version of events wins: Marcus Doyle is arrested.");
    }

    public void EndGame(EndingType ending, string reason)
    {
        if (State == GameState.Ending) return;
        State = GameState.Ending;
        LastEnding = ending;
        Time.timeScale = 1f;
        Paused = false;
        pausePanel.SetActive(false);
        Freeze(true);

        if (OnGameEnded != null) OnGameEnded(ending, reason);
        else
        {
            string rank;
            int score = CalculateScore(out rank);
            fallbackEndText.text = "<size=64><b>" + EndingTitle(ending) + "</b></size>\n\n" + reason +
                                   "\n\nScore " + score + "   Rank " + rank;
            fallbackEndPanel.SetActive(true);
        }
    }

    public static string EndingTitle(EndingType e)
    {
        switch (e)
        {
            case EndingType.CaseClosed: return "CASE CLOSED";
            case EndingType.CaseCollapses: return "CASE COLLAPSES";
            default: return "WRONG MAN";
        }
    }

    // 100 + 1 per game-minute left - 10 per contaminated item - 10 per wrong presentation
    public int CalculateScore(out string rank)
    {
        int contaminated = EvidenceBag.Instance != null ? EvidenceBag.Instance.ContaminatedCount : 0;
        int score = 100 + Mathf.RoundToInt(MinutesLeft) - 10 * contaminated - 10 * Strikes;
        if (LastEnding != EndingType.CaseClosed) score -= 40;
        score = Mathf.Max(0, score);
        if (score >= 120) rank = "S";
        else if (score >= 100) rank = "A";
        else if (score >= 80) rank = "B";
        else rank = "C";
        return score;
    }

    // ---------------- helpers ----------------
    void Freeze(bool frozen)
    {
        if (PlayerController.Instance != null) PlayerController.Instance.Freeze(frozen);
        if (HUD.Instance != null) HUD.Instance.SetCrosshairVisible(!frozen);
    }

    void UpdateHud()
    {
        if (HUD.Instance == null) return;
        if (State == GameState.Intro) { HUD.Instance.timerLine = ""; return; }
        int left = Mathf.CeilToInt(MinutesLeft);
        string leftText = left <= 10 ? "<color=#FF7070>" + left + " min left</color>" : left + " min left";
        HUD.Instance.timerLine = "<b>" + GameClock.Now() + "</b>   " + leftText +
                                 "\nCredibility " + (maxStrikes - Strikes) + "/" + maxStrikes;
    }

    void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas("GameManager_Canvas", 30);

        // ---- intro ----
        var intro = UIFactory.CreatePanel(canvas.transform, "IntroPanel", new Color(0.02f, 0.03f, 0.05f, 0.97f));
        UIFactory.Stretch(intro.rectTransform, 0);
        introPanel = intro.gameObject;

        var title = UIFactory.CreateText(introPanel.transform, "Title", "THE DEAD HOUR", 96, TextAlignmentOptions.Center);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1600, 130));
        title.color = new Color(0.85f, 0.92f, 1f);

        var body = UIFactory.CreateText(introPanel.transform, "Body",
            "<b>Meridian Forensic Institute, 00:30.</b>\n" +
            "Director Dr. Idris Vale has been found dead in the cold room.\n" +
            "You are the on-call investigator. You have <b>45 minutes</b>.\n\n" +
            "- Put on gloves before touching evidence, or it is contaminated.\n" +
            "- Collect evidence, interrogate the four suspects in the Interrogation room.\n" +
            "- Prove WHO, HOW, WHEN and WHY on the evidence board.\n" +
            "- Three wrong presentations and the wrong man goes to prison.\n\n" +
            "<color=#9FB3C8>WASD move   Mouse look   Shift run   E interact   Tab notebook   F flashlight   Esc pause</color>",
            30, TextAlignmentOptions.Center);
        UIFactory.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1500, 560));

        var start = UIFactory.CreateButton(introPanel.transform, "START INVESTIGATION  (Enter)", 32, StartInvestigation);
        UIFactory.Place((RectTransform)start.transform, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(620, 80));
        introPanel.SetActive(false);

        // ---- pause ----
        var pause = UIFactory.CreatePanel(canvas.transform, "PausePanel", new Color(0f, 0f, 0f, 0.8f));
        UIFactory.Stretch(pause.rectTransform, 0);
        pausePanel = pause.gameObject;
        var pt = UIFactory.CreateText(pausePanel.transform, "PausedTitle", "PAUSED", 72, TextAlignmentOptions.Center);
        UIFactory.Place(pt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(800, 100));
        var b1 = UIFactory.CreateButton(pausePanel.transform, "Resume (Esc)", 30, TogglePause);
        UIFactory.Place((RectTransform)b1.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(420, 70));
        var b2 = UIFactory.CreateButton(pausePanel.transform, "Restart", 30, RestartGame);
        UIFactory.Place((RectTransform)b2.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(420, 70));
        var b3 = UIFactory.CreateButton(pausePanel.transform, "Quit", 30, QuitGame);
        UIFactory.Place((RectTransform)b3.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(420, 70));
        pausePanel.SetActive(false);

        // ---- fallback ending (used until EndingController exists) ----
        var end = UIFactory.CreatePanel(canvas.transform, "FallbackEndPanel", new Color(0.02f, 0.02f, 0.03f, 0.97f));
        UIFactory.Stretch(end.rectTransform, 0);
        fallbackEndPanel = end.gameObject;
        fallbackEndText = UIFactory.CreateText(fallbackEndPanel.transform, "EndText", "", 32, TextAlignmentOptions.Center);
        UIFactory.Place(fallbackEndText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1400, 600));
        var r = UIFactory.CreateButton(fallbackEndPanel.transform, "Play again", 30, RestartGame);
        UIFactory.Place((RectTransform)r.transform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(420, 70));
        fallbackEndPanel.SetActive(false);
    }
}
