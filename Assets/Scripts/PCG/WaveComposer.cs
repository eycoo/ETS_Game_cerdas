using System.Collections.Generic;
using UnityEngine;

// PCG WAVE — komposisi gelombang musuh berbasis budget, dengan constraint.
// Setiap musuh punya cost. Budget dasar sebuah wave = total cost wave rancangan (desain ETS),
// lalu dikali difficulty: budget = floor(base x D).
// Constraint:
//   - musuh khas ruangan diisi lebih dulu: minimal SignatureMin (mis. 3 kelelawar supaya flocking
//     terlihat), maksimal 45% budget
//   - batas per tipe (Wizard 2, Archer 3) dan maksimal 12 musuh per wave
// Keragaman ikut DDA (TacticsDirector.Stance):
//   - Defensive : pool disederhanakan = musuh khas + 1 tipe lain yang paling umum
//   - Balanced  : pool = musuh yang memang ada di desain ruangan
//   - Aggressive: pool + 1 tipe "tamu" dari ruangan lain, dan 1 wave tambahan (lihat ExtraWaves)
public static class WaveComposer
{
    public const int MaxEnemies = 12;
    public const float SignatureShare = 0.45f;
    // Budget wave tambahan (stance Aggressive) = budget dasar wave terakhir x nilai ini.
    public const float ExtraWaveShare = 0.7f;

    public static int Cost(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.SlimeSmall: return 1;
            case EnemyType.SlimeBig: return 2;
            case EnemyType.SkeletonWarrior: return 2;
            case EnemyType.SkeletonArcher: return 3;
            case EnemyType.Bat: return 1;
            case EnemyType.Wizard: return 5;
            case EnemyType.GoblinRaider: return 2;
            case EnemyType.GoblinBomber: return 3;
            case EnemyType.GoblinChief: return 6;
        }
        return 3;
    }

    public static int MaxOfType(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.Wizard: return 2;
            case EnemyType.SkeletonArcher: return 3;
            case EnemyType.GoblinBomber: return 3;
            case EnemyType.GoblinChief: return 1;
        }
        return MaxEnemies;
    }

    // Musuh khas ruangan: Garden = slime, Barracks = skeleton, Library = wizard, Cave = bat.
    public static EnemyType Signature(int roomNumber)
    {
        switch (roomNumber)
        {
            case 1: return EnemyType.SlimeBig;
            case 2: return EnemyType.SkeletonWarrior;
            case 3: return EnemyType.Wizard;
            case 4: return EnemyType.Bat;
            case 5: return EnemyType.GoblinRaider;
        }
        return EnemyType.SlimeSmall;
    }

    public static int SignatureMin(int roomNumber)
    {
        switch (roomNumber)
        {
            case 4: return 3;
            case 3: return 1;
        }
        return 2;
    }

    // Tipe tamu saat Aggressive: musuh dari ruangan lain yang perilakunya kontras dengan musuh khas.
    public static EnemyType Guest(int roomNumber)
    {
        switch (roomNumber)
        {
            case 1: return EnemyType.SkeletonWarrior;
            case 2: return EnemyType.Bat;
            case 3: return EnemyType.Bat;
            case 4: return EnemyType.SkeletonWarrior;
            case 5: return EnemyType.Bat;
        }
        return EnemyType.SlimeSmall;
    }

    public static int ExtraWaves(TacticStance stance)
    {
        return stance == TacticStance.Aggressive ? 1 : 0;
    }

    public static int BaseBudget(Wave wave)
    {
        int total = 0;
        if (wave == null || wave.entries == null)
            return 0;
        foreach (SpawnEntry e in wave.entries)
            total += Cost(e.type) * e.count;
        return total;
    }

    // Wave index di luar desain (wave tambahan) memakai wave terakhir x ExtraWaveShare.
    public static int BaseBudget(Wave[] waves, int waveIndex)
    {
        if (waves == null || waves.Length == 0)
            return 0;
        if (waveIndex < waves.Length)
            return BaseBudget(waves[waveIndex]);
        return Mathf.RoundToInt(BaseBudget(waves[waves.Length - 1]) * ExtraWaveShare);
    }

    // Bobot weighted random = seberapa sering tipe itu muncul di desain ruangan.
    public static Dictionary<EnemyType, float> Pool(Wave[] waves)
    {
        Dictionary<EnemyType, float> pool = new Dictionary<EnemyType, float>();
        if (waves == null)
            return pool;
        foreach (Wave w in waves)
        {
            if (w == null || w.entries == null)
                continue;
            foreach (SpawnEntry e in w.entries)
            {
                float v;
                pool.TryGetValue(e.type, out v);
                pool[e.type] = v + e.count;
            }
        }
        return pool;
    }

    // Pool setelah aturan keragaman stance.
    public static Dictionary<EnemyType, float> StancePool(int roomNumber, Wave[] waves, TacticStance stance)
    {
        Dictionary<EnemyType, float> pool = Pool(waves);
        EnemyType sig = Signature(roomNumber);
        if (stance == TacticStance.Defensive && pool.Count > 2)
        {
            EnemyType keep = sig;
            float best = -1f;
            foreach (KeyValuePair<EnemyType, float> kv in pool)
            {
                if (kv.Key != sig && kv.Value > best)
                {
                    best = kv.Value;
                    keep = kv.Key;
                }
            }
            Dictionary<EnemyType, float> simple = new Dictionary<EnemyType, float>();
            foreach (KeyValuePair<EnemyType, float> kv in pool)
            {
                if (kv.Key == sig || kv.Key == keep)
                    simple[kv.Key] = kv.Value;
            }
            return simple;
        }
        if (stance == TacticStance.Aggressive)
        {
            EnemyType guest = Guest(roomNumber);
            if (!pool.ContainsKey(guest))
            {
                float total = 0f;
                foreach (float v in pool.Values)
                    total += v;
                pool[guest] = Mathf.Max(1f, total * 0.25f);
            }
        }
        return pool;
    }

    public static List<EnemyType> Compose(int roomNumber, Wave[] waves, int waveIndex, float difficulty, TacticStance stance, System.Random rng, out int budget, out int spent)
    {
        List<EnemyType> result = new List<EnemyType>();
        budget = Mathf.FloorToInt(BaseBudget(waves, waveIndex) * difficulty + 0.0001f);
        spent = 0;
        Dictionary<EnemyType, float> pool = StancePool(roomNumber, waves, stance);
        Dictionary<EnemyType, int> count = new Dictionary<EnemyType, int>();
        EnemyType sig = Signature(roomNumber);

        // 1) Musuh khas ruangan dulu: minimal SignatureMin, maksimal 45% budget.
        if (pool.ContainsKey(sig))
        {
            int sigCost = Cost(sig);
            int min = SignatureMin(roomNumber);
            float sigBudget = Mathf.Max(sigCost * min, budget * SignatureShare);
            while (spent + sigCost <= sigBudget && spent + sigCost <= budget && result.Count < MaxEnemies && Count(count, sig) < MaxOfType(sig))
                Add(result, count, sig, ref spent);
        }

        // 2) Sisa budget: weighted random dari pool yang masih terjangkau dan belum mencapai batas tipe.
        List<EnemyType> options = new List<EnemyType>();
        while (result.Count < MaxEnemies)
        {
            options.Clear();
            float total = 0f;
            foreach (KeyValuePair<EnemyType, float> kv in pool)
            {
                if (Cost(kv.Key) <= budget - spent && Count(count, kv.Key) < MaxOfType(kv.Key))
                {
                    options.Add(kv.Key);
                    total += kv.Value;
                }
            }
            if (options.Count == 0)
                break;

            float r = (float)rng.NextDouble() * total;
            EnemyType pick = options[options.Count - 1];
            foreach (EnemyType t in options)
            {
                r -= pool[t];
                if (r <= 0f)
                {
                    pick = t;
                    break;
                }
            }
            Add(result, count, pick, ref spent);
        }

        // Validasi: wave tidak boleh kosong (budget sangat kecil) -> minimal 1 musuh khas.
        if (result.Count == 0)
            Add(result, count, pool.ContainsKey(sig) ? sig : EnemyType.SlimeSmall, ref spent);

        return result;
    }

    private static int Count(Dictionary<EnemyType, int> count, EnemyType t)
    {
        int v;
        count.TryGetValue(t, out v);
        return v;
    }

    private static void Add(List<EnemyType> result, Dictionary<EnemyType, int> count, EnemyType t, ref int spent)
    {
        result.Add(t);
        count[t] = Count(count, t) + 1;
        spent += Cost(t);
    }

    public static string Describe(List<EnemyType> types)
    {
        Dictionary<EnemyType, int> count = new Dictionary<EnemyType, int>();
        foreach (EnemyType t in types)
        {
            int v;
            count.TryGetValue(t, out v);
            count[t] = v + 1;
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (KeyValuePair<EnemyType, int> kv in count)
        {
            if (sb.Length > 0)
                sb.Append(", ");
            sb.Append(kv.Value).Append("x ").Append(kv.Key);
        }
        return sb.ToString();
    }
}
