using UnityEngine;
using TMPro;

// The Dead Hour - glowing name signs above every door (corridor side), made from code.
// Uses Shamin's P_DoorFrame_* objects. Put on "Systems".
public class RoomSigns : MonoBehaviour
{
    public float signHeight = 2.45f;     // door opening is 2.10 m
    public float fontSize = 2.2f;
    public float plateWidthPerLetter = 0.12f;   // black box width per letter (smaller = narrower)
    public float plateHeight = 0.32f;           // black box height
    public float platePadding = 0.3f;           // extra width left + right

    void Start()
    {
        Transform start = PlayerController.FindByPrefix("PlayerStart");
        Transform back = PlayerController.FindByPrefix("P_DoorFrame_Back");
        if (start == null || back == null) { Debug.LogWarning("RoomSigns: PlayerStart or P_DoorFrame_Back missing"); return; }

        // corridor centre line runs from the lobby (PlayerStart) to the back door
        Vector3 a = start.position; a.y = 0f;
        Vector3 b = back.position; b.y = 0f;
        Vector3 axis = (b - a).normalized;

        Make("P_DoorFrame_Lab2", "LAB 2", new Color(0.85f, 0.95f, 1f), a, axis);
        Make("P_DoorFrame_Cold", "COLD ROOM", new Color(0.55f, 0.85f, 1f), a, axis);
        Make("P_DoorFrame_Security", "SECURITY", new Color(0.85f, 0.95f, 1f), a, axis);
        Make("P_DoorFrame_Interrog", "INTERROGATION", new Color(0.85f, 0.95f, 1f), a, axis);
        Make("P_DoorFrame_Back", "EXIT  /  CAM-03", new Color(1f, 0.35f, 0.3f), a, axis);
    }

    void Make(string frameName, string label, Color color, Vector3 axisStart, Vector3 axis)
    {
        Transform frame = PlayerController.FindByPrefix(frameName);
        if (frame == null) { Debug.LogWarning("RoomSigns: " + frameName + " not found"); return; }

        // direction from the door towards the corridor centre line
        Vector3 d = frame.position; d.y = 0f;
        Vector3 closest = axisStart + axis * Vector3.Dot(d - axisStart, axis);
        Vector3 toCorridor = closest - d;
        if (toCorridor.sqrMagnitude < 0.01f) toCorridor = -axis;   // the back door sits on the axis itself
        toCorridor.Normalize();

        Vector3 basePos = frame.position + Vector3.up * signHeight + toCorridor * 0.12f;
        Quaternion facing = Quaternion.LookRotation(-toCorridor, Vector3.up);   // readable from the corridor

        // dark backing plate
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plate.name = "Sign_" + label + "_Plate";
        Destroy(plate.GetComponent<Collider>());
        plate.transform.position = basePos;
        plate.transform.rotation = facing;
        plate.transform.localScale = new Vector3(plateWidthPerLetter * label.Length + platePadding, plateHeight, 0.03f);
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader != null)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", new Color(0.05f, 0.06f, 0.08f));
            plate.GetComponent<Renderer>().material = m;
        }

        // text (TextMeshPro 3D is unlit, so it reads clearly in the dark)
        var go = new GameObject("Sign_" + label);
        go.transform.position = basePos + toCorridor * 0.02f;
        go.transform.rotation = facing;
        var t = go.AddComponent<TextMeshPro>();
        t.text = label;
        t.fontSize = fontSize;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.rectTransform.sizeDelta = new Vector2(3f, 0.4f);
    }
}
