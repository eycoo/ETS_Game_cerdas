using System.Collections.Generic;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CapyML
{
    /// <summary>
    /// Unity ML-Agents (PPO) untuk CapyConquest:
    /// Capybara belajar mengumpulkan Yuzu di arena sambil menghindari musuh Goo dan dinding.
    /// Vector Observation Size: 17 | Continuous Actions: 2 (moveX, moveZ).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CapyMLAgent : Agent
    {
        public static readonly List<CapyMLAgent> AllAgents = new List<CapyMLAgent>();
        public static int TotalEpisodes;
        public static int TotalYuzuCollected;
        public static float BestEpisodeReward = float.NegativeInfinity;
        public static float LastEpisodeReward;
        private static readonly Queue<float> RecentRewards = new Queue<float>();
        private const int RecentWindow = 20;

        public static float AverageRecentReward
        {
            get
            {
                if (RecentRewards.Count == 0) return 0f;
                float sum = 0f;
                foreach (float r in RecentRewards) sum += r;
                return sum / RecentRewards.Count;
            }
        }

        [Header("Arena References")]
        public Transform yuzuTarget;
        public MLArenaHazard[] hazards;
        public Renderer floorRenderer;

        [Header("Movement & Arena")]
        public float moveSpeed = 7.5f;
        public float arenaHalfExtent = 6.2f;
        public float collectRadius = 1.15f;
        public float hazardHitRadius = 1.05f;
        public float hazardSpeed = 2.8f;

        [Header("Rewards")]
        public float yuzuReward = 1.0f;
        public float hazardPenalty = -1.0f;
        public float wallPenalty = -0.5f;
        public float stepPenalty = -0.0008f;
        public float distanceShapingScale = 0.015f;

        [Header("Demo")]
        [Tooltip("Heuristic gerak acak (untuk rekaman 'Before Training').")]
        public bool enableRandomHeuristic;

        private Rigidbody rb;
        private float prevDistToYuzu;
        private Color baseFloorColor = new Color(0.20f, 0.25f, 0.22f, 1f);
        private float flashTimer;
        private Color flashColor;
        private MaterialPropertyBlock mpb;
        private float currentEpisodeReward;
        private int yuzuInEpisode;
        private bool episodeStarted;

        public int YuzuInEpisode => yuzuInEpisode;
        public float CurrentEpisodeReward => currentEpisodeReward;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllAgents.Clear();
            ResetStats();
        }

        public static void ResetStats()
        {
            TotalEpisodes = 0;
            TotalYuzuCollected = 0;
            BestEpisodeReward = float.NegativeInfinity;
            LastEpisodeReward = 0f;
            RecentRewards.Clear();
        }

        public override void Initialize()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            mpb = new MaterialPropertyBlock();

            if (!AllAgents.Contains(this))
                AllAgents.Add(this);
        }

        private void OnDestroy()
        {
            AllAgents.Remove(this);
        }

        public override void OnEpisodeBegin()
        {
            if (rb == null)
            {
                rb = GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.useGravity = false;
                    rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
                }
            }
            if (mpb == null)
                mpb = new MaterialPropertyBlock();

            if (episodeStarted)
            {
                RecordEpisodeStats(currentEpisodeReward);
            }
            episodeStarted = true;

            currentEpisodeReward = 0f;
            yuzuInEpisode = 0;

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            transform.localPosition = new Vector3(
                Random.Range(-2.5f, 2.5f),
                0f,
                Random.Range(-2.5f, 2.5f)
            );

            SpawnYuzuSafe();

            if (hazards != null)
            {
                for (int i = 0; i < hazards.Length; i++)
                {
                    if (hazards[i] == null) continue;
                    Vector3 spawn = PickPositionFarFrom(transform.localPosition, 3.8f, arenaHalfExtent - 0.7f);
                    hazards[i].HalfExtent = arenaHalfExtent - 0.5f;
                    hazards[i].ResetHazard(transform, spawn, hazardSpeed + i * 0.4f);
                }
            }

            prevDistToYuzu = FlatDist(transform.localPosition, yuzuTarget != null ? yuzuTarget.localPosition : Vector3.zero);
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            float invHalf = 1f / Mathf.Max(0.1f, arenaHalfExtent);
            float invSpan = 1f / Mathf.Max(0.1f, arenaHalfExtent * 2f);

            // 1. Posisi lokal agent (2 floats)
            Vector3 p = transform.localPosition;
            sensor.AddObservation(p.x * invHalf);
            sensor.AddObservation(p.z * invHalf);

            // 2. Kecepatan agent (2 floats)
            Vector3 v = rb != null ? rb.linearVelocity : Vector3.zero;
            sensor.AddObservation(Mathf.Clamp(v.x / moveSpeed, -1f, 1f));
            sensor.AddObservation(Mathf.Clamp(v.z / moveSpeed, -1f, 1f));

            // 3. Relatif terhadap target Yuzu (3 floats)
            if (yuzuTarget != null)
            {
                Vector3 d = yuzuTarget.localPosition - p;
                sensor.AddObservation(d.x * invSpan);
                sensor.AddObservation(d.z * invSpan);
                sensor.AddObservation(Mathf.Clamp01(FlatDist(p, yuzuTarget.localPosition) * invSpan));
            }
            else
            {
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
            }

            // 4. Relatif terhadap 2 musuh Goo (6 floats)
            for (int i = 0; i < 2; i++)
            {
                if (hazards != null && i < hazards.Length && hazards[i] != null)
                {
                    Vector3 dh = hazards[i].transform.localPosition - p;
                    sensor.AddObservation(dh.x * invSpan);
                    sensor.AddObservation(dh.z * invSpan);
                    sensor.AddObservation(Mathf.Clamp01(FlatDist(p, hazards[i].transform.localPosition) * invSpan));
                }
                else
                {
                    sensor.AddObservation(1f);
                    sensor.AddObservation(1f);
                    sensor.AddObservation(1f);
                }
            }

            // 5. Jarak ke 4 dinding arena (4 floats) -> Total = 17 floats
            sensor.AddObservation(Mathf.Clamp01((p.x + arenaHalfExtent) * invSpan));
            sensor.AddObservation(Mathf.Clamp01((arenaHalfExtent - p.x) * invSpan));
            sensor.AddObservation(Mathf.Clamp01((p.z + arenaHalfExtent) * invSpan));
            sensor.AddObservation(Mathf.Clamp01((arenaHalfExtent - p.z) * invSpan));
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            float moveX = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
            float moveZ = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

            Vector3 dir = new Vector3(moveX, 0f, moveZ);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            rb.linearVelocity = dir * moveSpeed;
            if (dir.sqrMagnitude > 0.02f)
            {
                transform.localRotation = Quaternion.Slerp(
                    transform.localRotation,
                    Quaternion.LookRotation(dir, Vector3.up),
                    15f * Time.fixedDeltaTime
                );
            }

            // Step penalty kecil agar efisien
            AddTrackedReward(stepPenalty);

            // Distance shaping ke Yuzu
            if (yuzuTarget != null)
            {
                float dist = FlatDist(transform.localPosition, yuzuTarget.localPosition);
                float delta = prevDistToYuzu - dist;
                AddTrackedReward(Mathf.Clamp(delta * distanceShapingScale, -0.02f, 0.02f));
                prevDistToYuzu = dist;

                if (dist <= collectRadius)
                {
                    yuzuInEpisode++;
                    TotalYuzuCollected++;
                    AddTrackedReward(yuzuReward);
                    TriggerFloorFlash(new Color(0.22f, 0.72f, 0.35f, 1f));
                    SpawnYuzuSafe();
                    prevDistToYuzu = FlatDist(transform.localPosition, yuzuTarget.localPosition);
                }
            }

            // Cek tabrakan dinding
            Vector3 p = transform.localPosition;
            if (Mathf.Abs(p.x) >= arenaHalfExtent || Mathf.Abs(p.z) >= arenaHalfExtent)
            {
                AddTrackedReward(wallPenalty);
                TriggerFloorFlash(new Color(0.82f, 0.45f, 0.15f, 1f));
                RecordEpisodeStats(currentEpisodeReward);
                currentEpisodeReward = 0f;
                yuzuInEpisode = 0;
                episodeStarted = false;
                EndEpisode();
                return;
            }

            // Cek tabrakan musuh Goo
            if (hazards != null)
            {
                for (int i = 0; i < hazards.Length; i++)
                {
                    if (hazards[i] == null) continue;
                    if (FlatDist(p, hazards[i].transform.localPosition) <= hazardHitRadius)
                    {
                        AddTrackedReward(hazardPenalty);
                        TriggerFloorFlash(new Color(0.85f, 0.20f, 0.20f, 1f));
                        RecordEpisodeStats(currentEpisodeReward);
                        currentEpisodeReward = 0f;
                        yuzuInEpisode = 0;
                        EndEpisode();
                        return;
                    }
                }
            }
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var cont = actionsOut.ContinuousActions;
            if (enableRandomHeuristic)
            {
                cont[0] = UnityEngine.Random.Range(-1f, 1f);
                cont[1] = UnityEngine.Random.Range(-1f, 1f);
                return;
            }

            float x = 0f;
            float z = 0f;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
            }

            cont[0] = x;
            cont[1] = z;
        }

        private void Update()
        {
            if (yuzuTarget != null)
            {
                yuzuTarget.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
            }

            if (floorRenderer != null && flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(flashTimer / 0.35f);
                Color c = Color.Lerp(baseFloorColor, flashColor, t);
                floorRenderer.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                mpb.SetColor("_Color", c);
                floorRenderer.SetPropertyBlock(mpb);
            }
        }

        private void AddTrackedReward(float r)
        {
            AddReward(r);
            currentEpisodeReward += r;
        }

        private void TriggerFloorFlash(Color color)
        {
            flashColor = color;
            flashTimer = 0.35f;
        }

        private void SpawnYuzuSafe()
        {
            if (yuzuTarget == null) return;
            yuzuTarget.localPosition = PickPositionFarFrom(transform.localPosition, 2.8f, arenaHalfExtent - 1.1f);
        }

        private static Vector3 PickPositionFarFrom(Vector3 avoid, float minDist, float limit)
        {
            for (int attempt = 0; attempt < 25; attempt++)
            {
                Vector3 candidate = new Vector3(
                    Random.Range(-limit, limit),
                    0f,
                    Random.Range(-limit, limit)
                );
                if (FlatDist(candidate, avoid) >= minDist)
                    return candidate;
            }
            return new Vector3(limit * 0.7f, 0f, limit * 0.7f);
        }

        private static float FlatDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static void RecordEpisodeStats(float episodeReward)
        {
            TotalEpisodes++;
            LastEpisodeReward = episodeReward;
            if (episodeReward > BestEpisodeReward)
                BestEpisodeReward = episodeReward;

            RecentRewards.Enqueue(episodeReward);
            while (RecentRewards.Count > RecentWindow)
                RecentRewards.Dequeue();
        }
    }
}
