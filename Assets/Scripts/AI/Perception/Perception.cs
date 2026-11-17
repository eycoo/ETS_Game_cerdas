using UnityEngine;

public enum Awareness
{
    Unaware,
    Suspicious,
    Searching,
    Alert
}

// PERCEPTION + MEMORY untuk musuh darat.
//  - Penglihatan: jarak pandang + sudut pandang (vision cone) + garis pandang (SphereCast).
//    Di dalam closeSense Capy selalu ketahuan, dari arah mana pun (merasakan kehadiran).
//  - Pendengaran: Noise.Emit dari serangan dan dash Capy.
//  - Memori: posisi terakhir Capy (last known position) diingat selama memoryDuration detik
//    sejak rangsangan terakhir. Setelah itu musuh lupa dan kembali Unaware.
//
// Unaware -> (suara) Suspicious -> (melihat) Alert -> (hilang dari pandangan) Searching -> (lupa) Unaware
public class Perception
{
    public float viewDistance = 9f;
    public float viewAngle = 120f;
    public float closeSense = 2f;
    public float memoryDuration = 5f;
    public float hearingMultiplier = 1f;

    public Awareness State { get; private set; } = Awareness.Unaware;
    public bool CanSee { get; private set; }
    public bool HasMemory => State != Awareness.Unaware;
    public Vector3 LastKnownPosition { get; private set; }
    public float LastStimulusTime { get; private set; } = -100f;
    public string Stimulus { get; private set; } = "";
    public bool JustSpotted { get; private set; }
    public float MemoryLeft => HasMemory ? Mathf.Max(0f, memoryDuration - (Time.time - LastStimulusTime)) : 0f;

    public void Tick(Vector3 eye, Vector3 forward, Vector3 target)
    {
        JustSpotted = false;
        CanSee = Sees(eye, forward, target);

        if (CanSee)
        {
            if (State != Awareness.Alert)
                JustSpotted = true;
            State = Awareness.Alert;
            Remember(target, "SIGHT");
            return;
        }

        if (State == Awareness.Alert)
            State = Awareness.Searching;

        if (State != Awareness.Unaware && Time.time - LastStimulusTime > memoryDuration)
        {
            State = Awareness.Unaware;
            Stimulus = "";
        }
    }

    public bool Sees(Vector3 eye, Vector3 forward, Vector3 target)
    {
        Vector3 to = (target - eye).Flat();
        float dist = to.magnitude;
        if (dist > viewDistance)
            return false;
        if (dist > closeSense && viewAngle < 360f && Vector3.Angle(forward.Flat(), to) > viewAngle * 0.5f)
            return false;
        return CapyMath.HasLineOfSight(eye, target, 0.25f);
    }

    // Suara hanya memberi posisi sumber suara, bukan posisi Capy yang sebenarnya.
    public void Hear(Vector3 source)
    {
        if (State == Awareness.Alert)
            return;
        if (State == Awareness.Unaware)
            State = Awareness.Suspicious;
        Remember(source, "NOISE");
    }

    // Shared alert: teman yang melihat Capy memberi tahu posisinya.
    public void ReceiveAlert(Vector3 position)
    {
        if (State == Awareness.Alert)
            return;
        State = Awareness.Searching;
        Remember(position, "ALLY ALERT");
    }

    // Terkena serangan: musuh tahu arah datangnya serangan.
    public void OnDamaged(Vector3 attackerPosition)
    {
        if (State == Awareness.Alert)
            return;
        State = Awareness.Searching;
        Remember(attackerPosition, "HIT");
    }

    public void Forget()
    {
        State = Awareness.Unaware;
        CanSee = false;
        Stimulus = "";
        LastStimulusTime = -100f;
    }

    private void Remember(Vector3 position, string why)
    {
        LastKnownPosition = position.Flat();
        LastStimulusTime = Time.time;
        Stimulus = why;
    }

    public string Describe()
    {
        switch (State)
        {
            case Awareness.Alert:
                return "ALERT  sees Capy";
            case Awareness.Searching:
                return "SEARCHING  " + Stimulus + "  mem " + MemoryLeft.ToString("0.0") + "s";
            case Awareness.Suspicious:
                return "SUSPICIOUS  " + Stimulus + "  mem " + MemoryLeft.ToString("0.0") + "s";
            default:
                return "UNAWARE";
        }
    }

    public Color StateColor
    {
        get
        {
            switch (State)
            {
                case Awareness.Alert: return new Color(1f, 0.3f, 0.25f);
                case Awareness.Searching: return new Color(1f, 0.6f, 0.2f);
                case Awareness.Suspicious: return new Color(1f, 0.9f, 0.3f);
                default: return new Color(0.85f, 0.85f, 0.85f);
            }
        }
    }
}
