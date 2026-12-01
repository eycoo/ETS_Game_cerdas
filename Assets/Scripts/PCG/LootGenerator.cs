using System.Collections.Generic;
using UnityEngine;

// PCG RESOURCE — yuzu (heal) yang diletakkan di arena sebelum wave berikutnya muncul.
// Jumlah dari DDA (pemain kesulitan -> resource bertambah, pemain dominan -> resource terbatas):
//     Defensive 2 buah, Balanced 1 buah jika HP pemain < 60%, Aggressive 0 buah.
// Constraint posisi (bukan acak bebas):
//   - sel NavGrid yang walkable dan terjangkau dari posisi pemain (BFS flood fill)
//   - 3..7 m dari pemain (harus berjalan sedikit, tapi tidak di ujung ruangan)
//   - tidak di jalur pintu dan minimal 2 m antar-buah
//   - maksimal 60 percobaan; jika tidak ada sel valid, buah tidak diletakkan (tidak dipaksa)
public static class LootGenerator
{
    public const float MinDistance = 3f;
    public const float MaxDistance = 7f;
    public const float Spacing = 2f;

    public static int HealCount(TacticStance stance, float playerHealth01)
    {
        switch (stance)
        {
            case TacticStance.Defensive: return 2;
            case TacticStance.Balanced: return playerHealth01 < 0.6f ? 1 : 0;
        }
        return 0;
    }

    public static List<Vector3> Place(RoomController room, Vector3 player, int count, System.Random rng)
    {
        List<Vector3> placed = new List<Vector3>();
        if (count <= 0 || room == null || room.Grid == null)
            return placed;
        NavGrid grid = room.Grid;
        bool[] reachable = grid.FloodFill(player);
        if (reachable == null)
            return placed;

        Vector3 c = room.transform.position;
        for (int tries = 0; tries < 60 && placed.Count < count; tries++)
        {
            int x = rng.Next(0, grid.Width);
            int y = rng.Next(0, grid.Height);
            if (!grid.IsWalkable(x, y) || !reachable[y * grid.Width + x])
                continue;
            Vector3 p = grid.CellCenter(x, y);
            if (!room.Contains(p, 1.5f))
                continue;
            float d = CapyMath.FlatDistance(p, player);
            if (d < MinDistance || d > MaxDistance)
                continue;
            if (Mathf.Abs(p.x - c.x) < RoomGenerator.DoorPathHalfWidth * 0.5f)
                continue;
            bool crowded = false;
            foreach (Vector3 q in placed)
            {
                if (CapyMath.FlatDistance(p, q) < Spacing)
                {
                    crowded = true;
                    break;
                }
            }
            if (crowded)
                continue;
            placed.Add(p);
        }

        foreach (Vector3 p in placed)
        {
            YuzuPickup.Spawn(p, false);
            VFX.Sparkle(p + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.35f), 10);
        }
        return placed;
    }
}
