using System.Collections.Generic;
using UnityEngine;

// Sistem suara sederhana untuk persepsi pendengaran musuh.
// Serangan dan dash Capy memancarkan suara dengan radius tertentu; musuh yang punya
// Perception di dalam radius itu "mendengar" dan mencatat posisi sumber suara.
// Juga menyimpan kejadian terbaru (suara, shared alert) untuk digambar di AI Vision.
public static class Noise
{
    public struct NoiseEvent
    {
        public Vector3 position;
        public float radius;
        public float time;
    }

    public struct AlertLink
    {
        public Vector3 from;
        public EnemyBase to;
        public float time;
    }

    public const float AttackRadius = 7.5f;
    public const float DashRadius = 5f;

    public static readonly List<NoiseEvent> Recent = new List<NoiseEvent>();
    public static readonly List<AlertLink> Alerts = new List<AlertLink>();
    public static int EmittedCount { get; private set; }

    // Lama garis shared alert tampil di AI Debug Mode.
    public static float AlertLinkSeconds = 1.2f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Recent.Clear();
        Alerts.Clear();
        EmittedCount = 0;
        AlertLinkSeconds = 1.2f;
    }

    public static void Emit(Vector3 position, float radius)
    {
        EmittedCount++;
        NoiseEvent n;
        n.position = position.Flat();
        n.radius = radius;
        n.time = Time.time;
        Recent.Add(n);
        Trim();

        List<EnemyBase> list = EnemyBase.Active;
        for (int i = 0; i < list.Count; i++)
        {
            EnemyBase e = list[i];
            if (e == null || !e.IsAlive || e.Perception == null)
                continue;
            float r = radius * e.Perception.hearingMultiplier;
            if (CapyMath.FlatDistanceSq(e.transform.position, position) <= r * r)
                e.HearNoise(position);
        }
    }

    public static void RecordAlert(Vector3 from, EnemyBase to)
    {
        AlertLink l;
        l.from = from;
        l.to = to;
        l.time = Time.time;
        Alerts.Add(l);
        Trim();
    }

    private static void Trim()
    {
        float now = Time.time;
        Recent.RemoveAll(n => now - n.time > 1f);
        Alerts.RemoveAll(a => now - a.time > AlertLinkSeconds || a.to == null);
    }

    public static void DrawDebug()
    {
        Trim();
        float now = Time.time;
        for (int i = 0; i < Recent.Count; i++)
        {
            NoiseEvent n = Recent[i];
            float k = Mathf.Clamp01((now - n.time) / 0.6f);
            AIDebugDraw.Circle(n.position + Vector3.up * 0.08f, Mathf.Lerp(0.5f, n.radius, k), new Color(1f, 1f, 0.5f, 0.6f * (1f - k)), 0.07f, 48);
        }
        for (int i = 0; i < Alerts.Count; i++)
        {
            AlertLink a = Alerts[i];
            if (a.to == null)
                continue;
            float k = Mathf.Clamp01((now - a.time) / AlertLinkSeconds);
            AIDebugDraw.Line(a.from + Vector3.up * 0.15f, a.to.transform.position + Vector3.up * 0.15f, new Color(1f, 0.35f, 0.3f, 0.9f * (1f - k)), 0.1f);
        }
    }
}
