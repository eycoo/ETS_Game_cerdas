using System.Collections.Generic;
using UnityEngine;

// SKELETON WARRIOR — teknik AI: FINITE STATE MACHINE + PERCEPTION/MEMORY + PATHFINDING A*.
// State: Patrol -> (dengar suara) Investigate / (lihat Capy) Chase -> WindUp -> Attack -> Recover
//        Chase -> (Capy hilang dari pandangan) Search -> (lupa) Patrol
// Search dan Investigate menuju posisi terakhir yang diingat (last known position), lalu
// melihat sekeliling dan memeriksa titik di dekatnya sampai memorinya habis.
// Jika tujuan terlihat langsung ia berjalan lurus; jika terhalang ia memakai jalur A*.
// Tactical AI dari DDA (TacticsDirector):
//   - WindUp hanya boleh dimulai jika memegang attack token; tanpa token -> Hold (melingkar menunggu giliran)
//   - stance Aggressive: Chase menuju titik kepung (flanking) dulu, baru menyerang
//   - HP rendah (batas dari stance) -> Flee: lari ke sel grid terjauh dari Capy, sekali per nyawa
public class SkeletonAI : EnemyBase
{
    public enum State
    {
        Patrol,
        Investigate,
        Chase,
        WindUp,
        Attack,
        Recover,
        Search,
        Hold,
        Flee
    }

    [Header("Skeleton FSM")]
    [SerializeField] private float detectRange = 9f;
    [SerializeField] private float viewAngle = 120f;
    [SerializeField] private float memoryDuration = 5f;
    [SerializeField] private float attackRange = 1.9f;
    [SerializeField] private float windUpTime = 0.55f;
    [SerializeField] private float lungeSpeed = 9f;
    [SerializeField] private float lungeTime = 0.2f;
    [SerializeField] private float recoverTime = 0.6f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float patrolSpeedFactor = 0.45f;
    [SerializeField] private Transform body;
    [SerializeField] private Transform swordPivot;
    [SerializeField] private Transform legL;
    [SerializeField] private Transform legR;

    private State state = State.Patrol;
    private float stateTime;
    private Vector3 lungeDir = Vector3.forward;
    private bool attackHit;
    private Vector3 searchPoint;
    private float knownStimulusTime = -1f;
    private bool scanning;
    private float scanTimer;
    private float searchMoveTimer;
    private Vector3 scanBase = Vector3.forward;
    private readonly List<Vector3> path = new List<Vector3>();
    private int pathIndex;
    private float repathTimer;
    private bool directChase;
    private Vector3 patrolTarget;
    private float walkPhase;
    private Telegraph telegraph;
    private Quaternion swordBase;
    private bool fled;
    private bool flanking;
    private Vector3 flankPoint;
    private Vector3 fleePoint;
    private float holdSign = 1f;

    public State CurrentState => state;
    public override string AITechnique => "FSM";

    // DDA -> Game AI: jeda setelah menyerang lebih pendek (jarak pandang diatur EnemyBase lewat Perception).
    protected override void ApplyAIScaling(float cooldownDivisor, float sightMultiplier)
    {
        recoverTime /= cooldownDivisor;
    }

    public override string AIState
    {
        get
        {
            if (state == State.Chase)
                return (flanking ? "FLANK" : "CHASE") + (directChase ? "  (direct)" : "  (A* path)");
            if (state == State.Hold)
                return "HOLD  (wait attack token " + TacticsDirector.TokensInUse + "/" + TacticsDirector.MaxAttackers + ")";
            if (state == State.Flee)
                return "FLEE  (low HP, " + TacticsDirector.Stance + ")";
            if (state == State.Search || state == State.Investigate)
            {
                string name = state == State.Search ? "SEARCH" : "INVESTIGATE";
                if (scanning)
                    return name + "  (look around)";
                return name + (directChase ? "  (go to last seen)" : "  (A* to last seen)");
            }
            return state.ToString().ToUpper();
        }
    }
    public override Color AIColor => new Color(1f, 0.85f, 0.4f);

    protected override bool UsesPerception => true;

    protected override void ConfigurePerception(Perception p)
    {
        p.viewDistance = detectRange;
        p.viewAngle = viewAngle;
        p.closeSense = 2.2f;
        p.memoryDuration = memoryDuration;
    }

    protected override void Awake()
    {
        base.Awake();
        if (body == null) body = visualRoot.Find("Body");
        if (swordPivot == null && body != null) swordPivot = body.Find("SwordPivot");
        if (legL == null && body != null) legL = body.Find("LegL");
        if (legR == null && body != null) legR = body.Find("LegR");
        if (swordPivot != null) swordBase = swordPivot.localRotation;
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

        // Token dilepas saat serangan selesai atau dibatalkan.
        if (next != State.WindUp && next != State.Attack && next != State.Recover)
            TacticsDirector.ReleaseToken(this);

        state = next;
        stateTime = 0f;

        switch (next)
        {
            case State.Hold:
                holdSign = Random.value < 0.5f ? -1f : 1f;
                break;
            case State.Flee:
                fled = true;
                PickFleePoint();
                break;
            case State.WindUp:
                lungeDir = CapyMath.DirectionTo(transform.position, Player.transform.position);
                telegraph = Telegraph.Rect(transform.position, lungeDir, attackRange + 1.1f, 1.5f, windUpTime, new Color(1f, 0.25f, 0.2f));
                AudioManager.Sfx("rattle", 0.5f);
                break;
            case State.Attack:
                attackHit = false;
                AudioManager.Sfx("swing", 0.6f, 0.7f);
                break;
            case State.Chase:
                repathTimer = 0f;
                break;
            case State.Search:
            case State.Investigate:
                repathTimer = 0f;
                BeginSearchAt(Perception.LastKnownPosition);
                break;
            case State.Patrol:
                PickPatrolTarget();
                break;
        }
    }

    protected override void Think(float dt)
    {
        stateTime += dt;
        float dist = DistanceToPlayer();
        Perception p = Perception;

        // Defensif: musuh yang sekarat kabur (sekali), kecuali sedang di tengah ayunan.
        if (!fled && state != State.Attack && state != State.WindUp && p.HasMemory)
        {
            float fleeAt = TacticsDirector.FleeHealth;
            if (fleeAt > 0f && Health < MaxHealth * fleeAt)
            {
                ChangeState(State.Flee);
                return;
            }
        }

        switch (state)
        {
            case State.Flee:
                MoveTowards(fleePoint, moveSpeed * 1.15f, dt);
                if (stateTime > 2.8f || CapyMath.FlatDistance(transform.position, fleePoint) < 0.7f)
                    ChangeState(p.CanSee ? State.Chase : (p.HasMemory ? State.Search : State.Patrol));
                break;

            case State.Hold:
                // Menunggu giliran: menjaga jarak 3 m sambil bergeser melingkar menghadap Capy.
                if (!p.CanSee)
                {
                    ChangeState(State.Search);
                    break;
                }
                {
                    Vector3 toMe = (transform.position - Player.transform.position).Flat();
                    Vector3 radial = toMe.sqrMagnitude > 0.01f ? toMe.normalized : -Forward;
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial) * holdSign;
                    Vector3 ring = Player.transform.position.Flat() + radial * 3.2f + tangent * 1.2f;
                    Vector3 clamped = Room != null ? Room.ClampInside(ring, 1f) : ring;
                    Vector3 step = (clamped - transform.position).Flat();
                    desiredVelocity = step.sqrMagnitude > 0.04f ? step.normalized * (moveSpeed * 0.55f) : Vector3.zero;
                    FaceTowards(-radial, 14f);
                }
                if (TacticsDirector.TokensInUse < TacticsDirector.MaxAttackers)
                    ChangeState(State.Chase);
                break;

            case State.Patrol:
                MoveTowards(patrolTarget, moveSpeed * patrolSpeedFactor, dt);
                if (CapyMath.FlatDistance(transform.position, patrolTarget) < 0.6f || stateTime > 6f)
                {
                    PickPatrolTarget();
                    stateTime = 0f;
                }
                if (p.CanSee)
                    ChangeState(State.Chase);
                else if (p.State == Awareness.Suspicious)
                    ChangeState(State.Investigate);
                else if (p.State == Awareness.Searching)
                    ChangeState(State.Search);
                break;

            case State.Investigate:
            case State.Search:
                if (p.CanSee)
                {
                    ChangeState(State.Chase);
                    break;
                }
                if (p.State == Awareness.Unaware)
                {
                    ChangeState(State.Patrol);
                    break;
                }
                if (state == State.Investigate && p.State == Awareness.Searching)
                    state = State.Search;
                SearchBehaviour(dt, state == State.Search ? moveSpeed * 0.9f : moveSpeed * 0.65f);
                break;

            case State.Chase:
                if (!p.CanSee)
                {
                    ChangeState(State.Search);
                    break;
                }
                // Aggressive: kepung dulu dari sisi/belakang, baru masuk jarak serang.
                flanking = TacticsDirector.Flanking && dist > attackRange + 0.6f
                    && TacticsDirector.FlankPoint(this, e => e is SkeletonAI sk && (sk.state == State.Chase || sk.state == State.Hold), 2.2f, out flankPoint)
                    && CapyMath.FlatDistance(transform.position, flankPoint) > 0.8f;
                MoveTowards(flanking ? flankPoint : Player.transform.position, moveSpeed, dt);
                if (dist < attackRange)
                    ChangeState(TacticsDirector.TryTakeToken(this) ? State.WindUp : State.Hold);
                break;

            case State.WindUp:
                desiredVelocity = Vector3.zero;
                if (stateTime < windUpTime * 0.6f)
                {
                    lungeDir = CapyMath.DirectionTo(transform.position, Player.transform.position);
                    if (telegraph != null)
                        telegraph.SetLine(transform.position, lungeDir);
                }
                FaceTowards(lungeDir, 20f);
                if (stateTime >= windUpTime)
                    ChangeState(State.Attack);
                break;

            case State.Attack:
                desiredVelocity = lungeDir * lungeSpeed;
                if (!attackHit)
                {
                    Vector3 toPlayer = (Player.transform.position - transform.position).Flat();
                    float reach = radius + Player.Radius + 0.9f;
                    if (toPlayer.magnitude < reach && Vector3.Dot(toPlayer.normalized, lungeDir) > 0.1f)
                    {
                        Player.Health.TakeDamage(attackDamage * damageScale, transform.position);
                        attackHit = true;
                    }
                }
                if (stateTime >= lungeTime)
                    ChangeState(State.Recover);
                break;

            case State.Recover:
                desiredVelocity = Vector3.zero;
                if (Player != null)
                    FaceTowards(CapyMath.DirectionTo(transform.position, Player.transform.position), 10f);
                if (stateTime >= recoverTime)
                    ChangeState(p.CanSee ? State.Chase : (p.HasMemory ? State.Search : State.Patrol));
                break;
        }

        Animate(dt);
    }

    // ------------------------------------------------------------ memory: mencari Capy

    private void BeginSearchAt(Vector3 point)
    {
        searchPoint = point;
        knownStimulusTime = Perception.LastStimulusTime;
        scanning = false;
        searchMoveTimer = 0f;
    }

    private void SearchBehaviour(float dt, float speed)
    {
        Perception p = Perception;

        // Ada informasi baru (suara lain, laporan teman): langsung menuju posisi terbaru.
        if (p.LastStimulusTime > knownStimulusTime + 0.01f)
            BeginSearchAt(p.LastKnownPosition);

        if (!scanning)
        {
            searchMoveTimer += dt;
            MoveTowards(searchPoint, speed, dt);
            if (CapyMath.FlatDistance(transform.position, searchPoint) < 0.7f || searchMoveTimer > 4f)
            {
                scanning = true;
                scanTimer = 0f;
                scanBase = Forward;
            }
            return;
        }

        // Melihat sekeliling: menyapu kiri-kanan supaya vision cone memeriksa sekitar.
        desiredVelocity = Vector3.zero;
        scanTimer += dt;
        Vector3 look = Quaternion.Euler(0f, Mathf.Sin(scanTimer * 3f) * 80f, 0f) * scanBase;
        FaceTowards(look, 9f);
        if (scanTimer > 1.6f)
        {
            Vector3 lkp = p.LastKnownPosition;
            Vector3 next;
            if (Room != null && Room.Grid != null && Room.Grid.BestPoint(q => -Mathf.Abs(CapyMath.FlatDistance(q, lkp) - 2.5f) + Random.value, 16, out next))
                searchPoint = next;
            else
                searchPoint = lkp + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
            scanning = false;
            searchMoveTimer = 0f;
        }
    }

    private void MoveTowards(Vector3 target, float speed, float dt)
    {
        Vector3 pos = transform.position;
        NavGrid grid = Room != null ? Room.Grid : null;
        directChase = grid == null || CapyMath.HasLineOfSight(pos, target, radius * 0.9f);

        Vector3 steer;
        if (directChase)
        {
            path.Clear();
            steer = Steering.Seek(pos, target, speed);
        }
        else
        {
            repathTimer -= dt;
            if (repathTimer <= 0f || pathIndex >= path.Count)
            {
                grid.FindPath(pos, target, path);
                pathIndex = path.Count > 1 ? 1 : 0;
                repathTimer = 0.4f;
            }

            if (pathIndex < path.Count && CapyMath.FlatDistance(pos, path[pathIndex]) < 0.45f)
                pathIndex++;

            Vector3 next = pathIndex < path.Count ? path[pathIndex] : target;
            steer = Steering.Seek(pos, next, speed);
        }

        Vector3 separation = Steering.Separation(this, 0.9f, Active) * speed;
        desiredVelocity = Vector3.ClampMagnitude(steer + separation * 0.8f, speed);
        if (desiredVelocity.sqrMagnitude > 0.1f)
            FaceTowards(desiredVelocity, 10f);
    }

    private void PickPatrolTarget()
    {
        Vector3 pos = transform.position;
        Vector3 point;
        if (Room != null && Room.Grid != null && Room.Grid.BestPoint(p => -Mathf.Abs(CapyMath.FlatDistance(p, pos) - 3.5f) + Random.value, 20, out point))
            patrolTarget = point;
        else
            patrolTarget = pos + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
    }

    // Kabur ke sel grid yang jauh dari Capy (tetap dalam ruangan).
    private void PickFleePoint()
    {
        Vector3 player = Player.transform.position;
        Vector3 me = transform.position;
        Vector3 point;
        if (Room != null && Room.Grid != null && Room.Grid.BestPoint(q => CapyMath.FlatDistance(q, player) - CapyMath.FlatDistance(q, me) * 0.3f + Random.value, 24, out point))
            fleePoint = point;
        else
            fleePoint = me + CapyMath.DirectionTo(player, me) * 4f;
    }

    protected override void OnDeath()
    {
        TacticsDirector.ReleaseToken(this);
        if (telegraph != null)
        {
            Destroy(telegraph.gameObject);
            telegraph = null;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        TacticsDirector.ReleaseToken(this);
        if (telegraph != null)
        {
            Destroy(telegraph.gameObject);
            telegraph = null;
        }
    }

    private void Animate(float dt)
    {
        float speed01 = Mathf.Clamp01((rb != null ? rb.linearVelocity.Flat().magnitude : 0f) / Mathf.Max(0.1f, moveSpeed));
        walkPhase += dt * 11f * speed01;

        if (body != null)
        {
            float shake = state == State.WindUp ? Mathf.Sin(Time.time * 60f) * 0.03f : 0f;
            body.localPosition = new Vector3(shake, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.08f * speed01, 0f);
            float lean = state == State.WindUp ? -12f : (state == State.Attack ? 18f : speed01 * 6f);
            body.localRotation = Quaternion.Euler(lean, 0f, Mathf.Sin(walkPhase) * 4f * speed01);
        }

        if (legL != null)
        {
            legL.localRotation = Quaternion.Euler(Mathf.Sin(walkPhase) * 30f * speed01, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-Mathf.Sin(walkPhase) * 30f * speed01, 0f, 0f);
        }

        if (swordPivot != null)
        {
            float angle;
            if (state == State.WindUp)
                angle = -110f * Mathf.Clamp01(stateTime / (windUpTime * 0.5f));
            else if (state == State.Attack)
                angle = Mathf.Lerp(-110f, 70f, Mathf.Clamp01(stateTime / lungeTime));
            else if (state == State.Recover)
                angle = Mathf.Lerp(70f, 0f, Mathf.Clamp01(stateTime / recoverTime));
            else
                angle = Mathf.Sin(walkPhase) * 12f;
            swordPivot.localRotation = swordBase * Quaternion.Euler(angle, 0f, 0f);
        }
    }

    public override void DrawAIDebug()
    {
        Vector3 p = transform.position + Vector3.up * 0.1f;
        AIDebugDraw.Circle(p, attackRange, new Color(1f, 0.3f, 0.2f, 0.45f), 0.05f, 24);

        if (TacticsDirector.HasToken(this))
            AIDebugDraw.Circle(p, 0.75f, new Color(1f, 0.25f, 0.2f, 0.9f), 0.07f, 20);
        if (state == State.Chase && flanking)
            AIDebugDraw.Circle(flankPoint + Vector3.up * 0.1f, 0.4f, new Color(1f, 0.5f, 0.1f, 0.95f), 0.06f, 16);

        bool moving = state == State.Chase || state == State.Patrol || state == State.Flee || state == State.Hold || ((state == State.Search || state == State.Investigate) && !scanning);
        if (moving)
        {
            if (directChase || path.Count == 0)
            {
                Vector3 target = state == State.Chase ? (flanking ? flankPoint : Player.transform.position)
                    : state == State.Flee ? fleePoint : (state == State.Patrol ? patrolTarget : searchPoint);
                AIDebugDraw.Line(p, target + Vector3.up * 0.1f, new Color(1f, 0.9f, 0.4f, 0.6f), 0.06f);
            }
            else
            {
                AIDebugDraw.Path(path.GetRange(pathIndex, path.Count - pathIndex), p, new Color(0.3f, 0.95f, 1f, 0.95f));
            }
        }
    }
}
