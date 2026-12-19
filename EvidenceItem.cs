using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The Dead Hour - one piece of evidence in the world. Press E to collect.
// EvidenceSetup adds these automatically to the right objects/markers.
public class EvidenceItem : MonoBehaviour, IInteractable
{
    public string evidenceId = "E01";
    public string actionVerb = "Collect";
    public bool hideOnCollect = false;
    public float triggerRadius = 0.2f;

    public static event System.Action<string> OnCollected;

    bool collected;

    void Awake()
    {
        if (GetComponent<Collider>() != null) return;
        if (GetComponent<MeshFilter>() != null)
        {
            gameObject.AddComponent<BoxCollider>();
        }
        else
        {
            // empty marker (Hot_*, Spot_*, Handle_*) -> small invisible trigger sphere
            var s = gameObject.AddComponent<SphereCollider>();
            s.isTrigger = true;
            Vector3 ls = transform.lossyScale;
            float maxScale = Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z))));
            s.radius = triggerRadius / maxScale;
        }
    }

    public string GetPrompt()
    {
        if (collected) return "";
        var d = EvidenceDatabase.Get(evidenceId);
        if (d == null) return "";
        string warn = (d.requiresGloves && !Gloves.On) ? "  <color=#FF7070>(no gloves!)</color>" : "";
        return actionVerb + ": " + d.displayName + warn;
    }

    public void Interact()
    {
        if (collected) return;
        var d = EvidenceDatabase.Get(evidenceId);
        if (d == null || EvidenceBag.Instance == null) return;

        bool contaminated = d.requiresGloves && !Gloves.On;
        if (!EvidenceBag.Instance.Add(evidenceId, contaminated, actionVerb)) return;

        collected = true;
        ScreenFlash.Play();

        if (HUD.Instance != null)
        {
            if (contaminated)
                HUD.Instance.ShowMessage("<color=#FF7070>" + d.id + " " + d.displayName + " is CONTAMINATED: you handled it without gloves.</color>", 5f);
            else
                HUD.Instance.ShowMessage(d.id + " " + d.displayName + " logged at " + GameClock.Now() + ".   (Tab = notebook)", 4f);
        }

        if (OnCollected != null) OnCollected(evidenceId);
        if (hideOnCollect) gameObject.SetActive(false);
    }
}

// White camera-flash overlay used when evidence is photographed/collected.
public static class ScreenFlash
{
    static Image img;

    public static void Play()
    {
        if (HUD.Instance == null) return;
        if (img == null)
        {
            img = UIFactory.CreatePanel(HUD.Instance.canvas.transform, "Flash", new Color(1f, 1f, 1f, 0f));
            UIFactory.Stretch(img.rectTransform, 0);
            img.raycastTarget = false;
        }
        HUD.Instance.StartCoroutine(Fade());
    }

    static IEnumerator Fade()
    {
        float t = 0f, dur = 0.35f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            img.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0f, t / dur));
            yield return null;
        }
        img.color = new Color(1f, 1f, 1f, 0f);
    }
}
