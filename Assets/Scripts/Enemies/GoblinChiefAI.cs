using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// GOBLIN CHIEF — Mini-Boss ruangan Goblin Mines, teknik AI: BEHAVIOR TREE.
// Selector:
//   - Sedang menjalankan aksi -> Running
//   - Capy dekat (< 3.8 m)   -> CooldownGate(Warhammer Shockwave Slam)
//   - Pengikut kurang (< 2)  -> CooldownGate(Summon GoblinRaider)
//   - Capy jarak menengah    -> CooldownGate(Warhammer Charge)
//   - Chase (kejar Capy)
public class GoblinChiefAI : EnemyBase
{
    [Header("Goblin Chief BT")]
    [SerializeField] private float slamCooldown = 4.2f;
    [SerializeField] private float chargeCooldown = 5.5f;
    [SerializeField] private float summonCooldown = 11f;
    [SerializeField] private float slamDamage = 20f;
    [SerializeField] private float chargeDamage = 22f;
    [SerializeField] private int maxSummons = 2;
    [SerializeField] private Transform body;
    [SerializeField] private Transform legL;
    [SerializeField] private Transform legR;
    [SerializeField] private Transform armL;
    [SerializeField] private Transform armR;

    private BTNode tree;
    private string currentAction = "CHASE";
    private bool busy;
    private float walkPhase;
    private Telegraph activeTelegraph;
    private readonly List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private float repathTimer;
    private readonly List<EnemyBase> summons = new List<EnemyBase>();

    public override string AITechnique => "BEHAVIOR TREE";
    public override string AIState => currentAction;
    public override Color AIColor => new Color(1f, 0.65f, 0.18f);

    protected override void ApplyAIScaling(float cooldownDivisor, float sightMultiplier)
    {
        slamCooldown /= cooldownDivisor;
        chargeCooldown /= cooldownDivisor;
        summonCooldown /= cooldownDivisor;
    }

    protected override void Awake()
    {
        base.Awake();
        if (body == null && visualRoot != null)
            body = visualRoot.Find("Body");
    }

    protected override void OnSpawned()
    {
        CooldownGate slamGate = new CooldownGate(new ActionNode(StartSlam), slamCooldown, 1.0f);
        CooldownGate summonGate = new CooldownGate(new ActionNode(StartSummon), summonCooldown, 2.5f);
        CooldownGate chargeGate = new CooldownGate(new ActionNode(StartCharge), chargeCooldown, 1.5f);

        tree = new SelectorNode(new List<BTNode>
        {
            new SequenceNode(new List<BTNode> { new ConditionNode(() => busy), new ActionNode(() => NodeState.Running) }),
            new SequenceNode(new List<BTNode> { new ConditionNode(PlayerNear), slamGate }),
            new SequenceNode(new List<BTNode> { new ConditionNode(NeedsSummons), summonGate }),
            new SequenceNode(new List<BTNode> { new ConditionNode(PlayerMidRange), chargeGate }),
            new ActionNode(Chase)
        });
    }

    protected override void Think(float dt)
    {
        if (tree != null)
            tree.Tick();

        if (!busy && body != null)
        {
            float spd = desiredVelocity.magnitude;
            float legSwing = 0f;
            if (spd > 0.2f)
            {
                walkPhase += dt * (spd * 2.4f);
                legSwing = Mathf.Sin(walkPhase) * 26f;
                body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.12f, 0f);
                body.localRotation = Quaternion.Euler(4f, 0f, Mathf.Sin(walkPhase) * 5f);
            }
            else
            {
                body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, 10f * dt);
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, 10f * dt);
            }
            if (legL != null) legL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (legR != null) legR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            if (armL != null) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(legSwing * 0.5f, 0f, 0f), 10f * dt);
            if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(-legSwing * 0.4f, 0f, 0f), 10f * dt);
        }
    }

    private bool PlayerNear()
    {
        return Player != null && CapyMath.FlatDistance(transform.position, Player.transform.position) <= 3.8f;
    }

    private bool PlayerMidRange()
    {
        if (Player == null) return false;
        float d = CapyMath.FlatDistance(transform.position, Player.transform.position);
        return d > 3.6f && d <= 10.5f;
    }

    private bool NeedsSummons()
    {
        summons.RemoveAll(e => e == null || !e.IsAlive);
        return Room != null && summons.Count < maxSummons + TacticsDirector.WizardExtraSummons;
    }

    protected override void OnDeath()
    {
        CleanupActive();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        CleanupActive();
    }

    private void CleanupActive()
    {
        StopAllCoroutines();
        busy = false;
        if (activeTelegraph != null)
        {
            Destroy(activeTelegraph.gameObject);
            activeTelegraph = null;
        }
    }

    private NodeState Chase()
    {
        currentAction = "CHASE";
        if (Player == null)
        {
            desiredVelocity = Vector3.zero;
            return NodeState.Failure;
        }
        Vector3 target = Player.transform.position;
        if (Room != null && Room.Grid != null && !CapyMath.HasLineOfSight(transform.position, target, radius * 0.7f))
        {
            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f || pathIndex >= path.Count)
            {
                repathTimer = 0.45f;
                path.Clear();
                Room.Grid.FindPath(transform.position, target, path);
                pathIndex = 0;
            }
            if (pathIndex < path.Count)
            {
                if (CapyMath.FlatDistance(transform.position, path[pathIndex]) < 0.8f)
                    pathIndex++;
                if (pathIndex < path.Count)
                    target = path[pathIndex];
            }
        }
        Vector3 dir = (target - transform.position).Flat();
        if (dir.sqrMagnitude > 0.01f)
        {
            dir.Normalize();
            desiredVelocity = dir * moveSpeed;
            FaceTowards(dir, 9f);
        }
        return NodeState.Running;
    }

    private NodeState StartSlam()
    {
        StartCoroutine(SlamRoutine());
        return NodeState.Success;
    }

    private IEnumerator SlamRoutine()
    {
        busy = true;
        currentAction = "HAMMER SLAM";
        desiredVelocity = Vector3.zero;
        float wind = 0.75f;
        activeTelegraph = Telegraph.Circle(transform.position, 3.6f, wind, new Color(1f, 0.35f, 0.15f));
        float t = 0f;
        while (t < wind && !isDead)
        {
            t += Time.deltaTime;
            float k = t / wind;
            if (body != null)
                body.localPosition = new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.5f, 0f);
            if (armR != null)
                armR.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -115f, k), 0f, 0f);
            yield return null;
        }
        if (activeTelegraph != null) { Destroy(activeTelegraph.gameObject); activeTelegraph = null; }
        if (!isDead)
        {
            if (armR != null) armR.localRotation = Quaternion.Euler(70f, 0f, 0f);
            Shockwave.Spawn(transform.position, 5.2f, 9f, slamDamage * damageScale, new Color(1f, 0.55f, 0.2f));
            CameraRig.Shake(0.25f);
            AudioManager.Sfx("slam", 0.85f);
        }
        if (body != null) body.localPosition = Vector3.zero;
        yield return new WaitForSeconds(0.45f);
        busy = false;
    }

    private NodeState StartCharge()
    {
        StartCoroutine(ChargeRoutine());
        return NodeState.Success;
    }

    private IEnumerator ChargeRoutine()
    {
        busy = true;
        currentAction = "WARHAMMER CHARGE";
        desiredVelocity = Vector3.zero;
        Vector3 dir = Player != null ? (Player.transform.position - transform.position).Flat().normalized : transform.forward;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        float wind = 0.65f;
        activeTelegraph = Telegraph.Rect(transform.position, dir, 9f, 1.5f, wind, new Color(1f, 0.3f, 0.15f));
        float t = 0f;
        while (t < wind && !isDead)
        {
            t += Time.deltaTime;
            FaceTowards(dir, 14f);
            yield return null;
        }
        if (activeTelegraph != null) { Destroy(activeTelegraph.gameObject); activeTelegraph = null; }

        bool hit = false;
        float ct = 0f;
        while (ct < 0.65f && !isDead)
        {
            ct += Time.deltaTime;
            desiredVelocity = dir * 12.5f;
            FaceTowards(dir, 20f);
            if (!hit && Player != null && CapyMath.FlatDistance(transform.position, Player.transform.position) <= radius + Player.Radius + 0.5f)
            {
                hit = true;
                Player.Health.TakeDamage(chargeDamage * damageScale, transform.position);
            }
            if (Room != null && !Room.Contains(transform.position + dir * 0.9f, 1.1f))
                break;
            yield return null;
        }
        desiredVelocity = Vector3.zero;
        yield return new WaitForSeconds(0.55f);
        busy = false;
    }

    private NodeState StartSummon()
    {
        StartCoroutine(SummonRoutine());
        return NodeState.Success;
    }

    private IEnumerator SummonRoutine()
    {
        busy = true;
        currentAction = "SUMMON RAIDERS";
        desiredVelocity = Vector3.zero;
        yield return new WaitForSeconds(0.55f);
        if (!isDead && Room != null && GameDatabase.I != null && GameDatabase.I.goblinRaider != null)
        {
            Vector3 pos = transform.position + Random.insideUnitSphere.Flat().normalized * 2.5f;
            pos = Room.ClampInside(pos, 1.5f);
            if (Room.Grid != null && !Room.Grid.IsWalkable(pos))
                pos = transform.position;
            GameObject go = Instantiate(GameDatabase.I.goblinRaider, pos, Quaternion.identity);
            EnemyBase spawned = go.GetComponent<EnemyBase>();
            if (spawned != null)
            {
                summons.Add(spawned);
                Room.RegisterEnemy(spawned);
            }
            VFX.Ring(pos, new Color(0.55f, 0.95f, 0.35f), 2.2f, 0.35f);
        }
        yield return new WaitForSeconds(0.35f);
        busy = false;
    }
}
