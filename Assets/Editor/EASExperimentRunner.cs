using System.IO;
using UnityEditor;
using UnityEngine;

// Menjalankan beberapa run AutoPilot berurutan untuk eksperimen DDA/PCG (EAS).
// Format satu run: "nama|profil|dda|pcg|seed", profil = expert / human / novice.
// Log tiap run disalin ke Temp/eas_runs/<nama>.log, lalu Temp/eas_runs/ALLDONE ditulis.
public static class EASExperimentRunner
{
    private const string QueueKey = "eas_runner_queue";
    private const string CurrentKey = "eas_runner_current";
    private const string Dir = "Temp/eas_runs";

    [InitializeOnLoadMethod]
    private static void Init()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    public static void Run(string runs)
    {
        Directory.CreateDirectory(Dir);
        if (File.Exists(Dir + "/ALLDONE"))
            File.Delete(Dir + "/ALLDONE");
        SessionState.SetString(QueueKey, runs);
        SessionState.SetString(CurrentKey, "");
    }

    private static void Tick()
    {
        string queue = SessionState.GetString(QueueKey, "");
        string current = SessionState.GetString(CurrentKey, "");

        if (current.Length > 0)
        {
            if (EditorApplication.isPlaying || !File.Exists("Temp/autotest.done"))
                return;
            string name = current.Split('|')[0];
            File.Copy("Temp/autotest.log", Dir + "/" + name + ".log", true);
            SessionState.SetString(CurrentKey, "");
            return;
        }

        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            return;

        if (queue.Length == 0)
            return;

        string[] items = queue.Split(';');
        string next = items[0].Trim();
        SessionState.SetString(QueueKey, string.Join(";", items, 1, items.Length - 1));
        if (next.Length == 0)
        {
            if (SessionState.GetString(QueueKey, "").Trim(';').Length == 0)
            {
                SessionState.SetString(QueueKey, "");
                File.WriteAllText(Dir + "/ALLDONE", "done");
            }
            return;
        }

        string[] p = next.Split('|');
        string profile = p[1];
        bool dda = p[2] == "1";
        bool pcg = p[3] == "1";
        int seed = int.Parse(p[4]);
        SessionState.SetString(CurrentKey, next);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(CapySceneBuilder.GameScenePath);
        CapyAutoTest.BeginEAS(3f, profile == "human", profile == "novice", dda, pcg, seed, true);
        EditorApplication.isPlaying = true;

        if (SessionState.GetString(QueueKey, "").Length == 0)
            SessionState.SetString(QueueKey, ";"); // penanda: tulis ALLDONE setelah run terakhir
    }
}
