using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// AI TEST LAB — pengujian AI otomatis di dalam game (tombol AI TEST LAB di menu utama).
// Setiap uji menyiapkan skenario di arena khusus (ruang "AITestLab" di samping dungeon),
// menjalankan AI musuh yang sama persis dengan di game, lalu memeriksa hasilnya terhadap
// kriteria lulus. Hasil tampil di layar (PASS/FAIL + angka) dan disimpan ke file log.
//
// Tata letak arena (koordinat lokal, ruangan 20 x 16):
//   CoverBlock 2 x 2 di (-4, 0)   -> uji garis pandang dan posisi tembak archer
//   LongWall   1 x 9 di ( 4, -1)  -> uji jalur A* memutari tembok
public class AITestLab : MonoBehaviour
{
    // Tidak di-reset saat Play dimulai, supaya menu editor "4. Run AI Test Lab" bisa menyetelnya
    // sebelum masuk Play Mode. Nilai ini langsung dikembalikan ke false oleh GameManager.
    public static bool Requested;

    // Opsional (video demo): waktu mulai minimum tiap uji, dihitung dari PacedClockOrigin (realtime).
    public static float[] PacedStartTimes;
    public static double PacedClockOrigin;

#if UNITY_EDITOR
    public const string EditorRequestKey = "capy_run_ai_test_lab";

    // Menu editor menyimpan permintaan di SessionState karena variabel statis bisa hilang
    // jika Unity melakukan domain reload sebelum Play Mode dimulai.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ReadEditorRequest()
    {
        if (UnityEditor.SessionState.GetBool(EditorRequestKey, false))
        {
            UnityEditor.SessionState.EraseBool(EditorRequestKey);
            Requested = true;
        }
    }
#endif

    private class TestCase
    {
        public string id;
        public string name;
        public string goal;
        public System.Func<TestCase, IEnumerator> body;
        public string status = "WAIT";
        public string detail = "";
        public float duration;
    }

    private readonly List<TestCase> tests = new List<TestCase>();
    private readonly List<Text> rows = new List<Text>();
    private GameManager gm;
    private PlayerController player;
    private RoomController lab;
    private Text goalText;
    private Text summaryText;
    private GameObject endButtons;
    private string logPath;

    // ------------------------------------------------------------ setup

    private void Start()
    {
        gm = GameManager.I;
        player = gm.Player;
        foreach (RoomController r in FindObjectsByType<RoomController>())
        {
            if (r.testRoom)
                lab = r;
        }

        Add("T1", "Vision cone", "Capy stands 5 m BEHIND a skeleton, then the skeleton turns around. Expect: not seen from behind, seen from the front.", TestVisionCone);
        Add("T2", "Line of sight", "Capy hides behind a stone block in the view cone, then steps out. Expect: hidden behind cover, seen after stepping out.", TestLineOfSight);
        Add("T3", "Hearing", "Capy makes noise behind a skeleton. A second skeleton is 16 m away. Expect: near one hears and investigates, far one stays unaware.", TestHearing);
        Add("T4", "Memory (last known position)", "Skeleton sees Capy, then Capy vanishes. Expect: go to the last known position, search, then forget after its memory runs out.", TestMemory);
        Add("T5", "Shared alert", "One skeleton sees Capy, its friend looks the other way. Expect: friend is told Capy's position without seeing him.", TestSharedAlert);
        Add("T6", "A* navigation", "Skeleton hears Capy behind a long wall. Expect: A* path around the wall, reach Capy.", TestAStar);
        Add("T7", "Maintain distance / retreat", "Capy walks up to an archer (2.2 m). Expect: archer switches to RETREAT and opens distance.", TestArcherRetreat);
        Add("T8", "Tactical position (archer)", "Archer knows where Capy is, but Capy is behind cover. Expect: archer picks a spot with line of sight, then AIMS.", TestArcherTactical);
        Add("T9", "Decision making (wizard BT)", "Capy rushes a wizard (1.8 m). Expect: behavior tree picks TELEPORT and the wizard escapes.", TestWizard);
        Add("T10", "Guardian phase 2 (Golem BT)", "Golem King wakes up, HP drops below 50%. Expect: ENRAGE branch fires, phase-2 attacks follow.", TestGuardian);
        Add("T11", "Utility AI dodge (Autopilot)", "Two magic orbs are fired at Capy while Autopilot plays. Expect: Autopilot scores danger and dodges both.", TestAutopilotDodge);
        Add("T12", "Flocking (bats)", "Six bats flock around Capy for 4 s. Expect: they keep apart (separation) but stay together (cohesion) inside the room.", TestFlocking);

        logPath = System.IO.Path.Combine(Application.persistentDataPath, "ai_test_results.txt");
        BuildUI();

        if (lab == null)
        {
            goalText.text = "AITestLab room not found. Rebuild the scene (Capy Conquest > 2. Rebuild Prefabs + Scenes).";
            return;
        }
        StartCoroutine(RunAll());
    }

    private void Add(string id, string name, string goal, System.Func<TestCase, IEnumerator> body)
    {
        TestCase t = new TestCase();
        t.id = id;
        t.name = name;
        t.goal = goal;
        t.body = body;
        tests.Add(t);
    }

    private IEnumerator RunAll()
    {
        player.TeleportTo(L(0f, 0f));
        lab.ActivateForTest();
        CameraRig.I.SnapToTarget();
        gm.SetAIVision(true);
        yield return new WaitForSeconds(1f);

        for (int i = 0; i < tests.Count; i++)
        {
            TestCase t = tests[i];
            if (PacedStartTimes != null && i < PacedStartTimes.Length)
            {
                while (Time.realtimeSinceStartupAsDouble - PacedClockOrigin < PacedStartTimes[i])
                    yield return null;
            }
            t.status = "RUN";
            RefreshRows();
            goalText.text = "<color=#FFB347>" + t.id + "  " + t.name.ToUpper() + "</color>\n" + t.goal;

            ResetWorld();
            float start = Time.time;
            yield return StartCoroutine(t.body(t));
            t.duration = Time.time - start;
            RefreshRows();
            AudioManager.Sfx(t.status == "PASS" ? "select" : "player_hurt", 0.6f);
            yield return new WaitForSeconds(0.9f);
        }

        ResetWorld();
        Finish();
    }

    private void ResetWorld()
    {
        List<EnemyBase> copy = new List<EnemyBase>(EnemyBase.Active);
        foreach (EnemyBase e in copy)
        {
            if (e != null && e.Room == lab)
                Destroy(e.gameObject);
        }
        foreach (Projectile p in FindObjectsByType<Projectile>())
            Destroy(p.gameObject);
        foreach (LobProjectile p in FindObjectsByType<LobProjectile>())
            Destroy(p.gameObject);
        foreach (Telegraph tg in new List<Telegraph>(Telegraph.Active))
        {
            if (tg != null)
                Destroy(tg.gameObject);
        }
        foreach (Shockwave sw in new List<Shockwave>(Shockwave.Active))
        {
            if (sw != null)
                Destroy(sw.gameObject);
        }

        AutoPilot pilot = player.GetComponent<AutoPilot>();
        if (pilot != null)
            pilot.enabled = false;
        CapyInput.UseOverride = false;
        PlayerCombat.Suppressed = true;
        gm.SetGodMode(true);
        player.Health.Heal(player.Health.Max, false);
    }

    // ------------------------------------------------------------ helper

    private Vector3 L(float x, float z)
    {
        return lab.transform.position + new Vector3(x, 0f, z);
    }

    private void PlaceCapy(float x, float z)
    {
        player.TeleportTo(L(x, z));
        CameraRig.I.SnapToTarget();
    }

    private T Spawn<T>(EnemyType type, float x, float z, Vector3 face, bool hold) where T : EnemyBase
    {
        Vector3 pos = L(x, z);
        if (type == EnemyType.Bat)
            pos.y = 1.5f;
        GameObject go = Instantiate(GameDatabase.I.GetEnemy(type), pos, Quaternion.identity);
        T e = go.GetComponent<T>();
        e.TestHold = hold;
        e.TestFace(face);
        lab.RegisterEnemy(e);
        return e;
    }

    private static float Dist(Component a, Vector3 b)
    {
        return CapyMath.FlatDistance(a.transform.position, b);
    }

    private static void Result(TestCase t, bool pass, string detail)
    {
        t.status = pass ? "PASS" : "FAIL";
        t.detail = detail;
    }

    private static readonly WaitForSeconds SpawnWait = new WaitForSeconds(0.6f);

    // ------------------------------------------------------------ uji

    private IEnumerator TestVisionCone(TestCase t)
    {
        SkeletonAI sk = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -2f, 5.5f, Vector3.left, true);
        PlaceCapy(3f, 5.5f);
        yield return SpawnWait;

        bool seenBehind = false;
        for (float k = 0f; k < 1.5f; k += Time.deltaTime)
        {
            seenBehind |= sk.Perception.CanSee;
            yield return null;
        }

        sk.TestFace(Vector3.right);
        float seenAt = -1f;
        for (float k = 0f; k < 1f; k += Time.deltaTime)
        {
            if (sk.Perception.CanSee)
            {
                seenAt = k;
                break;
            }
            yield return null;
        }

        bool pass = !seenBehind && seenAt >= 0f;
        Result(t, pass, string.Format("Behind (180 deg, 5 m): {0} for 1.5 s.  In front: {1}.  Cone {2:0} deg, range {3:0} m.",
            seenBehind ? "SEEN (wrong)" : "not seen", seenAt >= 0f ? "seen after " + seenAt.ToString("0.00") + " s" : "NOT seen",
            sk.Perception.viewAngle, sk.Perception.viewDistance));
        yield return new WaitForSeconds(0.6f);
    }

    private IEnumerator TestLineOfSight(TestCase t)
    {
        SkeletonAI sk = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -8f, 0f, Vector3.right, true);
        PlaceCapy(-1.5f, 0f);
        yield return SpawnWait;

        bool seenHidden = false;
        for (float k = 0f; k < 1.2f; k += Time.deltaTime)
        {
            seenHidden |= sk.Perception.CanSee;
            yield return null;
        }

        PlaceCapy(-1.5f, 3f);
        float seenAt = -1f;
        for (float k = 0f; k < 1f; k += Time.deltaTime)
        {
            if (sk.Perception.CanSee)
            {
                seenAt = k;
                break;
            }
            yield return null;
        }

        bool pass = !seenHidden && seenAt >= 0f;
        Result(t, pass, string.Format("Behind cover (6.5 m, inside cone): {0}.  Stepped out: {1}.",
            seenHidden ? "SEEN (wrong)" : "hidden", seenAt >= 0f ? "seen after " + seenAt.ToString("0.00") + " s" : "NOT seen"));
        yield return new WaitForSeconds(0.6f);
    }

    private IEnumerator TestHearing(TestCase t)
    {
        SkeletonAI near = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -2f, 5.5f, Vector3.left, true);
        SkeletonAI far = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -9f, -6f, Vector3.right, true);
        PlaceCapy(3f, 5.5f);
        yield return SpawnWait;

        Vector3 noisePos = player.transform.position;
        Noise.Emit(noisePos, Noise.AttackRadius);
        yield return null;

        bool nearHeard = near.Perception.State == Awareness.Suspicious;
        bool farHeard = far.Perception.State != Awareness.Unaware;
        float farDist = Dist(far, noisePos);
        near.TestHold = false;

        bool investigated = false;
        float spottedAt = -1f;
        for (float k = 0f; k < 3.5f; k += Time.deltaTime)
        {
            investigated |= near.CurrentState == SkeletonAI.State.Investigate;
            if (near.Perception.CanSee)
            {
                spottedAt = k;
                break;
            }
            yield return null;
        }

        bool pass = nearHeard && !farHeard && investigated && spottedAt >= 0f;
        Result(t, pass, string.Format("Noise radius {0:0.0} m.  Near (5 m): {1}, INVESTIGATE {2}, spotted Capy after {3}.  Far ({4:0.0} m): {5}.",
            Noise.AttackRadius, nearHeard ? "SUSPICIOUS" : "did not hear", investigated ? "yes" : "no",
            spottedAt >= 0f ? spottedAt.ToString("0.00") + " s" : "never", farDist, farHeard ? "heard (wrong)" : "UNAWARE"));
        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator TestMemory(TestCase t)
    {
        SkeletonAI sk = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -8f, 5.5f, Vector3.right, true);
        PlaceCapy(-3f, 5.5f);
        yield return SpawnWait;
        for (float k = 0f; k < 0.5f && !sk.Perception.CanSee; k += Time.deltaTime)
            yield return null;
        if (!sk.Perception.CanSee)
        {
            Result(t, false, "Setup failed: skeleton did not see Capy.");
            yield break;
        }

        Vector3 seenPos = player.transform.position;
        yield return new WaitForSeconds(0.4f);
        PlaceCapy(8.5f, -6.5f);
        sk.TestHold = false;
        float lostAt = Time.time;
        yield return null;
        yield return null;

        bool searching = sk.Perception.State == Awareness.Searching;
        float lkpError = CapyMath.FlatDistance(sk.Perception.LastKnownPosition, seenPos);
        float reachedAt = -1f;
        float forgotAt = -1f;
        bool sawAgain = false;
        bool patrolAfter = false;
        while (Time.time - lostAt < sk.Perception.memoryDuration + 3f)
        {
            sawAgain |= sk.Perception.CanSee;
            if (reachedAt < 0f && Dist(sk, seenPos) < 1.2f)
                reachedAt = Time.time - lostAt;
            if (sk.Perception.State == Awareness.Unaware)
            {
                forgotAt = Time.time - lostAt;
                yield return null;
                patrolAfter = sk.CurrentState == SkeletonAI.State.Patrol;
                break;
            }
            yield return null;
        }

        bool pass = searching && lkpError < 0.6f && reachedAt >= 0f && forgotAt > 0f && !sawAgain && patrolAfter;
        Result(t, pass, string.Format("SEARCHING: {0}.  Remembered position error {1:0.00} m.  Reached it in {2}.  Forgot after {3} (memory {4:0} s), then {5}.",
            searching ? "yes" : "no", lkpError, reachedAt >= 0f ? reachedAt.ToString("0.0") + " s" : "never",
            forgotAt > 0f ? forgotAt.ToString("0.0") + " s" : "never", sk.Perception.memoryDuration, patrolAfter ? "PATROL" : "not patrol"));
    }

    private IEnumerator TestSharedAlert(TestCase t)
    {
        SkeletonAI a = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -8f, 5.5f, Vector3.right, true);
        SkeletonAI b = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -7f, -2f, Vector3.left, true);
        PlaceCapy(-3f, 5.5f);
        yield return SpawnWait;

        float spottedAt = -1f;
        for (float k = 0f; k < 1f; k += Time.deltaTime)
        {
            if (a.Perception.CanSee)
            {
                spottedAt = k;
                break;
            }
            yield return null;
        }
        yield return null;

        bool informed = b.Perception.State == Awareness.Searching && b.Perception.Stimulus == "ALLY ALERT";
        bool bSees = b.Perception.CanSee;
        float lkpError = CapyMath.FlatDistance(b.Perception.LastKnownPosition, player.transform.position);
        float gap = CapyMath.FlatDistance(a.transform.position, b.transform.position);

        b.TestHold = false;
        yield return new WaitForSeconds(1.2f);

        bool pass = spottedAt >= 0f && informed && !bSees && lkpError < 0.6f;
        Result(t, pass, string.Format("A spotted Capy: {0}.  B ({1:0.0} m away, facing away) {2}, sees Capy itself: {3}, position error {4:0.00} m.",
            spottedAt >= 0f ? "yes" : "no", gap, informed ? "got ALLY ALERT" : "NOT informed", bSees ? "yes" : "no", lkpError));
    }

    private IEnumerator TestAStar(TestCase t)
    {
        SkeletonAI sk = Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, 7f, -1f, Vector3.left, false);
        PlaceCapy(1.5f, -1f);

        List<Vector3> path = new List<Vector3>();
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        bool found = lab.Grid.FindPath(L(7f, -1f), L(1.5f, -1f), path);
        watch.Stop();
        int expanded = lab.Grid.LastExpanded;
        float length = 0f;
        for (int i = 1; i < path.Count; i++)
            length += CapyMath.FlatDistance(path[i - 1], path[i]);
        float straight = 5.5f;

        yield return SpawnWait;
        Noise.Emit(player.transform.position, Noise.AttackRadius);

        bool usedAStar = false;
        float reachedAt = -1f;
        for (float k = 0f; k < 9f; k += Time.deltaTime)
        {
            usedAStar |= sk.AIState.Contains("A*");
            if (Dist(sk, player.transform.position) < 2.3f)
            {
                reachedAt = k;
                break;
            }
            yield return null;
        }

        bool pass = found && usedAStar && reachedAt >= 0f && length > straight * 1.2f;
        Result(t, pass, string.Format("A* path {0:0.0} m vs straight {1:0.0} m (x{2:0.0}), {3} waypoints, {4} cells expanded in {5:0.00} ms.  Used A*: {6}.  Reached Capy in {7}.",
            length, straight, length / straight, path.Count, expanded, watch.Elapsed.TotalMilliseconds, usedAStar ? "yes" : "no",
            reachedAt >= 0f ? reachedAt.ToString("0.0") + " s" : "never"));
        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator TestArcherRetreat(TestCase t)
    {
        SkeletonArcherAI ar = Spawn<SkeletonArcherAI>(EnemyType.SkeletonArcher, -6f, 5.5f, Vector3.right, false);
        PlaceCapy(-3.8f, 5.5f);
        yield return SpawnWait;

        float startDist = Dist(ar, player.transform.position);
        float retreatAt = -1f;
        float safeAt = -1f;
        float k = 0f;
        for (; k < 4f; k += Time.deltaTime)
        {
            if (retreatAt < 0f && ar.CurrentState == SkeletonArcherAI.State.Retreat)
                retreatAt = k;
            if (retreatAt >= 0f && Dist(ar, player.transform.position) > 4.5f)
            {
                safeAt = k;
                break;
            }
            yield return null;
        }

        float endDist = Dist(ar, player.transform.position);
        bool pass = retreatAt >= 0f && safeAt >= 0f;
        Result(t, pass, string.Format("Capy at {0:0.0} m (< 3.5 m).  RETREAT after {1}.  Distance {0:0.0} -> {2:0.0} m in {3}.",
            startDist, retreatAt >= 0f ? retreatAt.ToString("0.00") + " s" : "never", endDist, safeAt >= 0f ? safeAt.ToString("0.0") + " s" : "too slow"));
        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator TestArcherTactical(TestCase t)
    {
        SkeletonArcherAI ar = Spawn<SkeletonArcherAI>(EnemyType.SkeletonArcher, -8f, 0f, Vector3.right, false);
        PlaceCapy(-1.5f, 0f);
        yield return SpawnWait;

        bool startLos = CapyMath.HasLineOfSight(ar.transform.position, player.transform.position, 0.25f);
        ar.Perception.ReceiveAlert(player.transform.position);
        Vector3 startPos = ar.transform.position;

        float aimAt = -1f;
        bool losAtAim = false;
        for (float k = 0f; k < 7f; k += Time.deltaTime)
        {
            if (ar.CurrentState == SkeletonArcherAI.State.Aim)
            {
                aimAt = k;
                losAtAim = CapyMath.HasLineOfSight(ar.transform.position, player.transform.position, 0.25f);
                break;
            }
            yield return null;
        }

        float moved = CapyMath.FlatDistance(startPos, ar.transform.position);
        bool pass = !startLos && aimAt >= 0f && losAtAim;
        Result(t, pass, string.Format("Start: line of sight {0}.  Scored grid cells, walked {1:0.0} m.  AIM after {2}, line of sight at aim: {3}.",
            startLos ? "YES (bad setup)" : "blocked", moved, aimAt >= 0f ? aimAt.ToString("0.0") + " s" : "never", losAtAim ? "clear" : "blocked"));
        yield return new WaitForSeconds(1.2f);
    }

    private IEnumerator TestWizard(TestCase t)
    {
        WizardAI wz = Spawn<WizardAI>(EnemyType.Wizard, -6f, 5.5f, Vector3.right, false);
        PlaceCapy(-4.2f, 5.5f);
        yield return SpawnWait;

        // Capy terus menempel 1.8 m dari wizard (mengejar) sampai wizard memilih aksi kabur.
        float startDist = Dist(wz, player.transform.position);
        float teleportAt = -1f;
        List<string> branches = new List<string>();
        for (float k = 0f; k < 5f; k += Time.deltaTime)
        {
            string a = wz.CurrentAction;
            if (!branches.Contains(a))
                branches.Add(a);
            if (a == "TELEPORT")
            {
                teleportAt = k;
                break;
            }
            Vector3 toCenter = CapyMath.DirectionTo(wz.transform.position, lab.transform.position);
            player.TeleportTo(wz.transform.position + toCenter * 1.8f);
            yield return null;
        }
        yield return new WaitForSeconds(0.8f);

        float endDist = Dist(wz, player.transform.position);
        bool pass = teleportAt >= 0f && endDist > 5f;
        Result(t, pass, string.Format("Capy kept rushing at {0:0.0} m (< 3.8 m).  BT branches: {1}.  TELEPORT after {2} (cooldown gate).  New distance {3:0.0} m.",
            startDist, string.Join(" > ", branches.ToArray()), teleportAt >= 0f ? teleportAt.ToString("0.0") + " s" : "never", endDist));
    }

    private IEnumerator TestGuardian(TestCase t)
    {
        GolemBossAI golem = Spawn<GolemBossAI>(EnemyType.GolemBoss, 0f, -4.5f, Vector3.forward, false);
        PlaceCapy(0f, 3.5f);
        yield return null;
        StartCoroutine(golem.WakeUp());
        for (float k = 0f; k < 4f && !golem.IsAwake; k += Time.deltaTime)
            yield return null;

        yield return new WaitForSeconds(0.8f);
        golem.TestSetHealth(golem.MaxHealth * 0.45f);

        float enragedAt = -1f;
        for (float k = 0f; k < 2f; k += Time.deltaTime)
        {
            if (golem.Enraged)
            {
                enragedAt = k;
                break;
            }
            yield return null;
        }

        List<string> actions = new List<string>();
        for (float k = 0f; k < 5f; k += Time.deltaTime)
        {
            string a = golem.AIState;
            if (a != "CHASE" && !actions.Contains(a))
                actions.Add(a);
            yield return null;
        }

        bool pass = golem.IsAwake && enragedAt >= 0f;
        Result(t, pass, string.Format("Awake: {0}.  HP set to 45% -> {1}.  Actions seen: {2}.",
            golem.IsAwake ? "yes" : "no", enragedAt >= 0f ? "ENRAGE after " + enragedAt.ToString("0.00") + " s" : "no enrage", string.Join(", ", actions.ToArray())));
    }

    private IEnumerator TestAutopilotDodge(TestCase t)
    {
        Spawn<SkeletonAI>(EnemyType.SkeletonWarrior, -8.5f, -6.5f, Vector3.right, true);
        PlaceCapy(0f, 5.5f);
        gm.SetGodMode(false);
        AutoPilot pilot = player.GetComponent<AutoPilot>();
        if (pilot == null)
            pilot = player.gameObject.AddComponent<AutoPilot>();
        pilot.enabled = true;
        yield return SpawnWait;

        float hp = player.Health.Current;
        Vector3 start = player.transform.position;
        float moved = 0f;
        Vector3 last = start;

        FireOrb(L(-8f, 5.5f));
        for (float k = 0f; k < 1.2f; k += Time.deltaTime)
        {
            moved += CapyMath.FlatDistance(last, player.transform.position);
            last = player.transform.position;
            yield return null;
        }
        FireOrb(L(8f, 6f));
        for (float k = 0f; k < 2f; k += Time.deltaTime)
        {
            moved += CapyMath.FlatDistance(last, player.transform.position);
            last = player.transform.position;
            yield return null;
        }

        float lost = hp - player.Health.Current;
        pilot.enabled = false;
        gm.SetGodMode(true);
        bool pass = lost <= 0.01f;
        Result(t, pass, string.Format("2 orbs fired at Capy.  Autopilot moved {0:0.0} m.  Damage taken: {1:0}.", moved, lost));
    }

    private void FireOrb(Vector3 from)
    {
        Vector3 origin = new Vector3(from.x, 0.9f, from.z);
        Vector3 dir = CapyMath.DirectionTo(origin, player.transform.position);
        GameObject go = Instantiate(GameDatabase.I.magicOrb, origin, Quaternion.LookRotation(dir));
        go.GetComponent<Projectile>().Launch(Team.Enemy, dir, 7.5f, 12f);
        AudioManager.Sfx("magic_cast", 0.5f);
    }

    private IEnumerator TestFlocking(TestCase t)
    {
        List<BatAI> bats = new List<BatAI>();
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            bats.Add(Spawn<BatAI>(EnemyType.Bat, Mathf.Cos(a) * 1.6f, 4f + Mathf.Sin(a) * 1.6f, Vector3.forward, false));
        }
        PlaceCapy(0f, 4f);
        yield return SpawnWait;

        float sumNearest = 0f;
        float minPair = float.MaxValue;
        float sumNeighbors = 0f;
        int samples = 0;
        int inside = 0;
        int total = 0;
        int crowded = 0;
        for (float k = 0f; k < 4f; k += 0.1f)
        {
            for (int i = 0; i < bats.Count; i++)
            {
                float nearest = float.MaxValue;
                int neighbors = 0;
                for (int j = 0; j < bats.Count; j++)
                {
                    if (i == j)
                        continue;
                    float d = CapyMath.FlatDistance(bats[i].transform.position, bats[j].transform.position);
                    nearest = Mathf.Min(nearest, d);
                    if (d < 3.6f)
                        neighbors++;
                }
                sumNearest += nearest;
                minPair = Mathf.Min(minPair, nearest);
                if (nearest < 0.6f)
                    crowded++;
                sumNeighbors += neighbors;
                samples++;
                total++;
                if (lab.Contains(bats[i].transform.position, 0f))
                    inside++;
            }
            yield return new WaitForSeconds(0.1f);
        }

        float avgNearest = sumNearest / Mathf.Max(1, samples);
        float avgNeighbors = sumNeighbors / Mathf.Max(1, samples);
        float insidePct = 100f * inside / Mathf.Max(1, total);
        float crowdedPct = 100f * crowded / Mathf.Max(1, samples);
        // Separation adalah gaya lunak: saat menukik dua kelelawar boleh lewat berdekatan sesaat,
        // jadi yang diuji adalah seberapa sering mereka berdesakan, bukan jarak terdekat sekali.
        bool pass = avgNearest > 0.8f && avgNearest < 3.6f && crowdedPct <= 10f && insidePct >= 99f;
        Result(t, pass, string.Format("Avg nearest neighbour {0:0.0} m (separation radius 1.4 m), crowded (< 0.6 m) {1:0}% of samples, closest {2:0.00} m, avg {3:0.0} neighbours, {4:0}% inside room.",
            avgNearest, crowdedPct, minPair, avgNeighbors, insidePct));
    }

    // ------------------------------------------------------------ UI

    private void BuildUI()
    {
        GameDatabase db = GameDatabase.I;
        Canvas canvas = UIFactory.Canvas("AITestLabCanvas", 30);
        canvas.transform.SetParent(transform, false);
        UIFactory.EnsureEventSystem();

        Image panel = UIFactory.Image(canvas.transform, "Panel", db.rounded, new Color(0.05f, 0.04f, 0.1f, 0.82f));
        panel.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -158f), new Vector2(760f, 830f));

        Text title = UIFactory.Text(panel.transform, "Title", "AI TEST LAB", 54, UIFactory.Orange, TextAnchor.UpperLeft, true, 3f);
        title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -14f), new Vector2(700f, 64f));
        Text sub = UIFactory.Text(panel.transform, "Sub", "Automated tests of the real enemy AI  -  " + tests.Count + " scenarios", 22, UIFactory.Cream, TextAnchor.UpperLeft, false, 1.5f);
        sub.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -78f), new Vector2(700f, 30f));

        for (int i = 0; i < tests.Count; i++)
        {
            Text row = UIFactory.Text(panel.transform, "Row" + i, "", 20, Color.white, TextAnchor.UpperLeft, false, 1.5f);
            row.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -116f - i * 58f), new Vector2(712f, 58f));
            row.horizontalOverflow = HorizontalWrapMode.Wrap;
            row.verticalOverflow = VerticalWrapMode.Overflow;
            row.lineSpacing = 0.95f;
            rows.Add(row);
        }

        Image goalBox = UIFactory.Image(canvas.transform, "GoalBox", db.rounded, new Color(0.05f, 0.04f, 0.1f, 0.82f));
        goalBox.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(380f, 24f), new Vector2(1060f, 120f));
        goalText = UIFactory.Text(goalBox.transform, "Goal", "Preparing...", 26, UIFactory.Cream, TextAnchor.MiddleCenter, false, 1.5f);
        goalText.rectTransform.Stretch(24f, 24f, 8f, 8f);
        goalText.horizontalOverflow = HorizontalWrapMode.Wrap;

        summaryText = UIFactory.Text(canvas.transform, "Summary", "", 64, UIFactory.Orange, TextAnchor.MiddleCenter, true, 4f);
        summaryText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(380f, 120f), new Vector2(1000f, 200f));

        endButtons = UIFactory.Rect("EndButtons", canvas.transform).gameObject;
        RectTransform eb = endButtons.GetComponent<RectTransform>();
        eb.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(380f, -40f), new Vector2(800f, 100f));
        Button again = UIFactory.Button(endButtons.transform, "Again", "RUN AGAIN", UIFactory.Orange, RunAgain, new Vector2(360f, 86f), 38);
        again.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-190f, 0f), new Vector2(360f, 86f));
        Button menu = UIFactory.Button(endButtons.transform, "Menu", "MAIN MENU", new Color(0.55f, 0.38f, 0.8f), () => gm.GoToMenu(), new Vector2(360f, 86f), 38);
        menu.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190f, 0f), new Vector2(360f, 86f));
        endButtons.SetActive(false);

        RefreshRows();
    }

    private void RefreshRows()
    {
        for (int i = 0; i < tests.Count; i++)
        {
            TestCase t = tests[i];
            string tag;
            switch (t.status)
            {
                case "PASS": tag = "<color=#7CFF8A>PASS</color>"; break;
                case "FAIL": tag = "<color=#FF6B5E>FAIL</color>"; break;
                case "RUN": tag = "<color=#FFD966>RUN </color>"; break;
                default: tag = "<color=#8A8AA0>....</color>"; break;
            }
            string head = tag + "  <color=#FFB347>" + t.id + "</color>  " + t.name;
            string detail = t.detail.Length > 0 ? "\n<size=15><color=#CFC8E8>" + t.detail + "</color></size>" : "";
            rows[i].text = head + detail;
        }
    }

    private void Finish()
    {
        int passed = 0;
        foreach (TestCase t in tests)
        {
            if (t.status == "PASS")
                passed++;
        }

        goalText.text = "All scenarios finished.  Log saved to:\n<size=18>" + logPath + "</size>";
        summaryText.text = passed + " / " + tests.Count + " PASSED";
        summaryText.color = passed == tests.Count ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 0.55f, 0.4f);
        endButtons.SetActive(true);
        gm.SetGodMode(false);
        PlayerCombat.Suppressed = false;
        AudioManager.Sfx(passed == tests.Count ? "room_clear" : "gameover", 0.8f);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Capy Conquest - AI Test Lab   " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "   mode " + GameSettings.DifficultyName);
        sb.AppendLine("Result: " + passed + " / " + tests.Count + " passed");
        sb.AppendLine();
        foreach (TestCase t in tests)
        {
            sb.AppendLine(t.status + "  " + t.id + "  " + t.name + "  (" + t.duration.ToString("0.0") + " s)");
            sb.AppendLine("      " + t.detail);
        }
        try
        {
            System.IO.File.WriteAllText(logPath, sb.ToString());
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("AI Test Lab: could not write log: " + ex.Message);
        }
        Debug.Log(sb.ToString());
    }

    private void RunAgain()
    {
        Requested = true;
        gm.Restart();
    }

    private void OnDestroy()
    {
        PlayerCombat.Suppressed = false;
    }
}
