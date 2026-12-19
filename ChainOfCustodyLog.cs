using System.Collections.Generic;
using System.Text;
using UnityEngine;

// The Dead Hour - in-game clock (starts 00:30). GameManager advances elapsedMinutes.
public static class GameClock
{
    public static float elapsedMinutes;
    public const int StartHour = 0;
    public const int StartMinute = 30;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { elapsedMinutes = 0f; }

    public static string Now()
    {
        int total = StartHour * 60 + StartMinute + Mathf.FloorToInt(elapsedMinutes);
        return string.Format("{0:00}:{1:00}", (total / 60) % 24, total % 60);
    }
}

// The Dead Hour - who handled which evidence, when, and how. Put on "Systems".
public class ChainOfCustodyLog : MonoBehaviour
{
    public struct Entry
    {
        public string time, id, action, note;
    }

    public static ChainOfCustodyLog Instance;
    public readonly List<Entry> entries = new List<Entry>();

    void Awake() { Instance = this; }

    public void Log(string id, string action, string note)
    {
        var e = new Entry { time = GameClock.Now(), id = id, action = action, note = note };
        entries.Add(e);
        Debug.Log("[Custody] " + e.time + " " + id + " " + action + " - " + note);
    }

    public string AsText(int maxLines)
    {
        var sb = new StringBuilder();
        int start = Mathf.Max(0, entries.Count - maxLines);
        for (int i = start; i < entries.Count; i++)
        {
            var e = entries[i];
            bool bad = e.note != null && e.note.Contains("CONTAMINATED");
            sb.Append(e.time).Append("  ").Append(e.id).Append("  ").Append(e.action);
            sb.Append(bad ? "  <color=#FF6060>" : "  <color=#9FB3C8>").Append(e.note).Append("</color>\n");
        }
        if (entries.Count == 0) sb.Append("<color=#9FB3C8>(empty)</color>");
        return sb.ToString();
    }
}
