using System.Collections;
using UnityEngine;

// The Dead Hour - finds Shamin's named objects/markers and attaches EvidenceItem to each.
// Put on "Systems". No manual wiring needed.
public class EvidenceSetup : MonoBehaviour
{
    public float toxResultDelaySeconds = 20f;   // E04 sample -> E05 result

    void Start()
    {
        Transform coldBody = PlayerController.FindByPrefix("P_Body_ColdRoom");
        Wire(coldBody, "Hot_ThighPuncture", "E01", "Photograph", false, 0.15f);
        Wire(coldBody, "Hot_Heels", "E02", "Photograph", false, 0.2f);
        Wire(coldBody, "Hot_CoreTemp", "E03", "Take reading", false, 0.15f);
        Wire(coldBody, "Hot_Eyes", "E04", "Collect sample", false, 0.12f);

        // the vial is tiny and inside the bin, so the whole bin is the interactable; vial hides on pickup
        Wire(null, "P_BiohazardBin", "E06", "Search biohazard bin", false, 0.3f);
        Wire(PlayerController.FindByPrefix("P_LabFridge"), "Spot_FridgeScreen", "E07", "Check", false, 0.25f);
        Wire(PlayerController.FindByPrefix("P_DoorLeaf_Cold"), "Handle_Back", "E09", "Lift print", false, 0.12f);
        Wire(null, "P_Lanyard_Frost", "E16", "Bag", true, 0.15f);

        CreateAuditDraft();

        EvidenceItem.OnCollected += HandleCollected;
    }

    void OnDestroy() { EvidenceItem.OnCollected -= HandleCollected; }

    void Wire(Transform root, string prefix, string id, string verb, bool hide, float radius)
    {
        Transform t = root != null ? FindChild(root, prefix) : PlayerController.FindByPrefix(prefix);
        if (t == null)
        {
            Debug.LogWarning("EvidenceSetup: could not find " + prefix + " for " + id);
            return;
        }
        var item = t.gameObject.GetComponent<EvidenceItem>();
        if (item == null)
        {
            item = t.gameObject.AddComponent<EvidenceItem>();   // Awake runs now with default radius
        }
        item.evidenceId = id;
        item.actionVerb = verb;
        item.hideOnCollect = hide;
        var sphere = t.GetComponent<SphereCollider>();
        if (sphere != null && sphere.isTrigger)
        {
            Vector3 ls = t.lossyScale;
            float maxScale = Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z))));
            sphere.radius = radius / maxScale;
        }
    }

    // E15: a sheet of paper on the Lab 2 tox bench, placed next to the sample tray
    void CreateAuditDraft()
    {
        Transform bench = PlayerController.FindByPrefix("P_ToxBench");
        if (bench == null) { Debug.LogWarning("EvidenceSetup: P_ToxBench not found (E15)"); return; }
        Transform tray = FindChild(bench, "Spot_SampleTray");
        Transform centri = FindChild(bench, "Spot_Centrifuge");

        Vector3 pos;
        if (tray != null && centri != null)
        {
            Vector3 along = tray.position - centri.position;
            along.y = 0f;
            pos = tray.position + along.normalized * 0.45f;
        }
        else pos = bench.position + Vector3.up * 0.9f;
        pos.y = bench.position.y + 0.902f;

        GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "E15_AuditDraft";
        paper.transform.position = pos;
        paper.transform.rotation = Quaternion.Euler(0f, bench.eulerAngles.y + 12f, 0f);
        paper.transform.localScale = new Vector3(0.21f, 0.004f, 0.297f);   // A4 sheet

        var item = paper.AddComponent<EvidenceItem>();
        item.evidenceId = "E15";
        item.actionVerb = "Take";
        item.hideOnCollect = true;
    }

    void HandleCollected(string id)
    {
        if (id == "E04") StartCoroutine(ToxResult());
        if (id == "E06")
        {
            Transform vial = PlayerController.FindByPrefix("P_InsulinVial_Bin");
            if (vial != null) vial.gameObject.SetActive(false);
        }
    }

    IEnumerator ToxResult()
    {
        yield return new WaitForSeconds(toxResultDelaySeconds);
        var sample = EvidenceDatabase.Get("E04");
        bool bad = sample != null && sample.contaminated;
        if (EvidenceBag.Instance != null && EvidenceBag.Instance.Add("E05", bad, "Tox bench result"))
        {
            if (HUD.Instance != null)
                HUD.Instance.ShowMessage(bad
                    ? "<color=#FF7070>Tox result E05 is back, but the sample was contaminated. Unreliable.</color>"
                    : "Tox bench: E05 result ready. Very low glucose, very high insulin, low C-peptide.", 6f);
        }
    }

    public static Transform FindChild(Transform root, string prefix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t != root && t.name.StartsWith(prefix)) return t;
        return null;
    }
}
