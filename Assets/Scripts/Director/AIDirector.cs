using System.Collections.Generic;
using System.IO;
using UnityEngine;

// AI DIRECTOR — Dynamic Difficulty Adjustment (materi Praktikum 11 + 15).
//
//   Player Performance  ->  Skill Score  ->  Rule DDA  ->  difficulty (0.75 .. 1.50)
//          |                                                    |
//   (PlayerPerformanceTracker)                 parameter PCG + Game AI + stat musuh
//
// Evaluasi tidak dilakukan tiap frame, tetapi tiap evaluation window (satu gelombang,
// maksimal evaluationInterval detik). Perubahan bertahap (step) dan dibatasi Clamp,
// supaya tidak terjadi lonjakan atau oscillation.
public class AIDirector : MonoBehaviour
{
    public static AIDirector I { get; private set; }

    public class Evaluation
    {
        public float time;
        public int room;
        public int wave;
        public float window;
        public float health, kill, damage, accuracy, skill;
        public float before, after;
        public string reason;
    }

    [Header("Difficulty (P11)")]
    [SerializeField] private float difficulty = 1f;
    [SerializeField] private float minDifficulty = 0.75f;
    [SerializeField] private float maxDifficulty = 1.5f;
    [SerializeField] private float adjustmentStep = 0.1f;
    // Turun lebih cepat daripada naik: pemain yang tertekan perlu bantuan segera (desain asimetris).
    [SerializeField] private float decreaseStep = 0.15f;

    [Header("Skill threshold (P11)")]
    [SerializeField] private float lowerThreshold = 0.35f;
    [SerializeField] private float upperThreshold = 0.75f;

    [Header("Adaptive rule P15: player low health")]
    [SerializeField] private float lowHealthThreshold = 0.30f;

    [Header("Rule tambahan EAS: tekanan damage")]
    // DamageScore di bawah nilai ini = pemain kehilangan >~30% HP dalam satu window.
    [SerializeField] private float damagePressureThreshold = 0.15f;

    [Header("Evaluation window")]
    [SerializeField] private float evaluationInterval = 25f;
    // Window lebih pendek dari ini tidak dievaluasi (datanya terlalu sedikit), tetapi dibawa ke gelombang berikutnya.
    [SerializeField] private float minimumWindow = 8f;
    // Evaluasi darurat (rule P15) jika HP turun di bawah threshold di tengah gelombang.
    [SerializeField] private float emergencyCooldown = 10f;
    private float lastEmergency = -100f;

    public readonly PlayerPerformanceTracker Tracker = new PlayerPerformanceTracker();
    public readonly List<Evaluation> History = new List<Evaluation>();

    public bool Adaptive { get; private set; } = true;
    public float Difficulty => Adaptive ? difficulty : 1f;
    public float MinDifficulty => minDifficulty;
    public float MaxDifficulty => maxDifficulty;
    public float LowerThreshold => lowerThreshold;
    public float UpperThreshold => upperThreshold;
    public string LastAdjustment { get; private set; } = "Stable";
    public string LastReason { get; private set; } = "belum ada evaluasi";
    public float LastSkill { get; private set; } = -1f;

    // Intensity 0..1 = posisi difficulty di antara batas bawah dan atas (konsep intensity P15).
    public float Intensity => Mathf.InverseLerp(minDifficulty, maxDifficulty, Difficulty);

    // ------------------------------------------------------------------ parameter keluaran
    // Stat musuh: health penuh, damage dan speed dilunakkan dengan Lerp (P11 bagian 33).
    public float EnemyHealthMultiplier => Difficulty;
    public float EnemyDamageMultiplier => Mathf.Lerp(1f, Difficulty, 0.5f);
    public float EnemySpeedMultiplier => Mathf.Lerp(1f, Difficulty, 0.25f);

    // Parameter Game AI: cooldown keputusan (serang/cast/hop/swoop) dan jangkauan persepsi.
    public float AICooldownMultiplier => 1f / Mathf.Lerp(1f, Difficulty, 0.6f);
    public float AIPerceptionMultiplier => Mathf.Lerp(1f, Difficulty, 0.4f);

    // Parameter PCG: budget gelombang, jumlah cover di ruangan berikutnya, jarak spawn.
    public float WaveBudgetMultiplier => Difficulty;
    public int CoverCount => Mathf.RoundToInt(Mathf.Lerp(9f, 3f, Intensity));
    public float MinSpawnDistance => Mathf.Lerp(7.5f, 4.5f, Intensity);

    // Bantuan recovery: peluang yuzu (heal) jatuh naik saat difficulty di bawah 1.
    public float HealDropMultiplier => Difficulty < 1f ? Mathf.Lerp(3f, 1f, Mathf.InverseLerp(minDifficulty, 1f, Difficulty)) : 1f;

    public static string LogPath => Path.Combine(Application.persistentDataPath, "dda_log.txt");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        I = null;
    }

    public static void Ensure()
    {
        if (I != null)
            return;
        GameObject go = new GameObject("AIDirector");
        I = go.AddComponent<AIDirector>();
    }

    private void Awake()
    {
        I = this;
        Adaptive = GameSettings.AdaptiveDifficulty;
        try
        {
            File.WriteAllText(LogPath, "=== AI Director log " + System.DateTime.Now + "  DDA " + (Adaptive ? "ON" : "OFF") +
                "  PCG " + (GameSettings.ProceduralRooms ? "ON" : "OFF") + "  seed " + RoomGenerator.RunSeed + "  mode " + GameSettings.DifficultyName + "\n");
        }
        catch (System.Exception) { }
    }

    public void SetAdaptive(bool on)
    {
        Adaptive = on;
        LastReason = on ? "DDA dinyalakan" : "DDA dimatikan (difficulty statis 1.00)";
    }

    // ------------------------------------------------------------------ laporan event (dipanggil gameplay)

    public static void ReportKill() { if (I != null) I.Tracker.OnKill(); }
    public static void ReportDamage(float amount) { if (I != null) I.Tracker.OnDamage(amount); }
    public static void ReportShot() { if (I != null) I.Tracker.OnShot(); }
    public static void ReportShotHit() { if (I != null) I.Tracker.OnShotHit(); }

    public static void ReportWaveSpawned(int count)
    {
        if (I == null)
            return;
        I.Tracker.BeginWindow();
        I.Tracker.OnSpawned(count);
    }

    // ------------------------------------------------------------------ evaluasi

    private void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsPlaying || !Tracker.WindowOpen)
            return;

        RoomController room = gm.CurrentRoom;
        int roomNo = room != null ? room.roomNumber : -1;
        int waveNo = room != null ? room.WaveIndex : -1;

        // Gelombang yang terlalu lama tetap dievaluasi tiap evaluationInterval detik.
        if (Tracker.WindowTime >= evaluationInterval)
        {
            Evaluate(roomNo, waveNo, true);
            return;
        }

        // Rule P15 "player low health": jangan menunggu gelombang selesai.
        if (Adaptive && Tracker.HealthScore < lowHealthThreshold && Tracker.WindowTime >= 4f && Time.time - lastEmergency >= emergencyCooldown)
        {
            lastEmergency = Time.time;
            Evaluate(roomNo, waveNo, true);
        }
    }

    // Dipanggil RoomController setiap gelombang habis.
    public void OnWaveCleared(RoomController room)
    {
        if (!Tracker.WindowOpen)
            return;
        if (Tracker.WindowTime < minimumWindow && !room.isBossRoom)
        {
            // Terlalu sedikit data: window lanjut ke gelombang berikutnya. Jika ini gelombang
            // terakhir, window dibuang supaya waktu berjalan di lorong tidak ikut terhitung.
            if (room.WaveIndex >= room.WaveCount - 1)
            {
                Tracker.CloseWindow();
                Log(string.Format("[t={0:0.0}] room {1} wave {2}: window {3:0.0}s terlalu pendek, tidak dievaluasi", GameManager.I != null ? GameManager.I.Stats.time : 0f, room.roomNumber, room.WaveIndex + 1, Tracker.WindowTime));
            }
            return;
        }
        Evaluate(room.roomNumber, room.WaveIndex, false);
    }

    private void Evaluate(int room, int wave, bool reopen)
    {
        Evaluation ev = new Evaluation();
        ev.time = GameManager.I != null ? GameManager.I.Stats.time : Time.time;
        ev.room = room;
        ev.wave = wave;
        ev.window = Tracker.WindowTime;
        ev.health = Tracker.HealthScore;
        ev.kill = Tracker.KillScore;
        ev.damage = Tracker.DamageScore;
        ev.accuracy = Tracker.AccuracyScore;
        ev.skill = Tracker.SkillScore;
        ev.before = difficulty;

        // Rule DDA (P11) + adaptive rule player low health (P15).
        if (ev.health < lowHealthThreshold)
        {
            difficulty -= decreaseStep;
            LastAdjustment = "Decreasing";
            ev.reason = "HP < 30% -> beri kesempatan recovery";
        }
        else if (ev.damage < damagePressureThreshold)
        {
            difficulty -= decreaseStep;
            LastAdjustment = "Decreasing";
            ev.reason = "damage besar dalam window -> kurangi tekanan";
        }
        else if (ev.skill > upperThreshold)
        {
            difficulty += adjustmentStep;
            LastAdjustment = "Increasing";
            ev.reason = "skill > " + upperThreshold.ToString("0.00") + " -> player dominan";
        }
        else if (ev.skill < lowerThreshold)
        {
            difficulty -= decreaseStep;
            LastAdjustment = "Decreasing";
            ev.reason = "skill < " + lowerThreshold.ToString("0.00") + " -> player kesulitan";
        }
        else
        {
            LastAdjustment = "Stable";
            ev.reason = "skill seimbang -> tetap";
        }

        difficulty = Mathf.Clamp(difficulty, minDifficulty, maxDifficulty);
        if (!Adaptive)
        {
            // Mode statis: skill tetap diukur untuk perbandingan, tetapi difficulty tidak berubah.
            difficulty = 1f;
            LastAdjustment = "Static";
            ev.reason += "  (DDA OFF, tidak diterapkan)";
        }
        ev.after = difficulty;
        LastSkill = ev.skill;
        LastReason = ev.reason;
        History.Add(ev);

        string line = string.Format("[t={0:0.0}] room {1} wave {2} window {3:0.0}s | H {4:0.00} K {5:0.00} D {6:0.00} A {7:0.00} | skill {8:0.00} | diff {9:0.00} -> {10:0.00} | {11} | kills {12} dmg {13:0} shots {14}/{15}",
            ev.time, room, wave + 1, ev.window, ev.health, ev.kill, ev.damage, ev.accuracy, ev.skill, ev.before, ev.after, ev.reason,
            Tracker.Kills, Tracker.DamageTaken, Tracker.Hits, Tracker.Shots);
        Debug.Log("[AIDirector] " + line);
        try { File.AppendAllText(LogPath, line + "\n"); } catch (System.Exception) { }

        Tracker.CloseWindow();
        if (reopen)
            Tracker.BeginWindow();
        LastEvaluationTime = Time.unscaledTime;
    }

    // Untuk animasi badge di HUD saat difficulty berubah.
    public float LastEvaluationTime { get; private set; } = -100f;

    public static void Log(string line)
    {
        Debug.Log("[AIDirector] " + line);
        try { File.AppendAllText(LogPath, line + "\n"); } catch (System.Exception) { }
    }
}
