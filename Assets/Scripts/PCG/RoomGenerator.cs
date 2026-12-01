using System.Collections.Generic;
using UnityEngine;

// PCG RUANGAN — menyusun cover/prop secara prosedural lalu memvalidasinya.
//
// Controlled randomness (P09):
//   - prop dipilih weighted random sesuai tema ruangan
//   - jalur pintu (garis tengah selatan -> utara) dan area reward dikosongkan
//   - prop tidak boleh overlap obstacle lain (Physics.CheckBox) dan punya jarak minimum antar-prop
//   - maksimal 30 percobaan posisi per prop
// Generate-and-test (P10):
//   - setelah layout jadi, BFS flood fill di NavGrid dari pintu masuk
//   - pintu keluar dan reward harus terjangkau, dan tidak boleh ada area jalan baru yang terkurung
//   - gagal -> generate ulang (maks 5x) -> fallback ruangan tanpa cover tambahan
// Seed: System.Random dengan hash (run seed, nomor ruangan), jadi seed sama = ruangan sama.
public static class RoomGenerator
{
    public const int MaxAttempts = 5;
    public const int TriesPerProp = 30;
    public const float DoorPathHalfWidth = 1.8f;
    public const float RewardClearRadius = 2.6f;
    public const float MinPropSpacing = 1.8f;
    public const float WallMargin = 1.4f;
    public const float AgentRadius = 0.4f;
    // Sel jalan yang boleh "hilang" (terkurung) akibat prop baru.
    public const int PocketTolerance = 2;

    public class Result
    {
        public int seed;
        public int requested;
        public int placed;
        public int attempts;
        public bool fallback;
        public int rejectedByBfs;
        public float milliseconds;
        public readonly List<Bounds> props = new List<Bounds>();
        public readonly List<string> propNames = new List<string>();
    }

    // Bisa dimatikan pengujian negatif untuk membuktikan bahwa BFS memang menolak layout buruk.
    public static bool PlacementRules = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        PlacementRules = true;
    }

    public static int Hash(int a, int b, int c = 0)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + a * 73856093;
            h = h * 31 + b * 19349663;
            h = h * 31 + c * 83492791;
            return h & 0x7fffffff;
        }
    }

    public static Result Generate(RoomController room, int seed, int coverCount)
    {
        float t0 = Time.realtimeSinceStartup;
        Result result = new Result();
        result.seed = seed;
        result.requested = coverCount;

        Transform parent = ResetContainer(room);
        PCGTheme theme = PCGLibrary.I != null ? PCGLibrary.I.ForRoom(room.roomNumber) : null;
        NavGrid grid = room.Grid;

        // Baseline: berapa sel jalan yang memang sudah terkurung sebelum PCG (dekor statis).
        Physics.SyncTransforms();
        grid.Build(AgentRadius);
        int baselineUnreachable = CountUnreachable(grid, room.EntryPoint);

        if (theme == null || theme.props == null || theme.props.Length == 0 || coverCount <= 0)
        {
            result.fallback = theme == null;
            result.milliseconds = (Time.realtimeSinceStartup - t0) * 1000f;
            return result;
        }

        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            result.attempts = attempt + 1;
            result.props.Clear();
            result.propNames.Clear();
            System.Random rng = new System.Random(seed + attempt * 7919);

            for (int i = 0; i < coverCount; i++)
            {
                PCGProp prop = PickWeighted(theme.props, rng);
                if (prop == null || prop.prefab == null)
                    continue;
                TryPlace(room, prop, parent, rng, result);
            }

            Physics.SyncTransforms();
            grid.Build(AgentRadius);
            if (Validate(room, grid, baselineUnreachable))
            {
                result.placed = result.props.Count;
                result.milliseconds = (Time.realtimeSinceStartup - t0) * 1000f;
                return result;
            }

            result.rejectedByBfs++;
            parent = ResetContainer(room);
        }

        // Semua percobaan gagal: ruangan dipakai tanpa cover tambahan.
        result.fallback = true;
        result.props.Clear();
        result.propNames.Clear();
        Physics.SyncTransforms();
        grid.Build(AgentRadius);
        result.milliseconds = (Time.realtimeSinceStartup - t0) * 1000f;
        return result;
    }

    private static Transform ResetContainer(RoomController room)
    {
        Transform old = room.transform.Find("PCG_Cover");
        if (old != null)
        {
            // Dinonaktifkan dulu supaya collider-nya langsung hilang dari query fisika.
            old.gameObject.SetActive(false);
            old.name = "PCG_Cover_old";
            if (Application.isPlaying)
                Object.Destroy(old.gameObject);
            else
                Object.DestroyImmediate(old.gameObject);
        }
        GameObject go = new GameObject("PCG_Cover");
        go.transform.SetParent(room.transform, false);
        return go.transform;
    }

    private static bool TryPlace(RoomController room, PCGProp prop, Transform parent, System.Random rng, Result result)
    {
        Vector3 c = room.transform.position;
        float hx = room.size.x * 0.5f - WallMargin;
        float hz = room.size.y * 0.5f - WallMargin;
        Vector3 reward = room.rewardPoint != null ? room.rewardPoint.position : c;

        for (int tries = 0; tries < TriesPerProp; tries++)
        {
            float yaw = (float)rng.NextDouble() * 360f;
            float scale = 0.85f + (float)rng.NextDouble() * 0.35f;
            Vector3 pos = new Vector3(c.x + Range(rng, -hx, hx), 0f, c.z + Range(rng, -hz, hz));
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 half = prop.halfExtents * scale;
            float footprint = Mathf.Max(half.x, half.z);

            if (PlacementRules)
            {
                // Jalur pintu selatan -> utara harus kosong.
                if (Mathf.Abs(pos.x - c.x) < DoorPathHalfWidth + footprint)
                    continue;
                if (CapyMath.FlatDistance(pos, reward) < RewardClearRadius + footprint)
                    continue;

                bool tooClose = false;
                foreach (Bounds b in result.props)
                {
                    if (CapyMath.FlatDistance(b.center, pos) < MinPropSpacing + footprint)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                    continue;

                Vector3 center = pos + Vector3.up * Mathf.Max(0.3f, half.y);
                Vector3 checkHalf = new Vector3(half.x + 0.25f, Mathf.Max(0.25f, half.y), half.z + 0.25f);
                if (Physics.CheckBox(center, checkHalf, rot, Layers.ObstacleMask, QueryTriggerInteraction.Ignore))
                    continue;
            }

            GameObject go = Object.Instantiate(prop.prefab, pos, rot, parent);
            go.transform.localScale = prop.prefab.transform.localScale * scale;
            go.name = prop.name;
            Physics.SyncTransforms();
            result.props.Add(new Bounds(pos + Vector3.up * half.y, half * 2f));
            result.propNames.Add(prop.name);
            return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- validasi (generate-and-test)

    private static bool Validate(RoomController room, NavGrid grid, int baselineUnreachable)
    {
        bool[] reached = grid.FloodFill(room.EntryPoint);
        if (reached == null)
            return false;

        float hz = room.size.y * 0.5f;
        Vector3 exit = room.transform.position + new Vector3(0f, 0f, hz - 1.2f);
        Vector3 reward = room.rewardPoint != null ? room.rewardPoint.position : room.transform.position;
        if (!grid.IsReached(reached, exit, 3) || !grid.IsReached(reached, reward, 3))
            return false;

        int unreachable = grid.WalkableCount() - grid.CountReached(reached);
        return unreachable <= baselineUnreachable + PocketTolerance;
    }

    private static int CountUnreachable(NavGrid grid, Vector3 from)
    {
        bool[] reached = grid.FloodFill(from);
        if (reached == null)
            return 0;
        return grid.WalkableCount() - grid.CountReached(reached);
    }

    // ---------------------------------------------------------------- titik spawn

    // Sel acak di NavGrid yang walkable, terjangkau dari posisi pemain, dan tidak terlalu dekat pemain.
    public static bool PickSpawnPoint(RoomController room, bool[] reachable, Vector3 player, float minDistance, List<Vector3> used, System.Random rng, out Vector3 point)
    {
        NavGrid grid = room.Grid;
        point = Vector3.zero;
        for (int i = 0; i < 80; i++)
        {
            int x = rng.Next(0, grid.Width);
            int y = rng.Next(0, grid.Height);
            if (!grid.IsWalkable(x, y))
                continue;
            if (reachable != null && !reachable[y * grid.Width + x])
                continue;
            Vector3 p = grid.CellCenter(x, y);
            if (!room.Contains(p, 1.2f))
                continue;
            // Jarak minimum dilonggarkan kalau ruangan sempit.
            float need = minDistance * (i < 50 ? 1f : 0.7f);
            if (CapyMath.FlatDistance(p, player) < need)
                continue;
            bool crowded = false;
            foreach (Vector3 u in used)
            {
                if (CapyMath.FlatDistance(u, p) < 1.6f)
                {
                    crowded = true;
                    break;
                }
            }
            if (crowded)
                continue;
            point = p;
            return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- util

    private static PCGProp PickWeighted(PCGProp[] props, System.Random rng)
    {
        float total = 0f;
        foreach (PCGProp p in props)
            total += Mathf.Max(0f, p.weight);
        float r = (float)rng.NextDouble() * total;
        foreach (PCGProp p in props)
        {
            r -= Mathf.Max(0f, p.weight);
            if (r <= 0f)
                return p;
        }
        return props[props.Length - 1];
    }

    private static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    // Garis debug untuk AI Vision (V): jalur pintu kuning, area reward, kotak prop hijau,
    // titik spawn biru muda, dan radius jarak spawn minimum merah di sekitar pemain.
    public static void DrawDebug(RoomController room, Result layout, List<Vector3> spawns, Vector3 spawnOrigin, float spawnRadius)
    {
        Vector3 c = room.transform.position + Vector3.up * 0.08f;
        float hz = room.size.y * 0.5f;
        Color yellow = new Color(1f, 0.9f, 0.2f, 0.85f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 a = c + new Vector3(DoorPathHalfWidth * s, 0f, -hz);
            Vector3 b = c + new Vector3(DoorPathHalfWidth * s, 0f, hz);
            AIDebugDraw.Line(a, b, yellow, 0.06f);
        }
        if (room.rewardPoint != null)
            AIDebugDraw.Circle(room.rewardPoint.position + Vector3.up * 0.08f, RewardClearRadius, new Color(1f, 0.8f, 0.3f, 0.6f), 0.04f);

        if (layout != null)
        {
            Color green = new Color(0.35f, 1f, 0.45f, 0.95f);
            foreach (Bounds b in layout.props)
            {
                Vector3 e = b.extents;
                Vector3 p = new Vector3(b.center.x, 0.1f, b.center.z);
                Vector3 p1 = p + new Vector3(-e.x, 0f, -e.z);
                Vector3 p2 = p + new Vector3(e.x, 0f, -e.z);
                Vector3 p3 = p + new Vector3(e.x, 0f, e.z);
                Vector3 p4 = p + new Vector3(-e.x, 0f, e.z);
                AIDebugDraw.Line(p1, p2, green, 0.05f);
                AIDebugDraw.Line(p2, p3, green, 0.05f);
                AIDebugDraw.Line(p3, p4, green, 0.05f);
                AIDebugDraw.Line(p4, p1, green, 0.05f);
            }
        }

        if (spawns != null && spawns.Count > 0)
        {
            Color cyan = new Color(0.4f, 0.85f, 1f, 0.9f);
            foreach (Vector3 sp in spawns)
                AIDebugDraw.Circle(sp + Vector3.up * 0.1f, 0.45f, cyan, 0.05f, 16);
            AIDebugDraw.Circle(spawnOrigin + Vector3.up * 0.1f, spawnRadius, new Color(1f, 0.35f, 0.3f, 0.55f), 0.04f);
        }
    }
}
