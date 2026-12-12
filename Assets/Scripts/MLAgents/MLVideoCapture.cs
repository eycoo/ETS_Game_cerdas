using System;
using System.IO;
using Unity.MLAgents.Policies;
using UnityEngine;

namespace CapyML
{
    /// <summary>
    /// Perekam frame otomatis 30fps (Time.captureFramerate = 30) untuk pembuatan video demo.
    /// Aktif hanya jika argumen CLI "-recordDir <folder>" diberikan saat menjalankan build standalone.
    /// Argumen opsional:
    ///   -recordSeconds <float>  (default 15)
    ///   -camera <int>           (-1 = overview, 0 = arena 1, 1 = arena 2)
    ///   -untrained              (paksa Heuristic acak untuk rekaman Before Training)
    /// </summary>
    public class MLVideoCapture : MonoBehaviour
    {
        private bool isRecording;
        private string outputDir;
        private int totalFrames;
        private int capturedFrames;
        private int warmupFrames = 15;
        private bool untrainedDemo;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            float seconds = 15f;
            int camMode = -1;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-recordDir" && i + 1 < args.Length)
                {
                    outputDir = args[i + 1];
                    isRecording = true;
                }
                else if (args[i] == "-recordSeconds" && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s))
                {
                    seconds = Mathf.Clamp(s, 3f, 60f);
                }
                else if (args[i] == "-camera" && i + 1 < args.Length && int.TryParse(args[i + 1], out int c))
                {
                    camMode = c;
                }
                else if (args[i] == "-untrained")
                {
                    untrainedDemo = true;
                }
            }

            if (!isRecording) return;

            Directory.CreateDirectory(outputDir);
            Time.captureFramerate = 30;
            totalFrames = Mathf.RoundToInt(seconds * 30f);

            var hud = GetComponent<MLAgentHUD>();
            if (hud != null)
            {
                hud.SetCameraMode(camMode);
            }
        }

        private void Start()
        {
            if (!isRecording || !untrainedDemo) return;

            // Untuk klip "Before Training", jalankan gerakan acak agar kontras sebelum vs sesudah terlihat jelas
            foreach (CapyMLAgent agent in CapyMLAgent.AllAgents)
            {
                if (agent == null) continue;
                var bp = agent.GetComponent<BehaviorParameters>();
                if (bp != null) bp.BehaviorType = BehaviorType.HeuristicOnly;
                agent.enableRandomHeuristic = true;
            }
        }

        private void LateUpdate()
        {
            if (!isRecording) return;

            if (warmupFrames > 0)
            {
                warmupFrames--;
                return;
            }

            if (capturedFrames >= totalFrames)
            {
                isRecording = false;
                Application.Quit(0);
                return;
            }

            string path = Path.Combine(outputDir, $"frame_{capturedFrames:D05}.png");
            ScreenCapture.CaptureScreenshot(path, 1);
            capturedFrames++;
        }
    }
}
