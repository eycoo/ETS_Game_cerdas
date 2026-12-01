using UnityEngine;

// Satu tempat untuk menerjemahkan nilai difficulty D (hasil AI Director) menjadi parameter gameplay.
// Semua sistem (stat musuh, PCG, Game AI, bantuan) membaca dari sini, sehingga alur
// "performa pemain -> D -> parameter" bisa dilacak di satu file.
public static class DifficultyParams
{
    public static float D => AIDirector.I != null ? AIDirector.I.Difficulty : 1f;

    // Posisi D di rentang 0..1 (0 = 0.75, 1 = 1.50).
    public static float Intensity => Mathf.InverseLerp(AIDirector.MinDifficulty, AIDirector.MaxDifficulty, D);

    // ---------------- stat musuh
    public static float EnemyHealth => D;
    public static float EnemyDamage => Mathf.Lerp(1f, D, 0.5f);
    public static float EnemySpeed => Mathf.Lerp(1f, D, 0.25f);

    // ---------------- PCG
    public static float WaveBudget => D;
    public static int CoverCount => Mathf.RoundToInt(Mathf.Lerp(9f, 3f, Intensity));
    public static float MinSpawnDistance => Mathf.Lerp(7.5f, 4.5f, Intensity);
    // Spawn timing: D rendah = jeda antar-wave lebih lama dan portal lebih lama terlihat (waktu
    // bersiap); D tinggi = wave datang lebih cepat dan portal lebih singkat.
    public static float WaveGap => Mathf.Lerp(2.5f, 0.5f, Intensity);
    public static float SpawnTelegraph => Mathf.Lerp(1.2f, 0.45f, Intensity);

    // ---------------- Game AI
    // Cooldown dibagi nilai ini (D tinggi = musuh menyerang lebih sering).
    public static float CooldownDivisor => Mathf.Lerp(1f, D, 0.6f);
    public static float SightMultiplier => Mathf.Lerp(1f, D, 0.4f);

    // ---------------- bantuan
    // Peluang drop yuzu (heal) naik hingga 3x saat D < 1.
    public static float YuzuDropMultiplier => D >= 1f ? 1f : Mathf.Lerp(3f, 1f, Mathf.InverseLerp(AIDirector.MinDifficulty, 1f, D));
}
