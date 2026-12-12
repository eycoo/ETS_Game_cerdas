using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CapyML
{
    /// <summary>
    /// Overlay HUD & pengatur kamera untuk demo video dan presentasi Zoom Unity ML-Agents.
    /// Tekan 0 = Overview semua arena, 1 = Fokus Arena #1, Space = Toggle TimeScale (1x / 4x).
    /// </summary>
    public class MLAgentHUD : MonoBehaviour
    {
        public Transform[] arenaCenters;
        public Vector3 overviewPosition = new Vector3(0f, 34f, -24f);
        public Vector3 overviewEuler = new Vector3(54f, 0f, 0f);
        public Vector3 focusOffset = new Vector3(0f, 13.5f, -9.5f);
        public Vector3 focusEuler = new Vector3(55f, 0f, 0f);

        private int focusedArena = -1; // -1 = overview
        private Camera cam;
        private GUIStyle titleStyle;
        private GUIStyle labelStyle;

        private void Awake()
        {
            CapyMLAgent.ResetStats();
            cam = Camera.main;
            ApplyCamera();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit0Key.wasPressedThisFrame)
            {
                focusedArena = -1;
                ApplyCamera();
            }
            else if (kb.digit1Key.wasPressedThisFrame)
            {
                focusedArena = 0;
                ApplyCamera();
            }
            else if (kb.digit2Key.wasPressedThisFrame && arenaCenters != null && arenaCenters.Length > 1)
            {
                focusedArena = 1;
                ApplyCamera();
            }
            else if (kb.digit3Key.wasPressedThisFrame && arenaCenters != null && arenaCenters.Length > 2)
            {
                focusedArena = 2;
                ApplyCamera();
            }
            else if (kb.spaceKey.wasPressedThisFrame)
            {
                Time.timeScale = Time.timeScale > 1.5f ? 1f : 4f;
            }
            else if (kb.escapeKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            }
        }

        /// <summary>-1 = overview, 0..n = fokus ke arena ke-n.</summary>
        public void SetCameraMode(int arenaIndex)
        {
            focusedArena = arenaIndex;
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (focusedArena < 0 || arenaCenters == null || focusedArena >= arenaCenters.Length || arenaCenters[focusedArena] == null)
            {
                cam.transform.position = overviewPosition;
                cam.transform.rotation = Quaternion.Euler(overviewEuler);
            }
            else
            {
                cam.transform.position = arenaCenters[focusedArena].position + focusOffset;
                cam.transform.rotation = Quaternion.Euler(focusEuler);
            }
        }

        private void InitStyles()
        {
            if (titleStyle != null) return;

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 16;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = new Color(1f, 0.86f, 0.35f);

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.fontSize = 13;
            labelStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            InitStyles();

            string modeLabel = "Unknown";
            string modelName = "(No .onnx)";
            if (CapyMLAgent.AllAgents.Count > 0 && CapyMLAgent.AllAgents[0] != null)
            {
                var bp = CapyMLAgent.AllAgents[0].GetComponent<BehaviorParameters>();
                if (bp != null)
                {
                    modeLabel = bp.BehaviorType.ToString();
                    if (bp.Model != null)
                        modelName = bp.Model.name;
                }
            }

            Rect card = new Rect(18, 18, 330, 198);
            Texture2D px = Texture2D.whiteTexture;
            Color old = GUI.color;
            // Drop shadow
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(card.x + 4, card.y + 6, card.width, card.height), px);
            // Fun Yuzu Gold border + 3D bottom lip
            GUI.color = new Color(0.70f, 0.45f, 0.10f, 1f);
            GUI.DrawTexture(card, px);
            GUI.color = new Color(1f, 0.76f, 0.24f, 1f);
            GUI.DrawTexture(new Rect(card.x, card.y, card.width, card.height - 4), px);
            // Warm dark card interior
            GUI.color = new Color(0.10f, 0.08f, 0.16f, 0.95f);
            GUI.DrawTexture(new Rect(card.x + 4, card.y + 4, card.width - 8, card.height - 12), px);
            // Top subtle gloss
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(new Rect(card.x + 10, card.y + 7, card.width - 20, 3), px);
            GUI.color = old;

            GUILayout.BeginArea(new Rect(card.x + 14, card.y + 12, card.width - 28, card.height - 20));
            GUILayout.Label("ML-AGENTS RL (PPO)", titleStyle);
            GUILayout.Label($"{modelName} · {modeLabel} · {CapyMLAgent.AllAgents.Count} Arenas ({Time.timeScale:0.#}x)", labelStyle);
            GUILayout.Space(6);
            string bestStr = float.IsNegativeInfinity(CapyMLAgent.BestEpisodeReward) ? "-" : CapyMLAgent.BestEpisodeReward.ToString("F2");
            GUILayout.Label($"Episodes : {CapyMLAgent.TotalEpisodes}    |    Yuzu : {CapyMLAgent.TotalYuzuCollected}", labelStyle);
            GUILayout.Label($"Avg Rew  : {CapyMLAgent.AverageRecentReward:F2}    |    Best : {bestStr}", labelStyle);
            GUILayout.Space(8);
            GUILayout.Label("[0] All  [1-3] Zoom  [Space] 1x/4x  [Esc] Menu", labelStyle);
            GUILayout.EndArea();
        }
    }
}
