using System.Collections.Generic;
using UnityEngine;

// The Dead Hour - interrogation data.
// DialogueNode is a ScriptableObject: one claim a suspect makes, which evidence breaks it,
// what they say when it breaks, and the next node. Nodes are built in code by DialogueDatabase.
[CreateAssetMenu(menuName = "DeadHour/Dialogue Node")]
public class DialogueNode : ScriptableObject
{
    public string speaker;
    [TextArea(2, 5)] public string text;              // the claim / lie
    public string[] requiredEvidenceIds;              // any one of these breaks the claim
    public string alsoRequiredId;                     // must ALSO be valid in the notebook (e.g. E14 with E13)
    [TextArea(2, 5)] public string missingAlsoText;   // said when alsoRequiredId is missing (no strike)
    [TextArea(2, 6)] public string successText;       // said when the claim breaks
    public bool strikeOnWrong = true;
    public DialogueNode nextNode;
    public string givesEvidenceId;                    // e.g. Frost hands over E17
}

public class SuspectProfile
{
    public string id, displayName, role;
    public float height;
    public Color color;
    public string intro, finalText;
    public DialogueNode first;
}

public static class DialogueDatabase
{
    static Dictionary<string, SuspectProfile> suspects;
    public static readonly string[] Order = { "HART", "DOYLE", "FROST", "MARSH" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { suspects = null; }

    public static SuspectProfile Get(string id)
    {
        if (suspects == null) Build();
        SuspectProfile s;
        suspects.TryGetValue(id, out s);
        return s;
    }

    static DialogueNode N(string speaker, string claim, string[] ids, string success)
    {
        var n = ScriptableObject.CreateInstance<DialogueNode>();
        n.speaker = speaker;
        n.text = claim;
        n.requiredEvidenceIds = ids;
        n.successText = success;
        return n;
    }

    static DialogueNode Chain(params DialogueNode[] nodes)
    {
        for (int i = 0; i < nodes.Length - 1; i++) nodes[i].nextNode = nodes[i + 1];
        return nodes[0];
    }

    static void Add(string id, string name, string role, float h, Color c, string intro, string final, DialogueNode first)
    {
        suspects[id] = new SuspectProfile { id = id, displayName = name, role = role, height = h, color = c, intro = intro, finalText = final, first = first };
    }

    static void Build()
    {
        suspects = new Dictionary<string, SuspectProfile>();

        // ---------------- HART (red herring) ----------------
        string s = "Dr. Selene Hart";
        Add("HART", s, "Toxicologist, 1.62 m", 1.62f, new Color(0.55f, 0.15f, 0.2f),
            "Selene Hart, toxicology. I left at half past ten, like I told the Deputy Director. I wasn't even here.",
            "I've told you everything. I hid things to protect my job. I did not kill him.",
            Chain(
                N(s, "I badged out at 22:30. Check the system if you like.", new[] { "E10" },
                  "...Fine. I badged out at 23:05. I stayed in Lab 2 re-running samples I wasn't supposed to touch. I lied because it looks bad."),
                N(s, "Nothing is missing from my fridge. I count those vials every night.", new[] { "E07" },
                  "Six. There should be seven. I noticed around eleven and said nothing, because the fridge is my responsibility. But I did not take it."),
                N(s, "Vale and I argued about work, that's all. Ordinary lab politics.", new[] { "E15" },
                  "Case 0412. Vale found out the Harlow trial results were faked, on Marsh's orders, and I signed them off. I was scared for my job, not angry enough to kill. Ask Marsh where he was at eleven.")
            ));

        // ---------------- DOYLE (framed) ----------------
        s = "Marcus Doyle";
        Add("DOYLE", s, "Lab technician, 1.68 m", 1.68f, new Color(0.25f, 0.35f, 0.5f),
            "Marcus Doyle. I've been suspended since the 3rd. I was home all night, ask my wife.",
            "Someone set me up. Find out who.",
            Chain(
                N(s, "My card doesn't even work. I couldn't have got in.", new[] { "E10", "E14" },
                  "My card... at the back door at 23:12? That's impossible. It's been dead for a week!"),
                N(s, "Then someone switched it back on. I don't have that kind of access.", new[] { "E12" },
                  "ADMIN-02? That's not IT, that's management. Someone woke my card up an hour before and used it to frame me."),
                N(s, "Look at the camera. Whoever that is, it isn't me.", new[] { "E13" },
                  "One eighty-five? I'm one sixty-eight in my boots. Someone tall wanted you to think it was me.")
            ));

        // ---------------- FROST (innocent liar) ----------------
        s = "Nadia Frost";
        var f3 = N(s, "I didn't see anything. I didn't hear anything.", new[] { "E14", "E10" },
                   "Just after eleven I heard the back door. Someone came in with a hood up. Tall. I stayed in the archive until midnight. Here, take this. It's everything Dr. Vale had.");
        f3.givesEvidenceId = "E17";
        Add("FROST", s, "Junior pathologist, 1.60 m", 1.60f, new Color(0.3f, 0.5f, 0.45f),
            "Nadia Frost, pathology. I came in at midnight for my shift and found him. That's all.",
            "Please. Find who did this to him.",
            Chain(
                N(s, "I only got here at midnight.", new[] { "E16" },
                  "...That's my lanyard. I was here all evening. I was hiding in the archive. I was scared."),
                N(s, "Hiding from what? Nothing. I was just filing.", new[] { "E15" },
                  "Dr. Vale asked me to help with the 0412 audit. Copying files, quietly. He said someone senior wouldn't like it."),
                f3
            ));

        // ---------------- MARSH (killer) ----------------
        s = "Julian Marsh";
        var m2 = N(s, "Doyle came in the back door at 23:29. It's on camera. Case closed, surely.", new[] { "E13" },
                   "Corrected to 23:12... and one eighty-five. Plenty of people are tall, investigator.");
        m2.alsoRequiredId = "E14";
        m2.missingAlsoText = "The stamp says 23:29, and Doyle's card was used. Don't waste my time. (Hint: check the camera clock first.)";
        Add("MARSH", s, "Deputy Director, 1.85 m", 1.85f, new Color(0.18f, 0.18f, 0.2f),
            "Julian Marsh. I drove in from home the moment Nadia called, at 00:05. Terrible business. I've been helping you over the intercom, haven't I?",
            "He was going to send that audit to the board in the morning. Twenty years of my work. I only went to talk to him... I want a lawyer.",
            Chain(
                N(s, "I arrived at 00:05. The badge system will show you.", new[] { "E11" },
                  "The local controller? That old buffer glitches. ...Fine. I stopped by earlier to drop off papers. It hardly matters."),
                m2,
                N(s, "I never went near the cold room tonight.", new[] { "E09" },
                  "My print. On the inside handle. ...")
            ));
    }
}
