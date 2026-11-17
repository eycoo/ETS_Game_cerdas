using UnityEngine;

// DDA tahap 1 — PLAYER PERFORMANCE (materi Praktikum 11 dan 12).
// Mengumpulkan metrik pemain selama satu evaluation window, lalu mengubahnya
// menjadi skor 0..1 yang digabung menjadi Skill Score:
//
//   Skill = 0.35 x Health + 0.30 x Kill + 0.20 x Damage + 0.15 x Accuracy   (bobot modul P11)
//
// Satu window = satu gelombang musuh (dari musuh muncul sampai gelombang habis),
// dipotong paksa jika lebih lama dari evaluationInterval di AIDirector.
public class PlayerPerformanceTracker
{
    // Nilai harapan untuk normalisasi (dikalibrasi dari uji AutoPilot, lihat panduan EAS).
    public float expectedKillsPerMinute = 16f;
    public float maxExpectedDamageFraction = 0.35f;

    public bool WindowOpen { get; private set; }
    public float WindowStart { get; private set; }
    public int Kills { get; private set; }
    public int Spawned { get; private set; }
    public float DamageTaken { get; private set; }
    public int Shots { get; private set; }
    public int Hits { get; private set; }

    public float WindowTime => WindowOpen ? Mathf.Max(0f, Time.time - WindowStart) : 0f;

    public void BeginWindow()
    {
        if (WindowOpen)
            return;
        WindowOpen = true;
        WindowStart = Time.time;
        Kills = 0;
        Spawned = 0;
        DamageTaken = 0f;
        Shots = 0;
        Hits = 0;
    }

    public void CloseWindow()
    {
        WindowOpen = false;
    }

    public void OnKill() { if (WindowOpen) Kills++; }
    public void OnSpawned(int count) { if (WindowOpen) Spawned += count; }
    public void OnDamage(float amount) { if (WindowOpen) DamageTaken += amount; }
    public void OnShot() { if (WindowOpen) Shots++; }
    public void OnShotHit() { if (WindowOpen) Hits++; }

    // ------------------------------------------------------------------ skor 0..1

    public float HealthScore
    {
        get
        {
            PlayerController p = PlayerController.I;
            if (p == null || p.Health.Max <= 0f)
                return 1f;
            return Mathf.Clamp01(p.Health.Current / p.Health.Max);
        }
    }

    // Kill rate dibanding kill rate yang diharapkan.
    public float KillScore
    {
        get
        {
            float minutes = Mathf.Max(WindowTime, 4f) / 60f;
            return Mathf.Clamp01(Kills / minutes / expectedKillsPerMinute);
        }
    }

    // Semakin banyak damage diterima, semakin kecil skornya.
    public float DamageScore
    {
        get
        {
            PlayerController p = PlayerController.I;
            float maxHp = p != null ? p.Health.Max : 100f;
            float maxExpected = Mathf.Max(1f, maxHp * maxExpectedDamageFraction);
            return Mathf.Clamp01(1f - DamageTaken / maxExpected);
        }
    }

    // Persentase tebasan pedang yang mengenai musuh.
    public float AccuracyScore => Shots > 0 ? Mathf.Clamp01(Hits / (float)Shots) : 0.5f;

    public float SkillScore => 0.35f * HealthScore + 0.30f * KillScore + 0.20f * DamageScore + 0.15f * AccuracyScore;
}
