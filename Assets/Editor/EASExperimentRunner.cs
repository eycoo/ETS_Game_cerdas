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

    // Eksperimen standar untuk laporan: 3 profil AutoPilot x DDA ON/OFF, seed sama (PCG ON).
    // Setelah ALLDONE: python Tools/eas_report.py  ->  Docs/eas_report.html (grafik + tabel).
    public const string DefaultQueue =
        "expert_on|expert|1|1|4242;expert_off|expert|0|1|4242;" +
        "human_on|human|1|1|4242;human_off|human|0|1|4242;" +
        "novice_on|novice|1|1|4242;novice_off|novice|0|1|4242";

    [MenuItem("Capy Conquest/6. Run DDA Experiment (ON vs OFF)")]
    public static void RunDefault()
    {
        if (EditorApplication.isPlaying)
            return;
        Run(DefaultQueue);
        Debug.Log("[EAS] Eksperimen dimulai: " + DefaultQueue.Split(';').Length + " run. Log per run di " + Dir + ", dataset ML di " + DDADataset.FilePath);
    }

    // Data tambahan untuk melatih SkillModel (ML): seed lain, DDA ON dan OFF supaya variasi difficulty luas.
    public const string DatasetQueue =
        "expert_s101|expert|1|1|101;human_s101|human|1|1|101;novice_s101|novice|1|1|101;" +
        "expert_s202_off|expert|0|1|202;human_s202_off|human|0|1|202;novice_s202_off|novice|0|1|202";

    [MenuItem("Capy Conquest/7. Collect ML Dataset (extra runs)")]
    public static void RunDataset()
    {
        if (EditorApplication.isPlaying)
            return;
        Run(DatasetQueue);
        Debug.Log("[EAS] Pengumpulan data ML dimulai. Setelah selesai: python Tools/ml/train_skill_model.py");
    }

    // Untuk command line: Unity.exe -projectPath . -executeMethod EASExperimentRunner.RunFromCommandLine
    // (eksperimen standar + data ML sekaligus).
    public static void RunDebugHuman101()
    {
        Run("human_s101|human|1|1|101");
    }

    public static void RunFromCommandLine()
    {
        Run(DefaultQueue + ";" + DatasetQueue);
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
                // Kembalikan setting supaya permainan biasa tidak terkunci seed/DDA OFF dari eksperimen.
                GameSettings.FixedSeed = 0;
                GameSettings.AdaptiveDifficulty = true;
                GameSettings.ProceduralRooms = true;
                AutoPilot.HumanLike = false;
                AutoPilot.Novice = false;
                Debug.Log("[EAS] Eksperimen selesai. Jalankan: python Tools/eas_report.py");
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
