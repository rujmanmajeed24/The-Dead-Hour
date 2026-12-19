using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

// The Dead Hour - CCTV height ruler. Player clicks 4 points on the CCTV image:
// door top, door bottom, head top, feet.  height = (figure px / door px) x 2.10 m.
// Works only because the CCTV camera faces the door straight on (perpendicular),
// so the figure and the door frame are at the same depth and the same scale.
public class HeightMeasure : MonoBehaviour, IPointerClickHandler
{
    public float referenceMeters = 2.10f;
    public RectTransform imageRect;
    public TextMeshProUGUI info;
    public System.Action<float> OnMeasured;

    readonly List<Vector2> points = new List<Vector2>();
    readonly List<GameObject> markers = new List<GameObject>();
    bool active;

    static readonly string[] Steps =
    {
        "1/4  Click the TOP of the door frame opening",
        "2/4  Click the BOTTOM of the door opening (floor line)",
        "3/4  Click the TOP of the figure's head",
        "4/4  Click the figure's FEET"
    };

    public bool IsActive { get { return active; } }

    public void Begin()
    {
        Clear();
        active = true;
        if (info != null) info.text = Steps[0];
    }

    public void Clear()
    {
        foreach (var m in markers) if (m != null) Destroy(m);
        markers.Clear();
        points.Clear();
        active = false;
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (!active || imageRect == null) return;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(imageRect, e.position, e.pressEventCamera, out local)) return;

        points.Add(local);
        AddMarker(local, points.Count <= 2 ? new Color(0.3f, 0.9f, 1f) : new Color(1f, 0.3f, 0.3f));

        if (points.Count < 4)
        {
            if (info != null) info.text = Steps[points.Count];
            return;
        }

        active = false;
        float doorPx = Mathf.Abs(points[0].y - points[1].y);
        float figurePx = Mathf.Abs(points[2].y - points[3].y);
        if (doorPx < 5f)
        {
            if (info != null) info.text = "Door measurement too small. Press Measure height and try again.";
            return;
        }
        float h = figurePx / doorPx * referenceMeters;
        if (info != null)
            info.text = "Figure " + figurePx.ToString("0") + " px / door " + doorPx.ToString("0") + " px  x 2.10 m  =  <b>" + h.ToString("0.00") + " m</b>";
        if (OnMeasured != null) OnMeasured(h);
    }

    void AddMarker(Vector2 local, Color c)
    {
        var img = UIFactory.CreatePanel(imageRect, "Mark", c);
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = imageRect.pivot;   // local point is measured from the image pivot
        rt.anchorMax = imageRect.pivot;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(40, 4);   // thin horizontal tick
        rt.anchoredPosition = local;
        markers.Add(img.gameObject);
    }
}
