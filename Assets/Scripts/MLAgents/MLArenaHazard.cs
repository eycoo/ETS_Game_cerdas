using UnityEngine;

namespace CapyML
{
    /// <summary>
    /// Musuh Goo/Slime sederhana di arena ML-Agents.
    /// Bergerak memantul di arena dengan sedikit dorongan ke arah agent (chasing)
    /// sehingga CapyMLAgent harus benar-benar belajar menghindar (evasion/kiting).
    /// </summary>
    public class MLArenaHazard : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float chaseWeight = 0.35f;
        [SerializeField] private float arenaHalfExtent = 5.8f;

        private Vector3 moveDir;
        private Transform targetAgent;

        public float HalfExtent
        {
            get => arenaHalfExtent;
            set => arenaHalfExtent = value;
        }

        public void ResetHazard(Transform agent, Vector3 localStartPos, float speed)
        {
            targetAgent = agent;
            moveSpeed = speed;
            transform.localPosition = localStartPos;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            moveDir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;
        }

        private void FixedUpdate()
        {
            if (targetAgent != null && chaseWeight > 0f)
            {
                Vector3 toAgent = targetAgent.localPosition - transform.localPosition;
                toAgent.y = 0f;
                if (toAgent.sqrMagnitude > 0.01f)
                {
                    moveDir = Vector3.Slerp(moveDir, toAgent.normalized, chaseWeight * Time.fixedDeltaTime * 2f).normalized;
                }
            }

            Vector3 pos = transform.localPosition + moveDir * (moveSpeed * Time.fixedDeltaTime);

            if (pos.x < -arenaHalfExtent)
            {
                pos.x = -arenaHalfExtent;
                moveDir.x = Mathf.Abs(moveDir.x);
            }
            else if (pos.x > arenaHalfExtent)
            {
                pos.x = arenaHalfExtent;
                moveDir.x = -Mathf.Abs(moveDir.x);
            }

            if (pos.z < -arenaHalfExtent)
            {
                pos.z = -arenaHalfExtent;
                moveDir.z = Mathf.Abs(moveDir.z);
            }
            else if (pos.z > arenaHalfExtent)
            {
                pos.z = arenaHalfExtent;
                moveDir.z = -Mathf.Abs(moveDir.z);
            }

            pos.y = 0f;
            transform.localPosition = pos;

            if (moveDir.sqrMagnitude > 0.001f)
            {
                transform.localRotation = Quaternion.LookRotation(moveDir, Vector3.up);
            }
        }
    }
}
