using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Dasar semua musuh: darah, kilatan saat terkena, knockback, efek terbakar, mati + jatuhkan XP,
// dan animasi muncul. Setiap jenis musuh hanya perlu mengisi Think() dengan teknik AI-nya.
// Musuh yang memakai Perception (penglihatan, pendengaran, memori) diperbarui di sini
// sebelum Think(), lalu Think() memutuskan aksi dari apa yang ia lihat atau ingat.
public abstract class EnemyBase : MonoBehaviour
{
    public static readonly List<EnemyBase> Active = new List<EnemyBase>();

    [Header("Identity")]
    [SerializeField] protected string displayName = "Enemy";

    [Header("Stats")]
    [SerializeField] protected float maxHealth = 30f;
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float contactDamage = 10f;
    [SerializeField] protected int xpValue = 1;
    [SerializeField] protected float radius = 0.5f;
    [SerializeField] protected float knockbackResist;
    [SerializeField] protected float healthBarHeight = 1.8f;
    [SerializeField] protected Color bloodColor = Color.white;
    [SerializeField] protected float yuzuDropChance = 0.05f;

    [Header("Visual")]
    [SerializeField] protected Transform visualRoot;

    public string DisplayName => displayName;
    public float MaxHealth => maxHealth;
    public float Health { get; protected set; }
    public bool IsAlive => !isDead;
    public bool IsSpawning { get; private set; }
    public float Radius => radius;
    public float HealthBarHeight => healthBarHeight;
    public float LastHitTime { get; private set; } = -10f;
    public RoomController Room { get; set; }
    public virtual bool IsBoss => false;
    public virtual bool IsFlying => false;
    public virtual bool IsTargetable => !isDead && !IsSpawning;
    public abstract string AITechnique { get; }
    public abstract string AIState { get; }
    // State yang dicatat AILog. Musuh yang AIState-nya berisi fase animasi (misalnya lompatan slime)
    // meng-override ini supaya log hanya berisi perubahan keputusan.
    protected virtual string LoggedState => AIState;
    public virtual Color AIColor => new Color(0.6f, 0.9f, 1f);

    public Perception Perception { get; private set; }
    protected virtual bool UsesPerception => false;
    // DDA -> taktik: radius berbagi info (shared alert) ikut stance (Defensive 6 m, Balanced 9 m, Aggressive 13 m).
    protected virtual float AlertShareRadius => TacticsDirector.AlertShareRadius;

    // Untuk AI Test Lab: persepsi tetap berjalan tetapi musuh tidak bergerak/berpikir.
    public bool TestHold { get; set; }

    protected Rigidbody rb;
    protected Vector3 desiredVelocity;
    protected Vector3 knockbackVelocity;
    protected bool isDead;
    protected float damageTakenMultiplier = 1f;
    protected float damageScale = 1f;
    protected bool aiFrozen;
    private bool scaled;
    protected PlayerController Player => PlayerController.I;

    private MeshRenderer[] renderers;
    private Material[][] originalMaterials;
    private Material[][] flashMaterials;
    private float flashUntil;
    private float lastFlashStart = -10f;
    private bool flashing;
    private float burnUntil;
    private float burnTickTimer;
    private int burnLevel;
    private float squash;
    private Vector3 baseVisualScale = Vector3.one;
    private static int nextDebugId;
    private int debugId;
    private string lastStateKey;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active.Clear();
        nextDebugId = 0;
    }

    protected virtual void Awake()
    {
        debugId = ++nextDebugId;
        rb = GetComponent<Rigidbody>();
        if (visualRoot == null)
            visualRoot = transform;
        baseVisualScale = visualRoot.localScale;
        Health = maxHealth;

        if (UsesPerception)
        {
            Perception = new Perception();
            ConfigurePerception(Perception);
        }

        if (rb != null)
        {
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
        }

        CacheRenderers();
    }

    public void CacheRenderers()
    {
        renderers = visualRoot.GetComponentsInChildren<MeshRenderer>(true);
        originalMaterials = new Material[renderers.Length][];
        flashMaterials = new Material[renderers.Length][];
        Material flash = GameDatabase.I != null ? GameDatabase.I.flashMaterial : null;
        for (int i = 0; i < renderers.Length; i++)
        {
            originalMaterials[i] = renderers[i].sharedMaterials;
            flashMaterials[i] = new Material[originalMaterials[i].Length];
            for (int k = 0; k < flashMaterials[i].Length; k++)
                flashMaterials[i][k] = flash;
        }
    }

    // Untuk AI yang mengganti material (misal kristal Golem jadi merah saat marah).
    // Hanya slot yang berisi salah satu material `from` yang diganti, karena model impor
    // menggabungkan bagian menyala dan tidak menyala dalam satu renderer.
    protected void ReplaceMaterial(Renderer target, Material mat, Material[] from)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != target)
                continue;
            Material[] arr = (Material[])originalMaterials[i].Clone();
            for (int k = 0; k < arr.Length; k++)
            {
                if (System.Array.IndexOf(from, arr[k]) >= 0)
                    arr[k] = mat;
            }
            originalMaterials[i] = arr;
            if (!flashing)
                renderers[i].sharedMaterials = arr;
        }
    }

    protected virtual void OnEnable()
    {
        if (!Active.Contains(this))
            Active.Add(this);
    }

    protected virtual void OnDisable()
    {
        Active.Remove(this);
    }

    protected virtual void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    protected virtual float SpawnDuration => 0.4f;

    private IEnumerator SpawnRoutine()
    {
        IsSpawning = true;
        float t = 0f;
        while (t < SpawnDuration)
        {
            t += Time.deltaTime;
            float k = CapyMath.EaseOutBack(Mathf.Clamp01(t / SpawnDuration));
            visualRoot.localScale = baseVisualScale * Mathf.Max(0.01f, k);
            yield return null;
        }
        visualRoot.localScale = baseVisualScale;
        IsSpawning = false;
        OnSpawned();
    }

    protected virtual void OnSpawned()
    {
    }

    protected virtual void Update()
    {
        if (isDead)
            return;

        UpdateFlash();
        UpdateBurn();
        if (isDead)
            return;
        UpdateSquash();

        GameManager gm = GameManager.I;
        bool playing = gm == null || gm.IsPlaying;
        if (IsSpawning || !playing || aiFrozen || Player == null || Player.Health.IsDead)
        {
            desiredVelocity = Vector3.zero;
            IdleAnimation(Time.deltaTime);
            return;
        }

        if (Perception != null)
            UpdatePerception();

        if (TestHold)
        {
            desiredVelocity = Vector3.zero;
            IdleAnimation(Time.deltaTime);
            return;
        }

        Think(Time.deltaTime);
        TrackStateChange();
        TouchDamage();
    }

    protected abstract void Think(float dt);

    // Log perubahan state (AI Debug): hanya mencatat saat nama state berganti, dan hanya
    // selama AI Vision menyala supaya permainan biasa tidak membuat string tiap frame.
    private void TrackStateChange()
    {
        if (!AIDebugDraw.Enabled)
        {
            lastStateKey = null;
            return;
        }
        string state = LoggedState;
        string key = AILog.StateKey(state);
        if (key == lastStateKey)
            return;
        string from = lastStateKey;
        lastStateKey = key;
        if (from == null)
            return;
        string reason = state.Length > key.Length ? state.Substring(key.Length).Trim().Trim('(', ')') : "";
        if (reason.Length == 0 && Perception != null)
            reason = Perception.CanSee ? "melihat Capy" : Perception.State.ToString();
        AILog.StateChange(displayName + " #" + debugId, from, key, reason);
    }

    protected virtual void ConfigurePerception(Perception p)
    {
    }

    // ------------------------------------------------------------------ perception

    private void UpdatePerception()
    {
        Awareness before = Perception.State;
        Perception.Tick(transform.position, Forward, Player.transform.position);
        if (Perception.JustSpotted)
        {
            WorldUI.Mark(transform, healthBarHeight + 0.7f, "!", new Color(1f, 0.3f, 0.25f));
            ShareAlert();
        }
        else if (before != Awareness.Unaware && Perception.State == Awareness.Unaware)
        {
            WorldUI.Mark(transform, healthBarHeight + 0.7f, "...", new Color(0.85f, 0.85f, 0.85f));
        }
    }

    // Shared alert: musuh yang baru melihat Capy memberi tahu teman di dekatnya (satu ruangan).
    private void ShareAlert()
    {
        Vector3 pos = transform.position;
        float r2 = AlertShareRadius * AlertShareRadius;
        for (int i = 0; i < Active.Count; i++)
        {
            EnemyBase other = Active[i];
            if (other == null || other == this || !other.IsAlive || other.Perception == null || other.Room != Room)
                continue;
            if (other.Perception.State == Awareness.Alert || CapyMath.FlatDistanceSq(pos, other.transform.position) > r2)
                continue;
            bool wasUnaware = other.Perception.State == Awareness.Unaware;
            other.Perception.ReceiveAlert(Player.transform.position);
            Noise.RecordAlert(pos, other);
            if (wasUnaware)
                WorldUI.Mark(other.transform, other.healthBarHeight + 0.7f, "!", new Color(1f, 0.6f, 0.2f));
        }
    }

    public void HearNoise(Vector3 source)
    {
        if (Perception == null || isDead || IsSpawning)
            return;
        bool wasUnaware = Perception.State == Awareness.Unaware;
        Perception.Hear(source);
        if (wasUnaware && Perception.State == Awareness.Suspicious)
            WorldUI.Mark(transform, healthBarHeight + 0.7f, "?", new Color(1f, 0.9f, 0.3f));
    }

    // Posisi yang dikejar: Capy jika terlihat, jika tidak posisi terakhir yang diingat.
    protected Vector3 TargetPosition
    {
        get
        {
            if (Perception == null || Perception.CanSee || !Perception.HasMemory)
                return Player.transform.position;
            return Perception.LastKnownPosition;
        }
    }

    public void DrawPerceptionDebug()
    {
        if (Perception == null)
            return;

        Perception p = Perception;
        Vector3 pos = transform.position + Vector3.up * 0.09f;
        Color c = p.StateColor;
        Color edge = c.WithAlpha(0.55f);

        if (p.viewAngle >= 360f)
        {
            AIDebugDraw.Circle(pos, p.viewDistance, edge, 0.05f, 48);
        }
        else
        {
            float half = p.viewAngle * 0.5f;
            Vector3 fwd = Forward;
            Vector3 left = Quaternion.Euler(0f, -half, 0f) * fwd;
            Vector3 right = Quaternion.Euler(0f, half, 0f) * fwd;
            AIDebugDraw.Line(pos, pos + left * p.viewDistance, edge, 0.05f);
            AIDebugDraw.Line(pos, pos + right * p.viewDistance, edge, 0.05f);
            int steps = 18;
            Vector3 prev = pos + left * p.viewDistance;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 d = Quaternion.Euler(0f, -half + p.viewAngle * i / steps, 0f) * fwd;
                Vector3 q = pos + d * p.viewDistance;
                AIDebugDraw.Line(prev, q, edge, 0.05f);
                prev = q;
            }
            AIDebugDraw.Circle(pos, p.closeSense, c.WithAlpha(0.25f), 0.03f, 24);
        }

        if (p.CanSee && Player != null)
        {
            AIDebugDraw.Line(pos, Player.transform.position + Vector3.up * 0.09f, new Color(1f, 0.3f, 0.25f, 0.8f), 0.06f);
        }
        else if (p.HasMemory)
        {
            Vector3 lkp = p.LastKnownPosition + Vector3.up * 0.1f;
            float s = 0.35f;
            Color mc = new Color(1f, 0.6f, 0.2f, 0.95f);
            AIDebugDraw.Line(lkp + new Vector3(-s, 0f, -s), lkp + new Vector3(s, 0f, s), mc, 0.08f);
            AIDebugDraw.Line(lkp + new Vector3(-s, 0f, s), lkp + new Vector3(s, 0f, -s), mc, 0.08f);
            AIDebugDraw.Circle(lkp, 0.55f + Mathf.Sin(Time.time * 6f) * 0.08f, mc, 0.05f, 20);
            AIDebugDraw.Line(pos, lkp, mc.WithAlpha(0.45f), 0.04f);
        }
    }

    // ------------------------------------------------------------------ bantuan AI Test Lab

    public void TestFace(Vector3 dir)
    {
        dir = dir.Flat();
        if (dir.sqrMagnitude > 0.0001f)
            visualRoot.rotation = Quaternion.LookRotation(dir.normalized);
    }

    public void TestSetHealth(float value)
    {
        Health = Mathf.Clamp(value, 1f, maxHealth);
    }

    protected virtual void IdleAnimation(float dt)
    {
    }

    protected virtual void FixedUpdate()
    {
        if (rb == null || rb.isKinematic)
            return;
        Vector3 v = desiredVelocity + knockbackVelocity;
        rb.linearVelocity = new Vector3(v.x, 0f, v.z);
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 35f * Time.fixedDeltaTime);
    }

    protected virtual void TouchDamage()
    {
        if (contactDamage <= 0f)
            return;
        float r = radius + Player.Radius;
        if (CapyMath.FlatDistanceSq(transform.position, Player.transform.position) < r * r)
            Player.Health.TakeDamage(contactDamage, transform.position);
    }

    // ------------------------------------------------------------------ damage

    public virtual void TakeDamage(DamageInfo info)
    {
        if (isDead || IsSpawning)
            return;

        float amount = info.amount * damageTakenMultiplier;
        Health -= amount;
        LastHitTime = Time.time;

        int shown = Mathf.Max(1, Mathf.RoundToInt(amount));
        NumberStyle style = info.burnTick ? NumberStyle.Burn : (info.crit ? NumberStyle.Crit : NumberStyle.Normal);
        WorldUI.Number(transform.position + Vector3.up * healthBarHeight * 0.85f, shown, style);
        if (GameManager.I != null)
            GameManager.I.Stats.damageDealt += shown;

        if (!info.burnTick)
        {
            // Kilatan putih dibatasi frekuensinya supaya musuh tidak putih terus saat dihujani serangan.
            if (Time.time - lastFlashStart > (IsBoss ? 0.4f : 0.16f))
            {
                lastFlashStart = Time.time;
                flashUntil = Time.time + 0.06f;
            }
            squash = 1f;
            if (info.knockback > 0f)
                knockbackVelocity += info.direction.Flat().normalized * info.knockback * (1f - knockbackResist);

            Vector3 hitPoint = transform.position + Vector3.up * healthBarHeight * 0.5f;
            VFX.Sparks(hitPoint, info.crit ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.95f, 0.85f), info.crit ? 14 : 8, 7f);
            AudioManager.Sfx(info.crit ? "crit" : "hit", 0.55f);
            if (info.burnLevel > 0)
            {
                burnLevel = Mathf.Max(burnLevel, info.burnLevel);
                burnUntil = Time.time + 2.2f;
            }
            if (Perception != null && PlayerController.I != null)
                Perception.OnDamaged(PlayerController.I.transform.position);
            OnHit(info);
        }

        if (Health <= 0f)
            Die();
    }

    protected virtual void OnHit(DamageInfo info)
    {
    }

    // Musuh di ruangan lanjut lebih tebal dan lebih sakit (dipanggil RoomController).
    public void ApplyRoomScaling(float healthMultiplier, float damageMultiplier)
    {
        if (scaled)
            return;
        scaled = true;
        maxHealth *= healthMultiplier;
        Health = maxHealth;
        contactDamage *= damageMultiplier;
        damageScale = damageMultiplier;
    }

    // DDA -> Game AI: dipanggil RoomController setelah ApplyRoomScaling, sebelum musuh mulai berpikir.
    // speed dikali, cooldown dibagi, jarak pandang (Perception.viewDistance) dikali. Tiap AI mengatur cooldown-nya sendiri.
    public float CooldownDivisor { get; private set; } = 1f;
    public float SightMultiplier { get; private set; } = 1f;
    private bool directed;

    public void ApplyDirector(float speedMultiplier, float cooldownDivisor, float sightMultiplier)
    {
        if (directed)
            return;
        directed = true;
        moveSpeed *= speedMultiplier;
        CooldownDivisor = Mathf.Max(0.1f, cooldownDivisor);
        SightMultiplier = sightMultiplier;
        if (Perception != null)
            Perception.viewDistance *= sightMultiplier;
        ApplyAIScaling(CooldownDivisor, SightMultiplier);
    }

    protected virtual void ApplyAIScaling(float cooldownDivisor, float sightMultiplier)
    {
    }

    public void Kill()
    {
        if (isDead)
            return;
        Health = 0f;
        Die();
    }

    private void UpdateBurn()
    {
        if (Time.time >= burnUntil)
            return;

        if (Random.value < 20f * Time.deltaTime)
            VFX.Fire(transform.position + Vector3.up * healthBarHeight * 0.45f);

        burnTickTimer -= Time.deltaTime;
        if (burnTickTimer <= 0f)
        {
            burnTickTimer = 0.5f;
            DamageInfo tick = new DamageInfo();
            tick.amount = 3f * burnLevel;
            tick.burnTick = true;
            TakeDamage(tick);
        }
    }

    private void UpdateFlash()
    {
        bool want = Time.time < flashUntil;
        if (want == flashing)
            return;
        flashing = want;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].sharedMaterials = want ? flashMaterials[i] : originalMaterials[i];
        }
    }

    private void UpdateSquash()
    {
        if (IsSpawning)
            return;
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 7f);
        float s = squash * 0.22f;
        visualRoot.localScale = Vector3.Scale(baseVisualScale, new Vector3(1f + s, 1f - s, 1f + s));
    }

    // ------------------------------------------------------------------ death

    protected virtual void Die()
    {
        if (isDead)
            return;
        isDead = true;
        Health = 0f;
        Active.Remove(this);
        desiredVelocity = Vector3.zero;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        if (flashing)
        {
            flashing = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].sharedMaterials = originalMaterials[i];
            }
        }

        DropLoot();
        Vector3 center = transform.position + Vector3.up * healthBarHeight * 0.45f;
        VFX.Poof(center, bloodColor.WithAlpha(0.85f), 14, 1f);
        VFX.Debris(center, bloodColor, 8, 5f);
        AudioManager.Sfx("enemy_die", 0.7f);
        CameraRig.Shake(IsBoss ? 0.9f : 0.12f);

        if (GameManager.I != null)
            GameManager.I.OnEnemyKilled(this);

        OnDeath();

        if (Room != null)
            Room.OnEnemyDied(this);

        StartCoroutine(DeathRoutine());
    }

    protected virtual void OnDeath()
    {
    }

    protected virtual IEnumerator DeathRoutine()
    {
        float t = 0f;
        Vector3 start = visualRoot.localScale;
        while (t < 0.14f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.14f);
            visualRoot.localScale = Vector3.Scale(start, new Vector3(1f + k * 0.4f, Mathf.Max(0.02f, 1f - k), 1f + k * 0.4f));
            yield return null;
        }
        Destroy(gameObject);
    }

    protected virtual void DropLoot()
    {
        int remaining = xpValue;
        while (remaining > 0)
        {
            int v = remaining >= 5 ? 5 : 1;
            remaining -= v;
            XPGem.Spawn(transform.position, v);
        }

        // DDA -> bantuan: peluang heal naik hingga 3x saat difficulty < 1.
        if (Random.value < yuzuDropChance * DifficultyParams.YuzuDropMultiplier)
            YuzuPickup.Spawn(transform.position);
    }

    // ------------------------------------------------------------------ helpers

    protected bool CanSeePlayer()
    {
        return CapyMath.HasLineOfSight(transform.position, Player.transform.position, 0.25f);
    }

    protected float DistanceToPlayer()
    {
        return CapyMath.FlatDistance(transform.position, Player.transform.position);
    }

    // Yang diputar adalah model (visualRoot), bukan Rigidbody, supaya interpolasi fisika tetap mulus.
    protected void FaceTowards(Vector3 dir, float sharpness = 12f)
    {
        dir = dir.Flat();
        if (dir.sqrMagnitude < 0.0001f)
            return;
        Quaternion target = Quaternion.LookRotation(dir.normalized);
        visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, target, 1f - Mathf.Exp(-sharpness * Time.deltaTime));
    }

    protected Vector3 Forward => visualRoot.forward.Flat().normalized;

    public virtual void DrawAIDebug()
    {
    }

    public static EnemyBase FindTarget(Vector3 from, float maxRange)
    {
        EnemyBase best = null;
        float bestScore = float.MaxValue;
        float maxSq = maxRange * maxRange;
        for (int i = 0; i < Active.Count; i++)
        {
            EnemyBase e = Active[i];
            if (e == null || !e.IsTargetable)
                continue;
            float d = CapyMath.FlatDistanceSq(from, e.transform.position);
            if (d > maxSq)
                continue;
            float score = d;
            if (!CapyMath.HasLineOfSight(from, e.transform.position, 0.15f))
                score += 400f;
            if (score < bestScore)
            {
                bestScore = score;
                best = e;
            }
        }
        return best;
    }

    public static EnemyBase FindNearest(Vector3 from, float maxRange, ICollection<EnemyBase> exclude)
    {
        EnemyBase best = null;
        float bestSq = maxRange * maxRange;
        for (int i = 0; i < Active.Count; i++)
        {
            EnemyBase e = Active[i];
            if (e == null || !e.IsTargetable || (exclude != null && exclude.Contains(e)))
                continue;
            float d = CapyMath.FlatDistanceSq(from, e.transform.position);
            if (d < bestSq)
            {
                bestSq = d;
                best = e;
            }
        }
        return best;
    }
}
