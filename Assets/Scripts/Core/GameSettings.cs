using UnityEngine;

// Pengaturan yang dipilih di menu utama dan disimpan di PlayerPrefs.
public static class GameSettings
{
    private const string DifficultyKey = "capy_difficulty";

    public static readonly string[] DifficultyNames = { "EASY", "NORMAL", "HARD" };
    private static readonly float[] HealthMultipliers = { 0.7f, 1f, 1.4f };
    private static readonly float[] DamageMultipliers = { 0.6f, 1f, 1.3f };

    // 0 = Easy, 1 = Normal, 2 = Hard.
    public static int Difficulty
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2); }
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, Mathf.Clamp(value, 0, 2));
            PlayerPrefs.Save();
        }
    }

    // ---------------------------------------------------------------- EAS: PCG + DDA
    // Nilai statis di bawah dipakai sebagai default; pengujian otomatis dan menu bisa mengubahnya.

    private const string AdaptiveKey = "capy_dda";
    private const string ProceduralKey = "capy_pcg";
    private const string SeedKey = "capy_seed";

    // DDA (AI Director) aktif? Jika mati, difficulty tetap 1.0 (static difficulty).
    public static bool AdaptiveDifficulty
    {
        get { return PlayerPrefs.GetInt(AdaptiveKey, 1) == 1; }
        set { PlayerPrefs.SetInt(AdaptiveKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // PCG aktif? Jika mati, ruangan memakai gelombang buatan tangan versi ETS.
    public static bool ProceduralRooms
    {
        get { return PlayerPrefs.GetInt(ProceduralKey, 1) == 1; }
        set { PlayerPrefs.SetInt(ProceduralKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 0 = seed acak tiap run. Selain 0 = seed tetap (untuk reproduksi dan pengujian).
    public static int FixedSeed
    {
        get { return PlayerPrefs.GetInt(SeedKey, 0); }
        set { PlayerPrefs.SetInt(SeedKey, value); PlayerPrefs.Save(); }
    }

    public static string DifficultyName => DifficultyNames[Difficulty];
    public static float EnemyHealthMultiplier => HealthMultipliers[Difficulty];
    public static float EnemyDamageMultiplier => DamageMultipliers[Difficulty];
}
