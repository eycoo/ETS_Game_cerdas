using System.Collections.Generic;
using UnityEngine;

public enum TacticStance
{
    Defensive,
    Balanced,
    Aggressive
}

// DDA -> PERILAKU GAME AI (bukan hanya angka).
// AI Director menentukan D; dari D dipilih sikap taktis (stance) yang mengubah KEPUTUSAN musuh:
//
//   Defensive  (D < 0.95)  maks 1 penyerang jarak dekat sekaligus (attack token), musuh lain menunggu
//                          melingkar; Skeleton KABUR saat HP < 40%; Archer menjaga jarak lebih jauh;
//                          Wizard lebih cepat teleport menjauh; shared alert hanya 6 m.
//   Balanced   (0.95..1.2) maks 2 penyerang; kabur saat HP < 20%; shared alert 9 m.
//   Aggressive (D >= 1.2)  maks 4 penyerang; Skeleton MENGEPUNG (flanking slot di sekeliling Capy);
//                          Archer memilih posisi tembak dari sudut yang belum ditempati teman
//                          (crossfire); Wizard memanggil 1 slime lebih banyak; shared alert 13 m;
//                          tidak ada yang kabur.
//
// Attack token = pola tactical AI klasik: hanya pemegang token yang boleh memulai serangan.
public static class TacticsDirector
{
    public const float DefensiveBelow = 0.95f;
    public const float AggressiveFrom = 1.2f;

    private static readonly List<EnemyBase> tokenHolders = new List<EnemyBase>();
    private static readonly List<EnemyBase> scratch = new List<EnemyBase>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        tokenHolders.Clear();
        scratch.Clear();
    }

    public static TacticStance StanceOf(float d)
    {
        if (d < DefensiveBelow)
            return TacticStance.Defensive;
        return d >= AggressiveFrom ? TacticStance.Aggressive : TacticStance.Balanced;
    }

    public static TacticStance Stance => StanceOf(DifficultyParams.D);

    public static int MaxAttackers
    {
        get
        {
            switch (Stance)
            {
                case TacticStance.Defensive: return 1;
                case TacticStance.Aggressive: return 4;
                default: return 2;
            }
        }
    }

    // HP musuh (fraksi) di bawah ini -> musuh jarak dekat kabur sekali. 0 = tidak pernah kabur.
    public static float FleeHealth
    {
        get
        {
            switch (Stance)
            {
                case TacticStance.Defensive: return 0.4f;
                case TacticStance.Aggressive: return 0f;
                default: return 0.2f;
            }
        }
    }

    public static bool Flanking => Stance == TacticStance.Aggressive;

    public static float AlertShareRadius
    {
        get
        {
            switch (Stance)
            {
                case TacticStance.Defensive: return 6f;
                case TacticStance.Aggressive: return 13f;
                default: return 9f;
            }
        }
    }

    public static float ArcherDistanceMultiplier
    {
        get
        {
            switch (Stance)
            {
                case TacticStance.Defensive: return 1.25f;
                case TacticStance.Aggressive: return 0.85f;
                default: return 1f;
            }
        }
    }

    public static float WizardTooCloseMultiplier => Stance == TacticStance.Defensive ? 1.3f : 1f;
    public static int WizardExtraSummons => Stance == TacticStance.Aggressive ? 1 : 0;

    public static string Describe()
    {
        return string.Format("{0}: token {1}, kabur HP<{2:0%}, flanking {3}, alert {4:0} m",
            Stance, MaxAttackers, FleeHealth, Flanking ? "ya" : "tidak", AlertShareRadius);
    }

    // ---------------------------------------------------------------- attack token

    public static int TokensInUse
    {
        get
        {
            Clean();
            return tokenHolders.Count;
        }
    }

    public static bool HasToken(EnemyBase e)
    {
        return tokenHolders.Contains(e);
    }

    public static bool TryTakeToken(EnemyBase e)
    {
        Clean();
        if (tokenHolders.Contains(e))
            return true;
        if (tokenHolders.Count >= MaxAttackers)
            return false;
        tokenHolders.Add(e);
        return true;
    }

    public static void ReleaseToken(EnemyBase e)
    {
        tokenHolders.Remove(e);
    }

    private static void Clean()
    {
        tokenHolders.RemoveAll(x => x == null || !x.IsAlive || !x.isActiveAndEnabled);
    }

    // ---------------------------------------------------------------- flanking

    // Titik kepung untuk musuh ini: para pengepung (satu ruangan) dibagi rata di lingkaran
    // sekeliling Capy, dimulai dari sisi kiri/kanan/belakang (bukan depan wajah Capy).
    public static bool FlankPoint(EnemyBase self, System.Predicate<EnemyBase> isFlanker, float ringRadius, out Vector3 point)
    {
        point = Vector3.zero;
        PlayerController player = PlayerController.I;
        if (player == null)
            return false;

        scratch.Clear();
        List<EnemyBase> all = EnemyBase.Active;
        for (int i = 0; i < all.Count; i++)
        {
            EnemyBase e = all[i];
            if (e != null && e.IsAlive && e.Room == self.Room && isFlanker(e))
                scratch.Add(e);
        }
        if (scratch.Count < 2 || !scratch.Contains(self))
            return false;
        // Urutan scratch = urutan EnemyBase.Active (urutan muncul), jadi slot tiap musuh stabil.
        int index = scratch.IndexOf(self);
        float step = 360f / scratch.Count;
        Vector3 facing = player.Facing.Flat().sqrMagnitude > 0.01f ? player.Facing.Flat().normalized : Vector3.forward;
        Vector3 dir = Quaternion.Euler(0f, 90f + step * index, 0f) * facing;
        point = player.transform.position.Flat() + dir * ringRadius;
        if (self.Room != null)
            point = self.Room.ClampInside(point, 1f);
        return true;
    }

    // Skor sudut untuk Archer agresif: 1 = arah dari Capy belum dipakai teman (crossfire), 0 = menumpuk.
    public static float AngleSpread(EnemyBase self, Vector3 candidate)
    {
        PlayerController player = PlayerController.I;
        if (player == null)
            return 0f;
        Vector3 c = (candidate - player.transform.position).Flat();
        if (c.sqrMagnitude < 0.01f)
            return 0f;
        float minAngle = 180f;
        List<EnemyBase> all = EnemyBase.Active;
        for (int i = 0; i < all.Count; i++)
        {
            EnemyBase e = all[i];
            if (e == null || e == self || !e.IsAlive || e.Room != self.Room)
                continue;
            Vector3 o = (e.transform.position - player.transform.position).Flat();
            if (o.sqrMagnitude < 0.01f)
                continue;
            minAngle = Mathf.Min(minAngle, Vector3.Angle(c, o));
        }
        return minAngle / 180f;
    }
}
