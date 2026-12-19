using System.Collections.Generic;
using UnityEngine;

// The Dead Hour - evidence definitions.
// EvidenceData is a ScriptableObject (data container asset). To save time, the 16 entries are
// created in code by EvidenceDatabase instead of 16 hand-made asset files. Same class, same fields.
public enum EvidenceKind { Physical, Observation, Digital }

[CreateAssetMenu(menuName = "DeadHour/Evidence Data")]
public class EvidenceData : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea(2, 5)] public string description;
    public EvidenceKind kind;
    public bool requiresGloves;
    public bool contaminated;          // set at runtime when picked up without gloves
    public string[] tags;              // WHO / HOW / WHEN / WHY
}

public static class EvidenceDatabase
{
    static Dictionary<string, EvidenceData> db;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { db = null; }

    public static Dictionary<string, EvidenceData> All
    {
        get { if (db == null) Build(); return db; }
    }

    public static EvidenceData Get(string id)
    {
        if (db == null) Build();
        if (id != null && db.TryGetValue(id, out var d)) return d;
        Debug.LogWarning("EvidenceDatabase: unknown id " + id);
        return null;
    }

    static void Add(string id, string name, EvidenceKind kind, bool gloves, string desc, params string[] tags)
    {
        var d = ScriptableObject.CreateInstance<EvidenceData>();
        d.name = id;
        d.id = id;
        d.displayName = name;
        d.kind = kind;
        d.requiresGloves = gloves;
        d.description = desc;
        d.tags = tags;
        d.contaminated = false;
        db[id] = d;
    }

    static void Build()
    {
        db = new Dictionary<string, EvidenceData>();
        var P = EvidenceKind.Physical; var O = EvidenceKind.Observation; var D = EvidenceKind.Digital;

        Add("E01", "Thigh puncture mark", O, true,
            "A tiny, fresh needle puncture on the outer right thigh. Vale was not diabetic.", "HOW");
        Add("E02", "Heel drag marks", O, true,
            "Scuffs on both heels: the body was dragged AFTER death. He did not die in the cold room.", "WHEN", "HOW");
        Add("E03", "Core temperature (auto estimate)", O, true,
            "Tablet estimate: death at about 20:50. Careful: the cold room cools a body much faster, so this estimate is unreliable.", "WHEN", "TRAP");
        Add("E04", "Vitreous sample", P, true,
            "Eye-fluid sample, run on the tox bench. The result comes back as E05.", "HOW");
        Add("E05", "Tox result", D, false,
            "Vitreous glucose very low, insulin very high, C-peptide low: the insulin came from outside the body. It was injected.", "HOW");
        Add("E06", "Empty insulin vial", P, true,
            "Empty insulin vial hidden in the Lab 2 biohazard bin.", "HOW");
        Add("E07", "Fridge inventory mismatch", O, false,
            "Fridge screen counts 6 insulin vials, the paper logbook says 7. One vial was taken.", "HOW");
        Add("E09", "Print on cold-room inside handle", P, true,
            "Latent print lifted from the INSIDE handle of the cold-room door. Lab match card: Julian Marsh, right thumb.", "WHO");
        Add("E10", "Cloud badge log", D, false,
            "Cloud access log: Hart OUT 23:05 (not 22:30 as she says). Doyle card DOYLE-0471 IN at the back door 23:12. Marsh appears only at 00:05. Row #4471 is missing.", "WHO", "WHEN");
        Add("E11", "Local controller log", D, false,
            "Door controller's own memory: MARSH badge IN at 22:47. This row is missing from the cloud log: someone deleted it.", "WHO", "WHEN");
        Add("E12", "Admin console log", D, false,
            "22:48: account ADMIN-02 (Marsh) re-activated the disabled card DOYLE-0471.", "WHO");
        Add("E13", "CCTV frame CAM-03", D, false,
            "Hooded figure entering by the back door, stamped 23:29. Measure him against the 2.10 m door frame.", "WHO");
        Add("E14", "CAM-03 clock drift note", D, false,
            "CAM-03's clock runs 00:17:04 fast. Footage stamped 23:29 really happened at 23:12.", "WHEN");
        Add("E15", "Audit draft, case 0412", P, true,
            "Vale's unfinished audit: the Harlow trial results (case 0412) were falsified, on Deputy Director Marsh's orders.", "WHY");
        Add("E16", "Frost's lanyard", P, true,
            "Nadia Frost's lanyard, dropped near the archive shelf. She was in the building later than she claims.", "WHO");
        Add("E17", "Frost's USB copy", P, false,
            "Frost's USB stick: a copy of Vale's case 0412 audit files. She copied them for Vale.", "WHY");
    }
}
