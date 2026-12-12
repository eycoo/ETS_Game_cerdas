using UnityEngine;

// GOBLIN BOMBER — teknik AI: FSM + TACTICAL DISTANCE + LOB BOMB (AoE telegraph).
// Menjaga jarak menengah-jauh, mundur bila Capy terlalu dekat, lalu melempar bom melengkung
// dengan lingkaran tanda bahaya merah ke arah posisi Capy.
public class GoblinBomberAI : EnemyBase
{
    public enum State { Reposition, WindUp, Cooldown, Retreat }

    [Header("Goblin Bomber FSM")]
    [SerializeField] private float preferredMin = 5.2f;
    [SerializeField] private float preferredMax = 8.8f;
    [SerializeField] private float retreatDist = 3.6f;
    [SerializeField] private float windUpTime = 0.65f;
    [SerializeField] private float cooldownTime = 2.1f;
    [SerializeField] private float bombDamage = 18f;
    [SerializeField] private float bombFlightTime = 0.95f;
    [SerializeField] private Transform body;
    [SerializeField] private Transform legL;
    [SerializeField] private Transform legR;
    [SerializeField] private Transform armL;
    [SerializeField] private Transform armR;

    private State state = State.Reposition;
    private float stateTime;
    private float strafeSign = 1f;
    private float hopPhase;
    private Vector3 aimTarget;

    public override string AITechnique => "FSM";
    public override string AIState => state.ToString().ToUpper();
    public override Color AIColor => new Color(1f, 0.55f, 0.2f);
    protected override bool UsesPerception => true;

    protected override void ConfigurePerception(Perception p)
    {
        p.viewDistance = 12f;
        p.viewAngle = 150f;
        p.closeSense = 3.5f;
        p.memoryDuration = 6f;
    }

    protected override void ApplyAIScaling(float cooldownDivisor, float sightMultiplier)
    {
        cooldownTime /= cooldownDivisor;
    }

    protected override void Awake()
    {
        base.Awake();
        if (body == null && visualRoot != null)
            body = visualRoot.Find("Body");
        strafeSign = Random.value < 0.5f ? -1f : 1f;
    }

    protected override void OnSpawned()
    {
        state = State.Reposition;
        stateTime = 0f;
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
        Vector3 dir = dist > 0.01f ? toPlayer / dist : Vector3.forward;
        float distMult = TacticsDirector.ArcherDistanceMultiplier;

        // Hormati Perception: jika belum sadar akan Capy, berdiam/waspada; jika hanya ingat LKP, dekati LKP.
        if (Perception != null && !Perception.HasMemory && state != State.WindUp)
        {
            desiredVelocity = Vector3.zero;
            AnimateBody();
            return;
        }
        bool canSee = Perception == null || Perception.CanSee;
        if (!canSee && state == State.Reposition)
        {
            Vector3 toLkp = (Perception.LastKnownPosition - transform.position).Flat();
            if (toLkp.magnitude > 1.2f)
            {
                Vector3 lkpDir = toLkp.normalized;
                FaceTowards(lkpDir, 10f);
                desiredVelocity = lkpDir * (moveSpeed * 0.85f);
            }
            else
            {
                desiredVelocity = Vector3.zero;
            }
            AnimateBody();
            return;
        }

        switch (state)
        {
            case State.Reposition:
                FaceTowards(dir, 10f);
                if (dist < retreatDist * distMult)
                {
                    state = State.Retreat;
                    stateTime = 0f;
                    break;
                }
                if (dist > preferredMax * distMult)
                    desiredVelocity = dir * moveSpeed;
                else
                {
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * strafeSign;
                    desiredVelocity = side * (moveSpeed * 0.65f);
                }
                if (stateTime >= 0.7f && dist <= preferredMax * distMult + 1.5f)
                {
                    aimTarget = p.transform.position + p.Velocity.Flat() * 0.35f;
                    if (Room != null) aimTarget = Room.ClampInside(aimTarget, 1.2f);
                    state = State.WindUp;
                    stateTime = 0f;
                }
                break;

            case State.WindUp:
                desiredVelocity = Vector3.zero;
                FaceTowards((aimTarget - transform.position).Flat(), 14f);
                if (stateTime >= windUpTime)
                {
                    ThrowBomb(aimTarget);
                    state = State.Cooldown;
                    stateTime = 0f;
                }
                break;

            case State.Cooldown:
                FaceTowards(dir, 8f);
                if (dist < retreatDist * distMult)
                {
                    state = State.Retreat;
                    stateTime = 0f;
                    break;
                }
                desiredVelocity = Vector3.Cross(Vector3.up, dir) * (strafeSign * moveSpeed * 0.45f);
                if (stateTime >= cooldownTime)
                {
                    strafeSign = -strafeSign;
                    state = State.Reposition;
                    stateTime = 0f;
                }
                break;

            case State.Retreat:
                Vector3 away = -dir;
                FaceTowards(away, 12f);
                desiredVelocity = away * (moveSpeed * 1.15f);
                if (Room != null && !Room.Contains(transform.position + away * 1.2f, 1.2f))
                    desiredVelocity = Vector3.Cross(Vector3.up, dir) * (strafeSign * moveSpeed);
                if (dist >= preferredMin * distMult || stateTime >= 1.2f)
                {
                    state = State.Reposition;
                    stateTime = 0f;
                }
                break;
        }

        AnimateBody();
    }

    private void ThrowBomb(Vector3 target)
    {
        GameDatabase db = GameDatabase.I;
        if (db == null || db.rock == null) return;
        GameObject go = Instantiate(db.rock, transform.position + Vector3.up * 1.3f, Quaternion.identity);
        go.transform.localScale = Vector3.one * 0.85f;
        LobProjectile lob = go.GetComponent<LobProjectile>();
        if (lob != null)
            lob.Launch(transform.position + Vector3.up * 1.3f, target, bombFlightTime, 3.6f, bombDamage * damageScale);
        AudioManager.Sfx("throw", 0.65f);
    }

    private void AnimateBody()
    {
        if (body == null) return;
        float spd = desiredVelocity.magnitude;
        float legSwing = 0f;
        if (state == State.WindUp)
        {
            float s = 1f + Mathf.Sin(stateTime * 18f) * 0.06f;
            body.localScale = new Vector3(s, 1f / s, s);
            body.localPosition = new Vector3(0f, 0.08f, 0f);
        }
        else if (spd > 0.2f)
        {
            hopPhase += Time.deltaTime * (spd * 3f);
            legSwing = Mathf.Sin(hopPhase) * 28f;
            body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(hopPhase)) * 0.12f, 0f);
            body.localScale = Vector3.Lerp(body.localScale, Vector3.one, 12f * Time.deltaTime);
        }
        else
        {
            body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, 10f * Time.deltaTime);
            body.localScale = Vector3.Lerp(body.localScale, Vector3.one, 10f * Time.deltaTime);
        }

        if (legL != null) legL.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
        float armRAngle = state == State.WindUp ? -55f : (state == State.Cooldown && stateTime < 0.25f ? 55f : -legSwing * 0.5f);
        if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(armRAngle, 0f, 0f), 15f * Time.deltaTime);
        if (armL != null) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(legSwing * 0.5f, 0f, 0f), 12f * Time.deltaTime);
    }
}
