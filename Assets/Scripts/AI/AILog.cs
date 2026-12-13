using System.Collections.Generic;
using UnityEngine;

// Log perubahan state musuh (contoh: "Skeleton #4  PATROL -> CHASE  (melihat Capy)").
// Dicatat selama AI Vision (V) menyala, hanya saat state berganti dan bukan setiap frame.
// Beberapa baris terakhir tampil di panel AI Director dan semuanya masuk ke Console Unity.
public static class AILog
{
    public const int Keep = 4;
    public static readonly List<string> Recent = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Recent.Clear();
    }

    public static void StateChange(string who, string from, string to, string reason)
    {
        float t = GameManager.I != null ? GameManager.I.Stats.time : Time.time;
        string line = string.Format("{0:0.0}s  {1}  {2} -> {3}{4}", t, who, from, to,
            string.IsNullOrEmpty(reason) ? "" : "  (" + reason + ")");
        Recent.Add(line);
        if (Recent.Count > Keep)
            Recent.RemoveAt(0);
        Debug.Log("[AI] " + line);
    }

    // "CHASE  (A* path)" -> "CHASE", "HOLD (token 1/2)" -> "HOLD", "BOIDS  5 neighbors" -> "BOIDS".
    public static string StateKey(string state)
    {
        if (string.IsNullOrEmpty(state))
            return "";
        int cut = state.Length;
        int a = state.IndexOf("  ", System.StringComparison.Ordinal);
        int b = state.IndexOf(" (", System.StringComparison.Ordinal);
        if (a >= 0) cut = Mathf.Min(cut, a);
        if (b >= 0) cut = Mathf.Min(cut, b);
        return state.Substring(0, cut).Trim();
    }
}
