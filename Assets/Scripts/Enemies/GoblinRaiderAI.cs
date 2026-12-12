using System.Collections.Generic;
using UnityEngine;

// GOBLIN RAIDER — teknik AI: FINITE STATE MACHINE + PERCEPTION + A* + TACTICAL FLANKING.
// Skirmisher cepat: mengejar atau mengepung (flanking) di stance Aggressive, meminta attack token
// sebelum menerjang, dan kabur saat HP rendah di stance Defensive/Balanced.
public class GoblinRaiderAI : EnemyBase
{
    public enum State { Patrol, Chase, Hold, WindUp, Lunge, Recover, Flee }

    [Header("Goblin Raider FSM")]
    [SerializeField] private float detectRange = 10f;
    [SerializeField] private float attackRange = 2.1f;
    [SerializeField] private float windUpTime = 0.4f;
    [SerializeField] private float lungeSpeed = 11f;
    [SerializeField] private float lungeTime = 0.2f;
    [SerializeField] private float recoverTime = 0.45f;
    [SerializeField] private float attackDamage = 13f;
    [SerializeField] private Transform body;
    [SerializeField] private Transform legL;
    [SerializeField] private Transform legR;
    [SerializeField] private Transform armL;
    [SerializeField] private Transform armR;

    private State state = State.Patrol;
    private float stateTime;
    private Vector3 lungeDir = Vector3.forward;
    private bool attackHit;
    private readonly List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private float repathTimer;
    private bool directChase;
    private bool flanking;
    private bool fled;
    private Vector3 patrolTarget;
    private Vector3 fleePoint;
    private float hopPhase;
    private float holdSign = 1f;
    private Telegraph telegraph;

    public override string AITechnique => "FSM";
    public override Color AIColor => new Color(0.55f, 0.92f, 0.35f);
    protected override bool UsesPerception => true;

    public override string AIState
    {
        get
        {
            if (state == State.Chase)
                return (flanking ? "FLANK" : "CHASE") + (directChase ? " (direct)" : " (A*)");
            if (state == State.Hold)
                return "HOLD (token " + TacticsDirector.TokensInUse + "/" + TacticsDirector.MaxAttackers + ")";
            return state.ToString().ToUpper();
        }
    }

    protected override void ConfigurePerception(Perception p)
    {
        p.viewDistance = detectRange;
        p.viewAngle = 140f;
        p.closeSense = 2.6f;
        p.memoryDuration = 5f;
    }

    protected override void ApplyAIScaling(float cooldownDivisor, float sightMultiplier)
    {
        recoverTime /= cooldownDivisor;
    }

    protected override void Awake()
    {
        base.Awake();
        if (body == null && visualRoot != null)
            body = visualRoot.Find("Body");
        holdSign = Random.value < 0.5f ? -1f : 1f;
    }

    protected override void OnSpawned()
    {
        PickPatrolTarget();
        ChangeState(State.Patrol);
    }

    private void ChangeState(State next)
    {
        if (telegraph != null)
        {
            Destroy(telegraph.gameObject);
            telegraph = null;
        }
        if (next != State.WindUp && next != State.Lunge)
            TacticsDirector.ReleaseToken(this);
        state = next;
        stateTime = 0f;
        if (next == State.WindUp)
            telegraph = Telegraph.Rect(transform.position, lungeDir, attackRange * 1.25f, 0.9f, windUpTime, new Color(1f, 0.35f, 0.2f));
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        TacticsDirector.ReleaseToken(this);
        if (telegraph != null)
            Destroy(telegraph.gameObject);
    }

    protected override void Think(float dt)
    {
        stateTime += dt;
        PlayerController p = Player;
        if (p == null)
        {
            desiredVelocity = Vector3.zero;
            return;
        }

        Vector3 toPlayer = (p.transform.position - transform.position).Flat();
        float dist = toPlayer.magnitude;

        // Tactical Flee pada HP rendah (Defensive < 40%, Balanced < 20%, Aggressive tidak kabur).
        float fleeThresh = TacticsDirector.FleeHealth;
        if (!fled && fleeThresh > 0f && Health / Mathf.Max(1f, MaxHealth) < fleeThresh && state != State.Flee && state != State.Lunge)
        {
            fled = true;
            fleePoint = PickFleePoint(p.transform.position);
            ChangeState(State.Flee);
        }

        switch (state)
        {
            case State.Patrol:
                if (Perception != null && (Perception.CanSee || Perception.HasMemory))
                {
                    ChangeState(State.Chase);
                    break;
                }
                MoveToward(patrolTarget, moveSpeed * 0.55f);
                if (CapyMath.FlatDistance(transform.position, patrolTarget) < 1f || stateTime > 4f)
                    PickPatrolTarget();
                break;

            case State.Chase:
                if (Perception != null && !Perception.CanSee && !Perception.HasMemory)
                {
                    ChangeState(State.Patrol);
                    break;
                }
                Vector3 goal = p.transform.position;
                flanking = false;
                if (TacticsDirector.Flanking && dist > attackRange * 1.15f)
                {
                    Vector3 fp;
                    if (TacticsDirector.FlankPoint(this, e => e is GoblinRaiderAI || e is SkeletonAI, 2.3f, out fp))
                    {
                        goal = fp;
                        flanking = true;
                    }
                }
                MoveSmart(goal, moveSpeed);
                if (dist <= attackRange && (Perception == null || Perception.CanSee))
                {
                    if (TacticsDirector.TryTakeToken(this))
                    {
                        lungeDir = dist > 0.01f ? toPlayer / dist : transform.forward;
                        ChangeState(State.WindUp);
                    }
                    else
                    {
                        ChangeState(State.Hold);
                    }
                }
                break;

            case State.Hold:
                FaceTowards(toPlayer, 10f);
                Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer.normalized) * holdSign;
                Vector3 radial = toPlayer.normalized * (dist > 3.2f ? 0.5f : (dist < 2.2f ? -0.6f : 0f));
                desiredVelocity = (tangent * 0.85f + radial).normalized * (moveSpeed * 0.65f);
                if (stateTime > 0.5f && dist <= attackRange + 0.6f && TacticsDirector.TryTakeToken(this))
                {
                    lungeDir = dist > 0.01f ? toPlayer / dist : transform.forward;
                    ChangeState(State.WindUp);
                }
                else if (dist > attackRange + 3f)
                {
                    ChangeState(State.Chase);
                }
                break;

            case State.WindUp:
                desiredVelocity = Vector3.zero;
                FaceTowards(lungeDir, 14f);
                if (stateTime >= windUpTime)
                {
                    attackHit = false;
                    AudioManager.Sfx("swing", 0.55f);
                    ChangeState(State.Lunge);
                }
                break;

            case State.Lunge:
                desiredVelocity = lungeDir * lungeSpeed;
                FaceTowards(lungeDir, 20f);
                if (!attackHit && dist <= radius + p.Radius + 0.65f)
                {
                    attackHit = true;
                    p.Health.TakeDamage(attackDamage * damageScale, transform.position);
                }
                if (stateTime >= lungeTime)
                    ChangeState(State.Recover);
                break;

            case State.Recover:
                desiredVelocity = Vector3.zero;
                FaceTowards(toPlayer, 6f);
                if (stateTime >= recoverTime)
                    ChangeState(State.Chase);
                break;

            case State.Flee:
                MoveSmart(fleePoint, moveSpeed * 1.15f);
                if (stateTime > 2.2f || CapyMath.FlatDistance(transform.position, fleePoint) < 1.1f)
                    ChangeState(State.Chase);
                break;
        }

        AnimateBody();
    }

    private void AnimateBody()
    {
        if (body == null) return;
        float spd = desiredVelocity.magnitude;
        float legSwing = 0f;
        if (spd > 0.2f)
        {
            hopPhase += Time.deltaTime * (spd * 3.2f);
            float hop = Mathf.Abs(Mathf.Sin(hopPhase)) * 0.14f;
            float tilt = Mathf.Sin(hopPhase) * 7f;
            legSwing = Mathf.Sin(hopPhase) * 32f;
            body.localPosition = new Vector3(0f, hop, 0f);
            body.localRotation = Quaternion.Euler(state == State.Lunge ? 18f : 5f, 0f, tilt);
        }
        else
        {
            float squash = state == State.WindUp ? 0.88f : 1f;
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, 12f * Time.deltaTime);
            body.localScale = Vector3.Lerp(body.localScale, new Vector3(1f / squash, squash, 1f / squash), 12f * Time.deltaTime);
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, 10f * Time.deltaTime);
        }

        if (legL != null) legL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);

        float armRAngle = -legSwing * 0.7f;
        float armLAngle = legSwing * 0.5f;
        if (state == State.WindUp) { armRAngle = -70f; armLAngle = -20f; }
        else if (state == State.Lunge) { armRAngle = 68f; armLAngle = -30f; }
        if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(armRAngle, 0f, 0f), 16f * Time.deltaTime);
        if (armL != null) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(armLAngle, 0f, 0f), 14f * Time.deltaTime);
    }

    private void MoveSmart(Vector3 target, float speed)
    {
        directChase = CapyMath.HasLineOfSight(transform.position, target, 0.25f);
        if (directChase || Room == null || Room.Grid == null)
        {
            MoveToward(target, speed);
            return;
        }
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
            Vector3 wp = path[pathIndex];
            if (CapyMath.FlatDistance(transform.position, wp) < 0.6f)
                pathIndex++;
            if (pathIndex < path.Count)
                MoveToward(path[pathIndex], speed);
            else
                MoveToward(target, speed);
        }
        else
        {
            MoveToward(target, speed);
        }
    }

    private void MoveToward(Vector3 target, float speed)
    {
        Vector3 dir = (target - transform.position).Flat();
        if (dir.sqrMagnitude > 0.01f)
        {
            dir.Normalize();
            desiredVelocity = dir * speed;
            FaceTowards(dir, 12f);
        }
        else
        {
            desiredVelocity = Vector3.zero;
        }
    }

    private void PickPatrolTarget()
    {
        patrolTarget = RandomPointInRoom(2f);
    }

    private Vector3 RandomPointInRoom(float margin)
    {
        if (Room != null)
        {
            Vector3 c = Room.transform.position;
            float hx = Mathf.Max(1f, Room.size.x * 0.5f - margin);
            float hz = Mathf.Max(1f, Room.size.y * 0.5f - margin);
            return new Vector3(c.x + Random.Range(-hx, hx), 0f, c.z + Random.Range(-hz, hz));
        }
        return transform.position + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
    }

    private Vector3 PickFleePoint(Vector3 from)
    {
        Vector3 best = transform.position;
        float bestD = 0f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = RandomPointInRoom(1.8f);
            float d = CapyMath.FlatDistance(c, from);
            if (d > bestD) { bestD = d; best = c; }
        }
        return best;
    }

    public override void DrawAIDebug()
    {
        base.DrawAIDebug();
        if (!directChase && path.Count > 1)
            AIDebugDraw.Path(path, transform.position, new Color(0.55f, 0.95f, 0.4f));
    }
}
