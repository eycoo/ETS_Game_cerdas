using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpawnEntry
{
    public EnemyType type;
    public int count = 1;
}

[System.Serializable]
public class Wave
{
    public SpawnEntry[] entries;
}

public enum RoomReward
{
    None,
    Chest,
    HotSpring
}

// Satu ruangan dungeon. Saat Capy masuk: pintu tertutup, musuh muncul per gelombang,
// dan setelah semua kalah pintu keluar terbuka (pola Archero / Binding of Isaac).
public class RoomController : MonoBehaviour
{
    public enum RoomState
    {
        Waiting,
        Active,
        Cleared
    }

    [Header("Info")]
    public int roomNumber = 1;
    public string roomName = "Room";
    public string subtitle = "";
    public string aiTopic = "";
    public Color themeColor = Color.white;
    public Vector2 size = new Vector2(20f, 16f);
    public bool isBossRoom;
    public bool isSafeRoom;
    // AI Test Lab: arena uji otomatis, tidak memicu gelombang.
    public bool testRoom;
    public float healthMultiplier = 1f;
    public float damageMultiplier = 1f;

    [Header("Links")]
    public Door entryDoor;
    public Door exitDoor;
    public Transform[] spawnPoints;
    public Transform rewardPoint;
    public GameObject exitGuide;
    public GolemBossAI boss;

    [Header("Waves")]
    public Wave[] waves;
    public RoomReward reward;

    // Jika true, ruangan selesai setelah gelombang yang sedang berjalan (dipakai demo/video).
    public bool skipRemainingWaves;

    public RoomState State { get; private set; } = RoomState.Waiting;
    public NavGrid Grid { get; private set; }
    public int AliveCount => alive.Count;
    public int WaveIndex { get; private set; }
    // Jumlah wave dikunci saat ruangan aktif: desain + wave tambahan PCG (stance Aggressive).
    public int WaveCount => plannedWaves > 0 ? plannedWaves : (waves != null ? waves.Length : 0);
    // PCG bisa dimatikan dari GameSettings (eksperimen PCG ON vs OFF): wave desain ETS, tanpa cover.
    public bool UsesPCG => GameSettings.ProceduralRooms && !isSafeRoom && !isBossRoom && !testRoom;
    public Vector3 EntryPoint => transform.position + new Vector3(0f, 0f, -size.y * 0.5f + 1.2f);

    // PCG (EAS): hasil layout cover terakhir, komposisi wave terakhir, dan titik spawn untuk debug V.
    public RoomGenerator.Result Layout { get; private set; }
    public string LastWaveInfo { get; private set; } = "";
    public int LastWaveBudget { get; private set; }

    private readonly List<EnemyBase> alive = new List<EnemyBase>();
    private readonly List<Vector3> lastSpawns = new List<Vector3>();
    private Vector3 lastSpawnOrigin;
    private float lastSpawnRadius;
    private int pendingSpawns;
    private int plannedWaves;

    public static readonly Color PortalColor = new Color(0.7f, 0.4f, 1f);

    private void Awake()
    {
        Grid = new NavGrid(transform.position, size, 0.5f);
        if (exitGuide != null)
            exitGuide.SetActive(false);
    }

    private void Start()
    {
        if (isSafeRoom)
        {
            State = RoomState.Cleared;
            if (exitDoor != null)
                exitDoor.Open();
            if (exitGuide != null)
                exitGuide.SetActive(true);
        }
        else if (UsesPCG)
        {
            GenerateLayout();
        }
    }

    // Menyusun ulang cover ruangan ini memakai difficulty saat ini (dipanggil di awal run dan
    // saat ruangan sebelumnya selesai, sehingga DDA mengatur jumlah cover ruangan berikutnya).
    public void GenerateLayout()
    {
        if (State != RoomState.Waiting || !UsesPCG)
            return;
        AIDirector.Ensure();
        int seed = RoomGenerator.Hash(AIDirector.I.RunSeed, roomNumber);
        Layout = RoomGenerator.Generate(this, seed, DifficultyParams.CoverCount);
        AIDirector.I.Log(string.Format("PCG R{0} seed {1}: cover {2}/{3}, percobaan {4}, ditolak BFS {5}{6}, {7:0.0} ms",
            roomNumber, seed, Layout.placed, Layout.requested, Layout.attempts, Layout.rejectedByBfs, Layout.fallback ? " (fallback)" : "", Layout.milliseconds));
    }

    // Dipanggil AIDebugDraw (AI Vision / V) untuk ruangan yang sedang ditempati.
    public void DrawPCGDebug()
    {
        if (UsesPCG)
            RoomGenerator.DrawDebug(this, Layout, lastSpawns, lastSpawnOrigin, lastSpawnRadius);
    }

    public bool Contains(Vector3 p, float margin)
    {
        Vector3 c = transform.position;
        return Mathf.Abs(p.x - c.x) <= size.x * 0.5f - margin && Mathf.Abs(p.z - c.z) <= size.y * 0.5f - margin;
    }

    public Vector3 ClampInside(Vector3 p, float margin)
    {
        Vector3 c = transform.position;
        float hx = Mathf.Max(0.1f, size.x * 0.5f - margin);
        float hz = Mathf.Max(0.1f, size.y * 0.5f - margin);
        p.x = Mathf.Clamp(p.x, c.x - hx, c.x + hx);
        p.z = Mathf.Clamp(p.z, c.z - hz, c.z + hz);
        return p;
    }

    private void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || PlayerController.I == null)
            return;

        if (Contains(PlayerController.I.transform.position, 0f) && gm.CurrentRoom != this && State != RoomState.Waiting)
            gm.OnRoomEntered(this);

        if (State != RoomState.Waiting || !gm.IsPlaying || isSafeRoom || testRoom)
            return;

        if (Contains(PlayerController.I.transform.position, 1.6f))
            Activate();
    }

    private void Activate()
    {
        State = RoomState.Active;
        GameManager.I.OnRoomEntered(this);
        if (entryDoor != null)
            entryDoor.Close();
        if (exitDoor != null)
            exitDoor.Close();
        Grid.Build(0.4f);

        if (isBossRoom)
            StartCoroutine(BossRoutine());
        else
            StartCoroutine(WaveRoutine());
    }

    // AI Test Lab: ruangan aktif dan grid A* dibangun, tanpa gelombang musuh.
    public void ActivateForTest()
    {
        State = RoomState.Active;
        GameManager.I.OnRoomEntered(this);
        Grid.Build(0.4f);
    }

    private IEnumerator WaveRoutine()
    {
        GameUI.I.ShowBanner("ROOM " + roomNumber + "   " + roomName.ToUpper(), "", themeColor, 2.4f);
        yield return new WaitForSeconds(1.1f);

        AIDirector.Ensure();
        AIDirector director = AIDirector.I;
        bool pcg = UsesPCG;
        // DDA -> PCG: stance saat masuk ruangan menentukan jumlah wave (Aggressive +1 wave).
        TacticStance entryStance = TacticsDirector.Stance;
        int baseWaves = waves != null ? waves.Length : 0;
        plannedWaves = baseWaves + (pcg ? WaveComposer.ExtraWaves(entryStance) : 0);
        if (pcg && plannedWaves > baseWaves)
            director.Log(string.Format("PCG R{0}: stance {1} -> {2} wave (+{3} wave tambahan)", roomNumber, entryStance, plannedWaves, plannedWaves - baseWaves));

        for (WaveIndex = 0; WaveIndex < WaveCount; WaveIndex++)
        {
            System.Random rng = new System.Random(RoomGenerator.Hash(director.RunSeed, roomNumber, WaveIndex + 1));
            if (WaveIndex > 0)
            {
                GameUI.I.ShowToast("WAVE " + (WaveIndex + 1) + " / " + WaveCount, themeColor);
                // PCG resource: yuzu diletakkan di antara wave sesuai stance DDA.
                if (pcg)
                {
                    PlayerHealth hp = PlayerController.I.Health;
                    int heal = LootGenerator.HealCount(TacticsDirector.Stance, hp.Max > 0f ? hp.Current / hp.Max : 1f);
                    List<Vector3> loot = LootGenerator.Place(this, PlayerController.I.transform.position, heal, rng);
                    if (heal > 0)
                        director.Log(string.Format("PCG R{0} W{1}: resource {2}/{3} yuzu ({4})", roomNumber, WaveIndex + 1, loot.Count, heal, TacticsDirector.Stance));
                }
                // DDA -> spawn timing: jeda antar-wave dari D (PCG OFF tetap 0.9 detik seperti ETS).
                float gap = pcg ? DifficultyParams.WaveGap : 0.9f;
                if (pcg)
                    director.Log(string.Format("PCG R{0} W{1}: jeda wave {2:0.0}s, portal {3:0.00}s (D {4:0.00})", roomNumber, WaveIndex + 1, gap, DifficultyParams.SpawnTelegraph, DifficultyParams.D));
                yield return new WaitForSeconds(gap);
            }

            List<EnemyType> types;
            if (pcg)
            {
                // PCG wave: komposisi dari budget = base x D, pool ikut stance (D terbaru dari AI Director).
                int budget, spent;
                TacticStance stance = TacticsDirector.Stance;
                types = WaveComposer.Compose(roomNumber, waves, WaveIndex, DifficultyParams.WaveBudget, stance, rng, out budget, out spent);
                LastWaveBudget = budget;
                LastWaveInfo = WaveComposer.Describe(types);
                director.Log(string.Format("PCG R{0} W{1}: budget {2} (base {3} x D {4:0.00}, {5}) -> {6}", roomNumber, WaveIndex + 1, budget,
                    WaveComposer.BaseBudget(waves, WaveIndex), DifficultyParams.D, stance, LastWaveInfo));
            }
            else
            {
                types = DesignWave(waves[WaveIndex]);
                LastWaveBudget = WaveComposer.BaseBudget(waves[WaveIndex]);
                LastWaveInfo = WaveComposer.Describe(types) + "  (desain, PCG OFF)";
            }

            int threat = 0;
            foreach (EnemyType t in types)
                threat += WaveComposer.Cost(t);
            director.BeginWindow(roomNumber, WaveIndex, threat, types.Count);
            yield return StartCoroutine(SpawnWave(types, pcg ? rng : null));
            while (alive.Count > 0 || pendingSpawns > 0)
            {
                alive.RemoveAll(e => e == null);
                yield return null;
            }
            director.EndWindow();
            if (skipRemainingWaves)
                break;
        }

        yield return new WaitForSeconds(0.35f);
        Clear();
    }

    private static List<EnemyType> DesignWave(Wave wave)
    {
        List<EnemyType> types = new List<EnemyType>();
        foreach (SpawnEntry entry in wave.entries)
        {
            for (int i = 0; i < entry.count; i++)
                types.Add(entry.type);
        }
        return types;
    }

    // rng null = PCG OFF: titik spawn rancangan (spawnPoints) seperti versi ETS.
    private IEnumerator SpawnWave(List<EnemyType> types, System.Random rng)
    {
        // PCG spawn: sel acak NavGrid yang walkable, terjangkau dari pemain, dan >= MinSpawnDistance.
        Vector3 player = PlayerController.I.transform.position;
        bool[] reachable = rng != null ? Grid.FloodFill(player) : null;
        lastSpawns.Clear();
        lastSpawnOrigin = player;
        lastSpawnRadius = DifficultyParams.MinSpawnDistance;

        // DDA -> spawn timing: lama portal terlihat sebelum musuh muncul (PCG OFF tetap 0.75 detik).
        float telegraph = rng != null ? DifficultyParams.SpawnTelegraph : 0.75f;
        List<Vector3> positions = new List<Vector3>();
        foreach (EnemyType type in types)
        {
            Vector3 pos;
            if (rng == null || !RoomGenerator.PickSpawnPoint(this, reachable, player, lastSpawnRadius, positions, rng, out pos))
                pos = PickSpawnPoint(positions);
            positions.Add(pos);
            lastSpawns.Add(pos);
            Telegraph.Spawn(pos, 0.95f, telegraph, PortalColor);
            pendingSpawns++;
        }
        AudioManager.Sfx("spawn", 0.55f);

        yield return new WaitForSeconds(telegraph);

        for (int i = 0; i < types.Count; i++)
        {
            GameObject prefab = GameDatabase.I.GetEnemy(types[i]);
            pendingSpawns--;
            if (prefab == null)
                continue;

            Vector3 pos = positions[i];
            if (types[i] == EnemyType.Bat)
                pos.y = 1.5f;
            Quaternion rot = Quaternion.LookRotation(CapyMath.DirectionTo(pos, PlayerController.I.transform.position));
            GameObject go = Instantiate(prefab, pos, Quaternion.identity);
            EnemyBase e = go.GetComponent<EnemyBase>();
            RegisterEnemy(e);
            Transform visual = go.transform.Find("Visual");
            if (visual != null)
                visual.rotation = rot;
            VFX.Poof(positions[i] + Vector3.up * 0.4f, PortalColor.WithAlpha(0.6f), 6, 0.8f);
            yield return new WaitForSeconds(0.04f);
        }
    }

    private Vector3 PickSpawnPoint(List<Vector3> used)
    {
        Vector3 player = PlayerController.I.transform.position;
        Vector3 best = transform.position;
        float bestScore = float.MinValue;

        if (spawnPoints != null)
        {
            foreach (Transform sp in spawnPoints)
            {
                if (sp == null)
                    continue;
                Vector3 p = sp.position + new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.8f, 0.8f));
                if (!Grid.IsWalkable(p))
                    p = sp.position;

                float score = Mathf.Min(CapyMath.FlatDistance(p, player), 9f) + Random.Range(0f, 3f);
                foreach (Vector3 u in used)
                {
                    if (CapyMath.FlatDistance(u, p) < 1.6f)
                        score -= 10f;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
        }

        best.y = 0f;
        return best;
    }

    public void RegisterEnemy(EnemyBase e)
    {
        if (e == null)
            return;
        e.Room = this;
        // DDA: stat musuh ikut difficulty (HP x D, damage x Lerp(1,D,0.5), speed x Lerp(1,D,0.25)),
        // dan parameter Game AI (cooldown, jarak pandang) diatur di ApplyDirector.
        // Boss Golem sengaja TIDAK diskalakan: klimaks dengan tantangan tetap (seperti desain progress #1).
        float ddaHp = e.IsBoss ? 1f : DifficultyParams.EnemyHealth;
        float ddaDmg = e.IsBoss ? 1f : DifficultyParams.EnemyDamage;
        float hp = (e.IsBoss ? 1f : healthMultiplier) * GameSettings.EnemyHealthMultiplier * ddaHp;
        float dmg = (e.IsBoss ? 1f : damageMultiplier) * GameSettings.EnemyDamageMultiplier * ddaDmg;
        e.ApplyRoomScaling(hp, dmg);
        if (!e.IsBoss)
            e.ApplyDirector(DifficultyParams.EnemySpeed, DifficultyParams.CooldownDivisor, DifficultyParams.SightMultiplier);
        if (!alive.Contains(e))
            alive.Add(e);
    }

    public void OnEnemyDied(EnemyBase e)
    {
        alive.Remove(e);
    }

    private void Clear()
    {
        State = RoomState.Cleared;
        if (exitDoor != null)
            exitDoor.Open();
        if (exitGuide != null)
            exitGuide.SetActive(true);

        XPGem.CollectAll();
        GameUI.I.ShowToast("ROOM CLEARED!", new Color(0.55f, 1f, 0.6f), true);
        AudioManager.Sfx("room_clear", 0.9f);
        GameManager.I.OnRoomCleared(this);
        SpawnReward();

        // DDA -> PCG: ruangan berikutnya disusun ulang dengan jumlah cover sesuai difficulty terbaru.
        foreach (RoomController next in GameManager.I.Rooms)
        {
            if (next != null && next.roomNumber == roomNumber + 1)
                next.GenerateLayout();
        }
    }

    private void SpawnReward()
    {
        GameDatabase db = GameDatabase.I;
        Vector3 pos = rewardPoint != null ? rewardPoint.position : transform.position;
        GameObject prefab = null;
        if (reward == RoomReward.Chest) prefab = db.chest;
        if (reward == RoomReward.HotSpring) prefab = db.hotSpring;
        if (prefab == null)
            return;

        Instantiate(prefab, pos, Quaternion.Euler(0f, 180f, 0f));
        VFX.Poof(pos + Vector3.up * 0.5f, new Color(1f, 1f, 1f, 0.7f), 16, 1.2f);
        VFX.Sparkle(pos + Vector3.up, new Color(1f, 0.85f, 0.35f), 24);
    }

    private IEnumerator BossRoutine()
    {
        GameManager gm = GameManager.I;
        gm.BeginCutscene();
        AudioManager.Music(MusicTrack.None, 0.8f);
        GameUI.I.SetCinematicBars(true);
        yield return new WaitForSeconds(0.6f);

        if (boss != null)
        {
            CameraRig.I.Focus(boss.transform.position + Vector3.forward * 0.5f, -7f);
            yield return new WaitForSeconds(1.0f);
            RegisterEnemy(boss);
            gm.Boss = boss;
            yield return StartCoroutine(boss.WakeUp());
            GameUI.I.ShowBossTitle("GOLEM KING", "Guardian of the Golden Yuzu");
            AudioManager.Music(MusicTrack.Boss, 0.4f);
            yield return new WaitForSeconds(1.8f);
        }

        CameraRig.I.ReleaseFocus();
        GameUI.I.SetCinematicBars(false);
        if (boss != null)
            GameUI.I.ShowBossBar(boss);
        gm.EndCutscene();

        while (boss != null && boss.IsAlive)
            yield return null;

        State = RoomState.Cleared;
        gm.OnRoomCleared(this);
        if (exitGuide != null)
            exitGuide.SetActive(true);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.6f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.05f, new Vector3(size.x, 0.1f, size.y));
    }
}
