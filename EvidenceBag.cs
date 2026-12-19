using System.Collections.Generic;
using UnityEngine;

// The Dead Hour - everything the player has collected. Physical items use the 8 bag slots;
// observations (photos/readings) and digital records go in the notebook only. Put on "Systems".
public class EvidenceBag : MonoBehaviour
{
    public static EvidenceBag Instance;
    public int physicalSlots = 8;

    public readonly List<EvidenceData> collected = new List<EvidenceData>();
    public event System.Action OnChanged;

    void Awake() { Instance = this; }

    public bool Has(string id)
    {
        foreach (var d in collected) if (d.id == id) return true;
        return false;
    }

    // collected AND not contaminated = usable in interrogation / on the board
    public bool IsValid(string id)
    {
        foreach (var d in collected) if (d.id == id) return !d.contaminated;
        return false;
    }

    public int PhysicalCount
    {
        get { int n = 0; foreach (var d in collected) if (d.kind == EvidenceKind.Physical) n++; return n; }
    }

    public int ContaminatedCount
    {
        get { int n = 0; foreach (var d in collected) if (d.contaminated) n++; return n; }
    }

    public bool Add(string id, bool contaminated, string action)
    {
        var d = EvidenceDatabase.Get(id);
        if (d == null || Has(id)) return false;

        if (d.kind == EvidenceKind.Physical && PhysicalCount >= physicalSlots)
        {
            if (HUD.Instance != null) HUD.Instance.ShowMessage("Evidence bag full (" + physicalSlots + "/" + physicalSlots + ").");
            return false;
        }

        d.contaminated = contaminated;
        collected.Add(d);

        string note;
        if (contaminated) note = "CONTAMINATED (handled without gloves)";
        else if (d.kind == EvidenceKind.Digital) note = "record copied";
        else if (d.kind == EvidenceKind.Observation) note = "photographed, gloves on";
        else note = "bagged + sealed, gloves on";

        if (ChainOfCustodyLog.Instance != null) ChainOfCustodyLog.Instance.Log(id, action, note);
        if (OnChanged != null) OnChanged();
        return true;
    }
}
