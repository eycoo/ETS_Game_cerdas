using System.Collections.Generic;
using UnityEngine;

// PROCEDURAL CONTENT GENERATION untuk ruangan Capy Conquest (materi Praktikum 09 + 10).
//
// Yang digenerate per ruangan:
//   1. Layout cover (rintangan): jumlah dari AI Director, jenis prop dengan weighted random,
//      posisi dengan controlled randomness (aturan P09), lalu divalidasi BFS (P10).
//   2. Komposisi gelombang musuh: budget ancaman dari AI Director, jenis musuh weighted random.
//   3. Titik spawn: jarak minimum dari Capy (dari AI Director), tidak di dalam obstacle,
//      tidak berdekatan, dan terjangkau dari posisi Capy (BFS).
//
// Semua angka acak berasal dari System.Random dengan seed = Hash(RunSeed, ruangan, bagian),
// jadi seed yang sama + parameter yang sama menghasilkan konten yang sama (reproducible).
public static class RoomGenerator
{
    // ------------------------------------------------------------------ data pool musuh per ruangan

    private class EnemyOption
    {
        public EnemyType type;
        public int weight;
        public int cost;
        public int max;

        public EnemyOption(EnemyType type, int weight, int cost, int max)
        {
            this.type = type;
            this.weight = weight;
            this.cost = cost;
            this.max = max;
        }
    }

    private class RoomPool
    {
        public EnemyOption[] options;
        public EnemyType signature;
        public int signatureMin;
        public int[] baseBudget;
    }

    public const int MaxEnemiesPerWave = 12;

    private static readonly Dictionary<int, RoomPool> Pools = new Dictionary<int, RoomPool>
    {
        // Ruangan 1 Slime Garden (Steering)
        { 1, new RoomPool { signature = EnemyType.SlimeSmall, signatureMin = 2, baseBudget = new[] { 7, 9 },
            options = new[] { new EnemyOption(EnemyType.SlimeSmall, 55, 1, 8), new EnemyOption(EnemyType.SlimeBig, 45, 2, 5) } } },
        // Ruangan 2 Skeleton Barracks (FSM + A*)
        { 2, new RoomPool { signature = EnemyType.SkeletonWarrior, signatureMin = 2, baseBudget = new[] { 6, 10, 12 },
            options = new[] { new EnemyOption(EnemyType.SkeletonWarrior, 60, 2, 6), new EnemyOption(EnemyType.SkeletonArcher, 40, 3, 3) } } },
        // Ruangan 3 Wizard Library (Behavior Tree)
        { 3, new RoomPool { signature = EnemyType.Wizard, signatureMin = 1, baseBudget = new[] { 9, 14, 15 },
            options = new[] { new EnemyOption(EnemyType.Wizard, 20, 5, 2), new EnemyOption(EnemyType.SkeletonWarrior, 35, 2, 4),
                              new EnemyOption(EnemyType.SkeletonArcher, 25, 3, 2), new EnemyOption(EnemyType.SlimeBig, 20, 2, 3) } } },
        // Ruangan 4 Bat Cave (Flocking) — minimal 3 kelelawar supaya flocking terlihat.
        { 4, new RoomPool { signature = EnemyType.Bat, signatureMin = 3, baseBudget = new[] { 6, 12, 13 },
            options = new[] { new EnemyOption(EnemyType.Bat, 70, 1, 10), new EnemyOption(EnemyType.SkeletonArcher, 20, 3, 2),
                              new EnemyOption(EnemyType.Wizard, 10, 5, 1) } } },
    };

    public static bool HasPool(RoomController room)
    {
        return room != null && Pools.ContainsKey(room.roomNumber);
    }

    public static int WaveCountFor(RoomController room)
    {
        return HasPool(room) ? Pools[room.roomNumber].baseBudget.Length : 0;
    }

    // ------------------------------------------------------------------ seed

    public static int RunSeed { get; private set; } = 12345;

    // Uji negatif: abaikan aturan jalur pintu, area reward, dan spacing, supaya terlihat
    // bahwa validasi BFS (generate-and-test) menolak layout yang menutup jalan.
    public static bool TestIgnorePlacementRules;

    public class LayoutInfo
    {
        public int seed;
        public int attempts;
        public int placed;
        public int requested;
        public int rejectDoorLane, rejectOverlap, rejectSpacing, rejectReward, rejectValidation;
        public float reachBefore, reachAfter;
        public float milliseconds;
        public bool valid;
        public readonly List<Transform> props = new List<Transform>();
        public readonly List<float> halfs = new List<float>();
        public readonly List<Vector3> lastSpawns = new List<Vector3>();
        public int spawnRejects;
        public string lastWave = "";
        public int lastBudget;
    }

    private static readonly Dictionary<RoomController, LayoutInfo> Infos = new Dictionary<RoomController, LayoutInfo>();
    public static readonly List<string> Log = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Infos.Clear();
        Log.Clear();
    }

    public static void BeginRun()
    {
        Infos.Clear();
        Log.Clear();
        int fixedSeed = GameSettings.FixedSeed;
        RunSeed = fixedSeed != 0 ? fixedSeed : 1 + (System.Environment.TickCount & 0x7fffffff) % 99999;
    }

    public static void SetRunSeed(int seed)
    {
        RunSeed = seed;
    }

    public static int Hash(int a, int b, int c)
    {
        unchecked
        {
            int h = (int)2166136261;
            h = (h ^ a) * 16777619;
            h = (h ^ (b * 73856093)) * 16777619;
            h = (h ^ (c * 19349663)) * 16777619;
            return h & 0x7fffffff;
        }
    }

    public static LayoutInfo GetInfo(RoomController room)
    {
        LayoutInfo info;
        return room != null && Infos.TryGetValue(room, out info) ? info : null;
    }

    public static bool HasLayout(RoomController room)
    {
        return GetInfo(room) != null;
    }

    private static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    // ------------------------------------------------------------------ 1. layout cover

    public static Vector3 ExitPoint(RoomController room)
    {
        return room.transform.position + new Vector3(0f, 0f, room.size.y * 0.5f - 1.2f);
    }

    public static LayoutInfo GenerateLayout(RoomController room, int coverCount)
    {
        float t0 = Time.realtimeSinceStartup;
        LayoutInfo info = new LayoutInfo();
        info.seed = Hash(RunSeed, room.roomNumber, 0);
        info.requested = coverCount;
        Infos[room] = info;

        GameDatabase db = GameDatabase.I;
        GameDatabase.PropSet set = db != null ? db.GetPropSet(room.roomNumber) : null;
        Transform container = room.transform.Find("PCG_Layout");
        if (container == null)
        {
            container = new GameObject("PCG_Layout").transform;
            container.SetParent(room.transform, false);
        }
        ClearContainer(container);

        info.reachBefore = ReachRatio(room);
        if (set == null || set.props == null || set.props.Length == 0 || coverCount <= 0)
        {
            info.valid = true;
            info.reachAfter = info.reachBefore;
            info.milliseconds = (Time.realtimeSinceStartup - t0) * 1000f;
            return info;
        }

        // Generate-and-test (P10): coba sampai 5 kali dengan seed turunan, kalau gagal kosongkan.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            info.attempts = attempt + 1;
            ClearContainer(container);
            info.props.Clear();
            info.halfs.Clear();
            System.Random rng = new System.Random(info.seed + attempt * 7919);
            PlaceProps(room, container, set, coverCount, rng, info);
            Physics.SyncTransforms();

            info.reachAfter = ReachRatio(room);
            bool exitOk = Reachable(room, ExitPoint(room)) && Reachable(room, room.rewardPoint != null ? room.rewardPoint.position : room.transform.position);
            // Validasi: pintu keluar dan titik reward terjangkau, dan tidak ada kantong tertutup baru.
            if (exitOk && info.reachAfter >= info.reachBefore - 0.015f)
            {
                info.valid = true;
                break;
            }
            info.rejectValidation++;
        }

        if (!info.valid)
        {
            ClearContainer(container);
            info.props.Clear();
            info.halfs.Clear();
            Physics.SyncTransforms();
            info.reachAfter = ReachRatio(room);
            info.valid = true;
        }

        info.placed = info.props.Count;
        info.milliseconds = (Time.realtimeSinceStartup - t0) * 1000f;
        string line = string.Format("PCG layout room {0} seed {1}: cover {2}/{3}, attempts {4}, reject lane {5} overlap {6} spacing {7} reward {8} validation {9}, reach {10:0.000} -> {11:0.000}, {12:0.0} ms",
            room.roomNumber, info.seed, info.placed, info.requested, info.attempts, info.rejectDoorLane, info.rejectOverlap, info.rejectSpacing,
            info.rejectReward, info.rejectValidation, info.reachBefore, info.reachAfter, info.milliseconds);
        Log.Add(line);
        AIDirector.Log(line);
        return info;
    }

    private static void ClearContainer(Transform container)
    {
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            GameObject child = container.GetChild(i).gameObject;
            child.SetActive(false);
            if (Application.isPlaying)
                Object.Destroy(child);
            else
                Object.DestroyImmediate(child);
        }
    }

    private static void PlaceProps(RoomController room, Transform container, GameDatabase.PropSet set, int count, System.Random rng, LayoutInfo info)
    {
        float hx = room.size.x * 0.5f;
        float hz = room.size.y * 0.5f;
        Vector3 center = room.transform.position;
        Vector3 rewardLocal = room.rewardPoint != null ? room.rewardPoint.position - center : Vector3.zero;
        List<Vector3> placed = new List<Vector3>();

        int totalWeight = 0;
        for (int i = 0; i < set.props.Length; i++)
            totalWeight += set.Weight(i);

        for (int n = 0; n < count; n++)
        {
            // Weighted random jenis prop (P09).
            int roll = rng.Next(totalWeight);
            int pick = 0;
            for (int i = 0; i < set.props.Length; i++)
            {
                roll -= set.Weight(i);
                if (roll < 0)
                {
                    pick = i;
                    break;
                }
            }
            GameObject prefab = set.props[pick];
            if (prefab == null)
                continue;
            float half = PropHalfExtent(prefab);

            // Controlled randomness: maksimal 30 percobaan per prop (aturan 4 P09).
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float x = Mathf.Round(Range(rng, -hx + 1.8f + half, hx - 1.8f - half) * 2f) * 0.5f;
                float z = Mathf.Round(Range(rng, -hz + 2.2f + half, hz - 2.2f - half) * 2f) * 0.5f;
                Vector3 local = new Vector3(x, 0f, z);
                Vector3 world = center + local;

                // Aturan A: jalur pintu masuk/keluar harus kosong.
                if (!TestIgnorePlacementRules && Mathf.Abs(x) < 2.6f + half && (z < -hz + 5f || z > hz - 5f))
                {
                    info.rejectDoorLane++;
                    continue;
                }
                // Aturan B: area reward (chest / hot spring) di tengah tetap kosong.
                if (!TestIgnorePlacementRules && (local - rewardLocal).Flat().magnitude < 2.4f + half)
                {
                    info.rejectReward++;
                    continue;
                }
                // Aturan C (P09 aturan 2): tidak menabrak obstacle yang sudah ada.
                Vector3 box = TestIgnorePlacementRules ? new Vector3(half, 0.5f, half) : new Vector3(half + 0.7f, 0.5f, half + 0.7f);
                if (Physics.CheckBox(world + Vector3.up * 0.6f, box, Quaternion.identity, Layers.ObstacleMask, QueryTriggerInteraction.Ignore))
                {
                    info.rejectOverlap++;
                    continue;
                }
                // Aturan D (P09 aturan 3): jarak minimum antar prop procedural.
                bool tooClose = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    if (!TestIgnorePlacementRules && (placed[i] - local).Flat().magnitude < 2.6f + half)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    info.rejectSpacing++;
                    continue;
                }

                float yaw = rng.Next(4) * 90f + Range(rng, -12f, 12f);
                GameObject go = Object.Instantiate(prefab, world, Quaternion.Euler(0f, yaw, 0f), container);
                go.name = prefab.name;
                Physics.SyncTransforms();
                placed.Add(local);
                info.props.Add(go.transform);
                info.halfs.Add(half);
                break;
            }
        }
    }

    public static float PropHalfExtent(GameObject prefab)
    {
        float half = 0f;
        foreach (BoxCollider bc in prefab.GetComponentsInChildren<BoxCollider>(true))
        {
            Vector3 c = bc.transform.TransformPoint(bc.center) - prefab.transform.position;
            Vector3 s = Vector3.Scale(bc.size, bc.transform.lossyScale) * 0.5f;
            half = Mathf.Max(half, Mathf.Abs(c.x) + s.x, Mathf.Abs(c.z) + s.z);
        }
        return half > 0f ? half : 0.6f;
    }

    private static NavGrid TempGrid(RoomController room)
    {
        NavGrid g = new NavGrid(room.transform.position, room.size, 0.5f);
        g.Build(0.4f);
        return g;
    }

    // Persentase sel walkable yang terjangkau dari pintu masuk (1.0 = tidak ada kantong tertutup).
    public static float ReachRatio(RoomController room)
    {
        NavGrid g = TempGrid(room);
        bool[] visited = new bool[g.CellCount];
        int reach = g.FloodFill(room.EntryPoint, visited);
        int total = g.WalkableCount;
        return total > 0 ? reach / (float)total : 0f;
    }

    public static bool Reachable(RoomController room, Vector3 target)
    {
        NavGrid g = TempGrid(room);
        bool[] visited = new bool[g.CellCount];
        g.FloodFill(room.EntryPoint, visited);
        int idx = g.CellIndex(target);
        if (visited[idx])
            return true;
        // Titik tepat di atas obstacle dekorasi: cek tetangga terdekat.
        for (int dz = -2; dz <= 2; dz++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int j = g.CellIndex(target + new Vector3(dx * 0.5f, 0f, dz * 0.5f));
                if (visited[j])
                    return true;
            }
        return false;
    }

    // ------------------------------------------------------------------ 2. komposisi gelombang

    public static int BudgetFor(RoomController room, int waveIndex, float multiplier)
    {
        RoomPool pool = Pools[room.roomNumber];
        int baseBudget = pool.baseBudget[Mathf.Clamp(waveIndex, 0, pool.baseBudget.Length - 1)];
        int minCost = int.MaxValue;
        foreach (EnemyOption o in pool.options)
            if (o.type == pool.signature) minCost = o.cost;
        return Mathf.Max(minCost * pool.signatureMin, Mathf.RoundToInt(baseBudget * multiplier));
    }

    public static Wave GenerateWave(RoomController room, int waveIndex, float budgetMultiplier, out string summary)
    {
        RoomPool pool = Pools[room.roomNumber];
        int budget = BudgetFor(room, waveIndex, budgetMultiplier);
        System.Random rng = new System.Random(Hash(RunSeed, room.roomNumber, 100 + waveIndex));

        Dictionary<EnemyType, int> counts = new Dictionary<EnemyType, int>();
        foreach (EnemyOption o in pool.options)
            counts[o.type] = 0;

        int remaining = budget;
        int total = 0;

        // Constraint: setiap gelombang wajib memuat musuh khas ruangan (teknik AI ruangan itu).
        EnemyOption sig = null;
        foreach (EnemyOption o in pool.options)
            if (o.type == pool.signature) sig = o;
        for (int i = 0; i < pool.signatureMin && remaining >= sig.cost; i++)
        {
            counts[sig.type]++;
            remaining -= sig.cost;
            total++;
        }

        // Sisa budget: weighted random di antara jenis yang masih muat dan belum mencapai batas.
        List<EnemyOption> candidates = new List<EnemyOption>();
        while (total < MaxEnemiesPerWave)
        {
            candidates.Clear();
            int weightSum = 0;
            foreach (EnemyOption o in pool.options)
            {
                if (o.cost <= remaining && counts[o.type] < o.max)
                {
                    candidates.Add(o);
                    weightSum += o.weight;
                }
            }
            if (candidates.Count == 0)
                break;

            int roll = rng.Next(weightSum);
            EnemyOption chosen = candidates[0];
            foreach (EnemyOption o in candidates)
            {
                roll -= o.weight;
                if (roll < 0)
                {
                    chosen = o;
                    break;
                }
            }
            counts[chosen.type]++;
            remaining -= chosen.cost;
            total++;
        }

        List<SpawnEntry> entries = new List<SpawnEntry>();
        summary = "";
        foreach (EnemyOption o in pool.options)
        {
            int c = counts[o.type];
            if (c <= 0)
                continue;
            SpawnEntry e = new SpawnEntry();
            e.type = o.type;
            e.count = c;
            entries.Add(e);
            summary += (summary.Length > 0 ? ", " : "") + ShortName(o.type) + " x" + c;
        }

        Wave wave = new Wave();
        wave.entries = entries.ToArray();

        LayoutInfo info = GetInfo(room);
        if (info != null)
        {
            info.lastBudget = budget;
            info.lastWave = summary;
        }
        string line = string.Format("PCG wave room {0} wave {1}: budget {2} (x{3:0.00}) -> {4} (used {5}, {6} enemies)",
            room.roomNumber, waveIndex + 1, budget, budgetMultiplier, summary, budget - remaining, total);
        Log.Add(line);
        AIDirector.Log(line);
        return wave;
    }

    public static string ShortName(EnemyType t)
    {
        switch (t)
        {
            case EnemyType.SlimeSmall: return "Slime";
            case EnemyType.SlimeBig: return "BigSlime";
            case EnemyType.SkeletonWarrior: return "Skeleton";
            case EnemyType.SkeletonArcher: return "Archer";
            case EnemyType.Wizard: return "Wizard";
            case EnemyType.Bat: return "Bat";
            default: return t.ToString();
        }
    }

    // ------------------------------------------------------------------ 3. titik spawn

    private static bool[] spawnVisited;

    public static List<Vector3> PickSpawnPoints(RoomController room, int count, int waveIndex, float minPlayerDistance)
    {
        List<Vector3> result = new List<Vector3>();
        NavGrid g = room.Grid;
        Vector3 player = PlayerController.I != null ? PlayerController.I.transform.position : room.EntryPoint;
        System.Random rng = new System.Random(Hash(RunSeed, room.roomNumber, 200 + waveIndex));

        if (spawnVisited == null || spawnVisited.Length != g.CellCount)
            spawnVisited = new bool[g.CellCount];
        g.FloodFill(player, spawnVisited);

        LayoutInfo info = GetInfo(room);
        if (info != null)
        {
            info.lastSpawns.Clear();
            info.spawnRejects = 0;
        }

        float minDist = minPlayerDistance;
        for (int n = 0; n < count; n++)
        {
            bool found = false;
            Vector3 best = room.transform.position;
            float bestScore = float.MinValue;
            for (int attempt = 0; attempt < 60 && !found; attempt++)
            {
                if (attempt == 40)
                    minDist *= 0.6f; // relaksasi jika ruangan sempit
                int x = rng.Next(g.Width);
                int y = rng.Next(g.Height);
                Vector3 p = g.CellCenter(x, y);
                bool ok = g.IsWalkable(x, y) && spawnVisited[y * g.Width + x] && room.Contains(p, 1.4f);
                float d = CapyMath.FlatDistance(p, player);
                if (ok)
                {
                    float score = Mathf.Min(d, 9f);
                    foreach (Vector3 u in result)
                        if (CapyMath.FlatDistance(u, p) < 1.7f) { ok = false; score -= 10f; }
                    if (score > bestScore) { bestScore = score; best = p; }
                    if (d < minDist) ok = false;
                }
                if (ok)
                {
                    result.Add(p);
                    found = true;
                }
                else if (info != null)
                {
                    info.spawnRejects++;
                }
            }
            if (!found)
                result.Add(best);
        }

        if (info != null)
            info.lastSpawns.AddRange(result);
        return result;
    }

    // ------------------------------------------------------------------ AI Vision (V)

    public static void DrawDebug(RoomController room)
    {
        LayoutInfo info = GetInfo(room);
        if (info == null)
            return;

        Color propColor = new Color(0.35f, 1f, 0.55f, 0.9f);
        for (int i = 0; i < info.props.Count; i++)
        {
            Transform t = info.props[i];
            if (t == null)
                continue;
            float h = info.halfs[i] + 0.15f;
            Vector3 c = t.position + Vector3.up * 0.08f;
            Vector3 a = c + new Vector3(-h, 0f, -h), b = c + new Vector3(h, 0f, -h), d = c + new Vector3(h, 0f, h), e = c + new Vector3(-h, 0f, h);
            AIDebugDraw.Line(a, b, propColor, 0.07f);
            AIDebugDraw.Line(b, d, propColor, 0.07f);
            AIDebugDraw.Line(d, e, propColor, 0.07f);
            AIDebugDraw.Line(e, a, propColor, 0.07f);
        }

        // Jalur pintu yang dijaga tetap kosong (aturan A).
        Color lane = new Color(1f, 0.9f, 0.3f, 0.55f);
        Vector3 rc = room.transform.position + Vector3.up * 0.07f;
        float hz = room.size.y * 0.5f;
        DrawRect(rc + new Vector3(0f, 0f, -hz + 2.5f), 2.6f, 2.5f, lane);
        DrawRect(rc + new Vector3(0f, 0f, hz - 2.5f), 2.6f, 2.5f, lane);

        Color spawn = new Color(0.8f, 0.45f, 1f, 0.9f);
        foreach (Vector3 p in info.lastSpawns)
        {
            AIDebugDraw.Circle(p + Vector3.up * 0.1f, 0.45f, spawn, 0.06f, 16);
            AIDebugDraw.Line(p + new Vector3(-0.3f, 0.1f, 0f), p + new Vector3(0.3f, 0.1f, 0f), spawn, 0.05f);
        }

        if (PlayerController.I != null && AIDirector.I != null && room.State == RoomController.RoomState.Active)
            AIDebugDraw.Circle(PlayerController.I.transform.position + Vector3.up * 0.1f, AIDirector.I.MinSpawnDistance, new Color(0.8f, 0.45f, 1f, 0.35f), 0.05f, 48);
    }

    private static void DrawRect(Vector3 c, float hx, float hz, Color color)
    {
        Vector3 a = c + new Vector3(-hx, 0f, -hz), b = c + new Vector3(hx, 0f, -hz), d = c + new Vector3(hx, 0f, hz), e = c + new Vector3(-hx, 0f, hz);
        AIDebugDraw.Line(a, b, color, 0.05f);
        AIDebugDraw.Line(b, d, color, 0.05f);
        AIDebugDraw.Line(d, e, color, 0.05f);
        AIDebugDraw.Line(e, a, color, 0.05f);
    }
}
