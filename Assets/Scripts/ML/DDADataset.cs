using System.IO;
using UnityEngine;

// Pengumpul data gameplay untuk melatih SkillModel (Machine Learning).
// Setiap evaluation window AI Director = satu baris CSV. Akhir run (mati / menang) juga dicatat
// supaya label "window berikutnya berat" bisa dihitung offline (lihat train_skill_model.py).
// File: <persistentDataPath>/dda_dataset.csv (ditambah terus antar run).
public static class DDADataset
{
    public const string Header = "run,profile,dda,pcg,ml,seed,t,room,wave,duration,health,kill,damage,accuracy,hp_lost,skill,p_struggle,difficulty,d_after,stance,event";

    public static string FilePath => Path.Combine(Application.persistentDataPath, "dda_dataset.csv");

    private static string runId = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        runId = "";
    }

    public static void BeginRun(int seed)
    {
        runId = System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + seed;
    }

    // Profil pemain: pemain sungguhan atau profil AutoPilot (dipakai sebagai info, bukan label).
    public static string Profile
    {
        get
        {
            PlayerController p = PlayerController.I;
            AutoPilot pilot = p != null ? p.GetComponent<AutoPilot>() : null;
            if (pilot == null || !pilot.enabled)
                return "player";
            if (AutoPilot.Novice)
                return "novice";
            return AutoPilot.HumanLike ? "human" : "expert";
        }
    }

    public static void Write(AIDirector.Evaluation e, string evt)
    {
        float t = GameManager.I != null ? GameManager.I.Stats.time : Time.time;
        string line = string.Join(",", new[]
        {
            runId, Profile, AIDirector.DDAEnabled ? "1" : "0", GameSettings.ProceduralRooms ? "1" : "0",
            SkillModel.Enabled && SkillModel.Available ? "1" : "0", AIDirector.I != null ? AIDirector.I.RunSeed.ToString() : "0",
            F(t), e.room.ToString(), (e.wave + 1).ToString(), F(e.duration), F(e.health), F(e.kill), F(e.damage), F(e.accuracy),
            F(e.hpLost), F(e.skill), F(e.pStruggle), F(e.before), F(e.after), TacticsDirector.StanceOf(e.before).ToString(), evt
        });
        Append(line);
    }

    // Akhir run: baris tanpa fitur, hanya penanda event (DEATH / VICTORY).
    public static void WriteEnd(string evt, int room)
    {
        float t = GameManager.I != null ? GameManager.I.Stats.time : Time.time;
        float d = AIDirector.I != null ? AIDirector.I.Difficulty : 1f;
        Append(string.Join(",", new[]
        {
            runId, Profile, AIDirector.DDAEnabled ? "1" : "0", GameSettings.ProceduralRooms ? "1" : "0",
            SkillModel.Enabled && SkillModel.Available ? "1" : "0", AIDirector.I != null ? AIDirector.I.RunSeed.ToString() : "0",
            F(t), room.ToString(), "0", "0", "", "", "", "", "", "", "", F(d), F(d), TacticsDirector.StanceOf(d).ToString(), evt
        }));
    }

    private static void Append(string line)
    {
        try
        {
            if (!File.Exists(FilePath))
                File.WriteAllText(FilePath, Header + "\n");
            File.AppendAllText(FilePath, line + "\n");
        }
        catch (System.Exception)
        {
            // Dataset hanya untuk training offline; gagal tulis tidak boleh mengganggu game.
        }
    }

    private static string F(float v)
    {
        return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
