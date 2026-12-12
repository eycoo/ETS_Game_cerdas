using System.Collections.Generic;
using System.IO;
using UnityEngine;

// AI DIRECTOR — Dynamic Difficulty Adjustment.
// Performa pemain diukur per evaluation window (1 wave, maksimal 25 detik), lalu digabung
// menjadi skill score (rumus P11):
//     Skill = 0.35*Health + 0.30*Kill + 0.20*Damage + 0.15*Accuracy
// Rule-based adjustment (urut prioritas):
//     HP < 30%                  -> D - 0.15   (juga dicek di tengah wave, P15 player low health)
//     DamageScore < 0.15        -> D - 0.15
//     ML P(struggle) > high     -> D - 0.15   (prediksi SkillModel, hanya jika model tersedia)
//     ML P(struggle) < low dan Skill > 0.6 -> D + 0.10
//     Skill > 0.75              -> D + 0.10
//     Skill < 0.35              -> D - 0.15
//     selain itu                -> tetap
// D di-clamp 0.75..1.50. Window < 8 detik tidak dievaluasi (data terlalu sedikit).
// Perbaikan dari uji AutoPilot (D naik terlalu cepat di Garden lalu pemain lemah kalah di Library):
//   - Kill score = "cost ancaman" yang dikalahkan per detik (cost dari PCG WaveComposer), bukan
//     jumlah musuh per detik. Wizard (cost 5) tidak lagi disamakan dengan slime kecil (cost 1).
//   - Kenaikan D butuh 2 window bagus berturut-turut (konfirmasi); penurunan langsung (asimetris).
//   - Plafon bertahap: D maksimal 1.0 + 0.1 x nomor ruangan (R1 1.10, R2 1.20, R3 1.30, R4 1.40),
//     supaya ruangan awal yang mudah tidak membuat D melonjak sebelum ruangan sulit (Library).
//   - D tidak naik selama HP pemain < 60% (HP adalah sumber daya yang terbawa antar-wave;
//     skill tinggi dengan HP menipis bukan tanda pemain dominan).
// D dipakai DifficultyParams (angka) dan TacticsDirector (perilaku/keputusan AI).
public class AIDirector : MonoBehaviour
{
    public static AIDirector I { get; private set; }

    public const float MinDifficulty = 0.75f;
    public const float MaxDifficulty = 1.5f;
    public const float MaxWindow = 25f;
    public const float MinWindow = 8f;
    public const float LowHealth = 0.3f;

    // Cost ancaman yang dikalahkan per detik yang dianggap "skor kill penuh" (kalibrasi dari uji
    // AutoPilot expert: wave Garden cost 7 selesai ~16 detik = 0.43/detik).
    public const float TargetThreatRate = 0.4f;
    // Jika cost wave tidak diketahui (window darurat), fallback kill per detik.
    public const float TargetKillRate = 0.35f;
    public const int ConfirmWindows = 2;
    public const float CeilingPerRoom = 0.1f;
    public const float RaiseMinHealth = 0.6f;
    // Damage sebesar fraksi MaxHP ini dalam satu window = DamageScore 0.
    public const float DamageBudget = 0.5f;

    // DDA on/off (F7 / menu). Disimpan di GameSettings (PlayerPrefs) supaya bertahan saat restart.
    public static bool DDAEnabled => GameSettings.AdaptiveDifficulty;

    public struct Evaluation
    {
        public float time;
        public float health, kill, damage, accuracy, skill, hpLost;
        // -1 = model ML tidak dipakai.
        public float pStruggle;
        public float before, after, duration;
        public string rule;
        public int room, wave;
    }

    public float Difficulty { get; private set; } = 1f;
    public int RunSeed { get; private set; }
    public bool WindowOpen { get; private set; }
    public float WindowElapsed => WindowOpen ? Time.time - windowStart : 0f;
    public Evaluation Last { get; private set; }
    public bool HasEvaluation { get; private set; }
    public float LastChangeTime { get; private set; } = -10f;
    // Baris log terbaru untuk HUD.
    public readonly List<string> History = new List<string>();
    // Semua evaluasi run ini (laporan otomatis + grafik).
    public readonly List<Evaluation> Evaluations = new List<Evaluation>();
    // Titik grafik difficulty: (waktu game, D).
    public readonly List<Vector2> Trace = new List<Vector2>();

    private float windowStart;
    private int killsAtStart;
    private int damageAtStart;
    private int shotsAtStart;
    private int hitsAtStart;
    private float hpAtStart;
    private bool lowHealthLatched;
    private int shots;
    private int hits;
    private int room;
    private int wave;
    private int windowThreat;
    private int windowEnemies;
    private int highStreak;
    private bool ended;
    private string logPath;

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
        go.AddComponent<DirectorHUD>();
    }

    private void Awake()
    {
        I = this;
        int fixedSeed = GameSettings.FixedSeed;
        RunSeed = fixedSeed != 0 ? fixedSeed : Random.Range(1, 99999);
        Trace.Add(new Vector2(0f, Difficulty));
        SkillModel.Load();
        DDADataset.BeginRun(RunSeed);
        logPath = Path.Combine(Application.persistentDataPath, "dda_log.txt");
        Log("==== RUN " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  seed " + RunSeed + "  DDA " + (DDAEnabled ? "ON" : "OFF")
            + "  PCG " + (GameSettings.ProceduralRooms ? "ON" : "OFF") + "  ML " + (SkillModel.Available ? "ON" : "-") + "  mode " + GameSettings.DifficultyName + " ====");
        Log("ML: " + SkillModel.Status);
    }

    private void OnDestroy()
    {
        if (I == this)
            I = null;
    }

    // ---------------------------------------------------------------- input dari game

    public static void NotifyShot()
    {
        if (I != null)
            I.shots++;
    }

    public static void NotifyHit()
    {
        if (I != null)
            I.hits++;
    }

    // threat = total cost musuh wave ini (PCG), enemies = jumlah musuh yang dimunculkan.
    public void BeginWindow(int roomNumber, int waveIndex, int threat, int enemies)
    {
        room = roomNumber;
        wave = waveIndex;
        windowThreat = threat;
        windowEnemies = enemies;
        OpenWindow();
    }

    public void EndWindow()
    {
        if (!WindowOpen)
            return;
        WindowOpen = false;
        if (Time.time - windowStart < MinWindow)
        {
            Log(string.Format("R{0} W{1}  window {2:0.0}s < {3}s, tidak dievaluasi", room, wave + 1, Time.time - windowStart, MinWindow));
            return;
        }
        Evaluate(false);
    }

    // Dipanggil GameManager saat run berakhir (dataset ML butuh tahu pemain mati atau menang).
    public void EndRun(bool victory)
    {
        if (ended)
            return;
        ended = true;
        if (WindowOpen && !victory)
        {
            // Window tempat pemain mati tetap dicatat sebagai data.
            Evaluate(false);
            WindowOpen = false;
        }
        DDADataset.WriteEnd(victory ? "VICTORY" : "DEATH", room);
        Log(victory ? "RUN SELESAI: menang" : "RUN SELESAI: pemain kalah");
    }

    public void ToggleDDA()
    {
        GameSettings.AdaptiveDifficulty = !GameSettings.AdaptiveDifficulty;
        if (!DDAEnabled)
            SetDifficulty(1f);
        Log("DDA " + (DDAEnabled ? "ON" : "OFF (difficulty terkunci 1.00)"));
    }

    public void ToggleML()
    {
        SkillModel.Enabled = !SkillModel.Enabled;
        Log("ML " + (SkillModel.Enabled ? "ON" : "OFF") + "  (" + SkillModel.Status + ")");
    }

    // Bantuan demo (F5/F6): geser D manual agar perpindahan Defensive/Balanced/Aggressive bisa
    // ditunjukkan langsung saat rekaman/presentasi tanpa mengubah evaluasi otomatis.
    public void NudgeDifficulty(float delta)
    {
        TacticStance beforeStance = TacticsDirector.Stance;
        float before = Difficulty;
        SetDifficulty(Difficulty + delta);
        float t = GameManager.I != null ? GameManager.I.Stats.time : Time.time;
        Trace.Add(new Vector2(t, Difficulty));
        Log(string.Format("[DEMO manual] D {0:0.00} -> {1:0.00} ({2})", before, Difficulty, TacticsDirector.Stance));
        if (TacticsDirector.Stance != beforeStance)
            Log("TAKTIK musuh: " + beforeStance + " -> " + TacticsDirector.Stance + "  (" + TacticsDirector.Describe() + ")");
    }

    // ---------------------------------------------------------------- loop

    private void Update()
    {
        GameManager gm = GameManager.I;
        if (!WindowOpen || gm == null || gm.Player == null)
            return;

        PlayerHealth hp = gm.Player.Health;
        float frac = hp.Max > 0f ? hp.Current / hp.Max : 1f;

        // Rule P15 (player low health) juga dicek di tengah wave supaya bantuan datang lebih cepat.
        if (!lowHealthLatched && !hp.IsDead && frac < LowHealth)
        {
            lowHealthLatched = true;
            Evaluate(true);
            OpenWindow();
            return;
        }
        if (lowHealthLatched && frac > 0.45f)
            lowHealthLatched = false;

        if (Time.time - windowStart >= MaxWindow)
        {
            Evaluate(false);
            OpenWindow();
        }
    }

    private void OpenWindow()
    {
        GameManager gm = GameManager.I;
        WindowOpen = true;
        windowStart = Time.time;
        killsAtStart = gm != null ? gm.Stats.kills : 0;
        damageAtStart = gm != null ? gm.Stats.damageTaken : 0;
        shotsAtStart = shots;
        hitsAtStart = hits;
        PlayerHealth hp = gm != null && gm.Player != null ? gm.Player.Health : null;
        hpAtStart = hp != null && hp.Max > 0f ? hp.Current / hp.Max : 1f;
    }

    // ---------------------------------------------------------------- inti DDA

    private void Evaluate(bool midWave)
    {
        GameManager gm = GameManager.I;
        if (gm == null || gm.Player == null)
            return;

        PlayerHealth hp = gm.Player.Health;
        float duration = Mathf.Max(0.01f, Time.time - windowStart);
        int kills = gm.Stats.kills - killsAtStart;
        int damage = gm.Stats.damageTaken - damageAtStart;
        int s = shots - shotsAtStart;
        int h = hits - hitsAtStart;

        Evaluation e = new Evaluation();
        e.time = gm.Stats.time;
        e.room = room;
        e.wave = wave;
        e.duration = duration;
        e.health = hp.Max > 0f ? Mathf.Clamp01(hp.Current / hp.Max) : 1f;
        if (windowThreat > 0 && windowEnemies > 0)
        {
            // Proporsi wave yang sudah dikalahkan x cost wave = ancaman yang dibersihkan.
            float cleared = windowThreat * Mathf.Clamp01(kills / (float)windowEnemies);
            e.kill = Mathf.Clamp01(cleared / duration / TargetThreatRate);
            // Jika window dibuka ulang di tengah wave, sisa ancaman saja yang dihitung berikutnya.
            windowThreat = Mathf.Max(0, windowThreat - Mathf.RoundToInt(cleared));
            windowEnemies = Mathf.Max(0, windowEnemies - kills);
        }
        else
        {
            e.kill = Mathf.Clamp01(kills / duration / TargetKillRate);
        }
        e.damage = 1f - Mathf.Clamp01(damage / Mathf.Max(1f, hp.Max * DamageBudget));
        e.accuracy = s > 0 ? Mathf.Clamp01(h / (float)s) : 0.5f;
        e.hpLost = Mathf.Clamp01(hpAtStart - e.health);
        e.skill = 0.35f * e.health + 0.30f * e.kill + 0.20f * e.damage + 0.15f * e.accuracy;
        e.before = Difficulty;
        e.pStruggle = -1f;

        // ML: prediksi window berikutnya (hanya jika model sudah dilatih dan ML aktif).
        bool useML = SkillModel.Enabled && SkillModel.Available;
        if (useML)
            e.pStruggle = SkillModel.Predict(SkillModel.Features(e.health, e.kill, e.damage, e.accuracy, e.hpLost, e.duration, e.before));

        float delta;
        if (e.health < LowHealth) { delta = -0.15f; e.rule = "HP < 30%"; }
        else if (e.damage < 0.15f) { delta = -0.15f; e.rule = "Damage besar"; }
        else if (useML && e.pStruggle > SkillModel.Model.high) { delta = -0.15f; e.rule = "ML: risiko kesulitan " + e.pStruggle.ToString("0.00"); }
        else if (useML && e.pStruggle >= 0f && e.pStruggle < SkillModel.Model.low && e.skill > 0.6f) { delta = 0.10f; e.rule = "ML: aman " + e.pStruggle.ToString("0.00"); }
        else if (e.skill > 0.75f) { delta = 0.10f; e.rule = "Skill > 0.75"; }
        else if (e.skill < 0.35f) { delta = -0.15f; e.rule = "Skill < 0.35"; }
        else { delta = 0f; e.rule = "Tetap"; }

        // Konfirmasi kenaikan: naik hanya jika window sebelumnya juga bagus.
        if (delta > 0f && e.health < RaiseMinHealth)
        {
            delta = 0f;
            highStreak = 0;
            e.rule += " (ditahan: HP < 60%)";
        }
        else if (delta > 0f)
        {
            highStreak++;
            if (highStreak < ConfirmWindows)
            {
                delta = 0f;
                e.rule += " (tunggu konfirmasi " + highStreak + "/" + ConfirmWindows + ")";
            }
            else if (Difficulty + delta > RoomCeiling(room))
            {
                delta = Mathf.Max(0f, RoomCeiling(room) - Difficulty);
                e.rule += " (plafon R" + room + " " + RoomCeiling(room).ToString("0.00") + ")";
            }
        }
        else
        {
            highStreak = 0;
        }

        if (midWave)
            e.rule += " (mid-wave)";
        if (!DDAEnabled)
        {
            delta = 0f;
            e.rule += " [DDA OFF]";
        }

        TacticStance stanceBefore = TacticsDirector.Stance;
        SetDifficulty(Difficulty + delta);
        e.after = Difficulty;
        Last = e;
        HasEvaluation = true;
        Evaluations.Add(e);
        Trace.Add(new Vector2(e.time, Difficulty));
        DDADataset.Write(e, "EVAL");

        string ml = e.pStruggle >= 0f ? string.Format("  P(struggle) {0:0.00}", e.pStruggle) : "";
        string line = string.Format("R{0} W{1}  {2:0.0}s  HP {3:0.00} Kill {4:0.00} Dmg {5:0.00} Acc {6:0.00}  Skill {7:0.00}{8}  {9}  D {10:0.00}->{11:0.00}",
            e.room, e.wave + 1, e.duration, e.health, e.kill, e.damage, e.accuracy, e.skill, ml, e.rule, e.before, e.after);
        Log(line);
        if (TacticsDirector.Stance != stanceBefore)
            Log("TAKTIK musuh: " + stanceBefore + " -> " + TacticsDirector.Stance + "  (" + TacticsDirector.Describe() + ")");
    }

    public static float RoomCeiling(int roomNumber)
    {
        return Mathf.Min(MaxDifficulty, 1f + CeilingPerRoom * Mathf.Max(1, roomNumber));
    }

    private void SetDifficulty(float value)
    {
        float v = Mathf.Clamp(Mathf.Round(value * 100f) / 100f, MinDifficulty, MaxDifficulty);
        if (Mathf.Abs(v - Difficulty) < 0.001f)
            return;
        Difficulty = v;
        LastChangeTime = Time.unscaledTime;
    }

    public void Log(string line)
    {
        History.Add(line);
        if (History.Count > 6)
            History.RemoveAt(0);
        Debug.Log("[AIDirector] " + line);
        try
        {
            File.AppendAllText(logPath, line + "\n");
        }
        catch (System.Exception)
        {
            // Log file hanya bantuan presentasi; gagal tulis tidak boleh mengganggu game.
        }
    }
}
