using UnityEngine;
using TMPro;

// The Dead Hour - ending screen: title, what happened, the truth, score + rank. Put on "Systems".
public class EndingController : MonoBehaviour
{
    public static EndingController Instance;

    GameObject panel;
    TextMeshProUGUI titleText, bodyText, scoreText;

    void Awake()
    {
        Instance = this;
        BuildUI();
    }

    void OnEnable() { GameManager.OnGameEnded += Show; }
    void OnDisable() { GameManager.OnGameEnded -= Show; }

    void Show(EndingType ending, string reason)
    {
        var gm = GameManager.Instance;
        string rank = "C";
        int score = gm != null ? gm.CalculateScore(out rank) : 0;

        Color c = ending == EndingType.CaseClosed ? new Color(0.5f, 1f, 0.6f)
                : ending == EndingType.CaseCollapses ? new Color(1f, 0.8f, 0.4f)
                : new Color(1f, 0.4f, 0.4f);
        titleText.text = GameManager.EndingTitle(ending);
        titleText.color = c;

        string truth =
            "\n\n<b>What really happened</b>\n<size=21><color=#B8C4D0>" +
            "22:47  Marsh badges in (row later deleted from the cloud log).\n" +
            "22:48  As ADMIN-02 he re-activates Doyle's suspended card.\n" +
            "22:55  He meets Vale in Lab 2 about the case 0412 audit.\n" +
            "23:10  Vale is killed with an insulin injection.\n" +
            "23:12  Marsh leaves, then re-enters hooded with Doyle's card (CAM-03 clock reads 23:29).\n" +
            "23:40  The body is dragged to the cold room to confuse the time of death.\n" +
            "00:05  Frost finds Vale and calls Marsh, who 'arrives from home'.</color></size>";

        bodyText.text = reason + (ending == EndingType.CaseClosed ? truth : "");

        int contaminated = EvidenceBag.Instance != null ? EvidenceBag.Instance.ContaminatedCount : 0;
        int strikes = gm != null ? gm.Strikes : 0;
        int timeLeft = gm != null ? Mathf.RoundToInt(gm.MinutesLeft) : 0;
        scoreText.text = "Base 100   + time bonus " + timeLeft +
                         "   - contaminated " + contaminated + " x 10   - wrong presentations " + strikes + " x 10" +
                         (ending != EndingType.CaseClosed ? "   - 40 (case not closed)" : "") +
                         "\n<size=44><b>SCORE " + score + "    RANK " + rank + "</b></size>";
        panel.SetActive(true);
    }

    void BuildUI()
    {
        Canvas canvas = UIFactory.CreateCanvas("Ending_Canvas", 40);
        var bg = UIFactory.CreatePanel(canvas.transform, "EndingPanel", new Color(0.01f, 0.01f, 0.02f, 0.97f));
        UIFactory.Stretch(bg.rectTransform, 0);
        panel = bg.gameObject;

        titleText = UIFactory.CreateText(panel.transform, "Title", "", 96, TextAlignmentOptions.Center);
        UIFactory.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1600, 130));

        bodyText = UIFactory.CreateText(panel.transform, "Body", "", 28, TextAlignmentOptions.Top);
        UIFactory.Place(bodyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(1500, 520));

        scoreText = UIFactory.CreateText(panel.transform, "Score", "", 24, TextAlignmentOptions.Center);
        UIFactory.Place(scoreText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1700, 130));

        var again = UIFactory.CreateButton(panel.transform, "Play again", 28, () => { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); });
        UIFactory.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(-200, 50), new Vector2(340, 70));
        var quit = UIFactory.CreateButton(panel.transform, "Quit", 28, () => { if (GameManager.Instance != null) GameManager.Instance.QuitGame(); });
        UIFactory.Place((RectTransform)quit.transform, new Vector2(0.5f, 0f), new Vector2(200, 50), new Vector2(340, 70));
        panel.SetActive(false);
    }
}
