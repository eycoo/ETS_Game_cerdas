using System.Text;
using UnityEngine;
using UnityEngine.UI;

// HUD untuk AI Director (DDA) dan PCG.
//  - Badge kecil (selalu tampil): difficulty saat ini dan arah perubahan terakhir.
//  - Panel lengkap (AI Vision, tombol V): metrik pemain, skill score, rule yang dipakai,
//    parameter yang sedang diterapkan ke PCG / Game AI, dan riwayat difficulty.
public class DirectorHUD : MonoBehaviour
{
    public static DirectorHUD I { get; private set; }

    private Canvas canvas;
    private GameObject badge;
    private Image badgeBg;
    private Text badgeText;
    private GameObject panel;
    private Text panelText;
    private Image skillFill;
    private RectTransform lowMark;
    private RectTransform highMark;
    private readonly StringBuilder sb = new StringBuilder(1024);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        I = null;
    }

    public static void Ensure()
    {
        if (I != null)
            return;
        GameObject go = new GameObject("DirectorHUD");
        I = go.AddComponent<DirectorHUD>();
        I.Build();
    }

    private void Build()
    {
        GameDatabase db = GameDatabase.I;
        canvas = UIFactory.Canvas("DirectorHUD", 12);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;

        badgeBg = UIFactory.Image(root, "DDABadge", db.rounded, new Color(0.07f, 0.05f, 0.11f, 0.85f));
        badgeBg.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(168f, -120f), new Vector2(390f, 44f));
        badge = badgeBg.gameObject;
        badgeText = UIFactory.Text(badgeBg.transform, "Text", "", 23, UIFactory.Cream, TextAnchor.MiddleCenter, true, 1.5f);
        badgeText.rectTransform.Stretch();

        Image bg = UIFactory.Image(root, "DirectorPanel", db.rounded, new Color(0.05f, 0.04f, 0.09f, 0.86f));
        bg.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -176f), new Vector2(660f, 560f));
        panel = bg.gameObject;

        Text title = UIFactory.Text(bg.transform, "Title", "AI DIRECTOR  (DDA + PCG)", 30, new Color(1f, 0.78f, 0.35f), TextAnchor.UpperLeft, true);
        title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(620f, 40f));

        // Bar skill score dengan dua penanda threshold.
        Image barBg = UIFactory.Image(bg.transform, "SkillBar", db.rounded, new Color(0.18f, 0.15f, 0.26f, 1f));
        barBg.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -58f), new Vector2(620f, 22f));
        skillFill = UIFactory.Image(barBg.transform, "Fill", db.rounded, new Color(0.45f, 0.85f, 1f));
        RectTransform frt = skillFill.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(0.5f, 1f);
        frt.offsetMin = new Vector2(2f, 2f);
        frt.offsetMax = new Vector2(-2f, -2f);
        lowMark = UIFactory.Image(barBg.transform, "Low", null, new Color(1f, 0.45f, 0.4f), false).rectTransform;
        highMark = UIFactory.Image(barBg.transform, "High", null, new Color(0.5f, 1f, 0.55f), false).rectTransform;

        panelText = UIFactory.Text(bg.transform, "Body", "", 21, UIFactory.Cream, TextAnchor.UpperLeft, false, 1f);
        panelText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -90f), new Vector2(620f, 460f));
        panelText.lineSpacing = 1.05f;
        panel.SetActive(false);
    }

    private static void SetMark(RectTransform rt, float v)
    {
        rt.anchorMin = new Vector2(v, 0f);
        rt.anchorMax = new Vector2(v, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(4f, 8f);
        rt.anchoredPosition = Vector2.zero;
    }

    private static string Hex(Color c)
    {
        return ColorUtility.ToHtmlStringRGB(c);
    }

    private void LateUpdate()
    {
        GameManager gm = GameManager.I;
        AIDirector d = AIDirector.I;
        bool show = gm != null && d != null && gm.State != GameState.GameOver && gm.State != GameState.Victory && !AITestLabActive();
        badge.SetActive(show);
        panel.SetActive(show && gm.AIVision);
        if (!show)
            return;

        // ---------------- badge
        string arrow = d.LastAdjustment == "Increasing" ? "  <color=#FF8A6A>UP</color>" : d.LastAdjustment == "Decreasing" ? "  <color=#7CFF95>DOWN</color>" : "";
        badgeText.text = d.Adaptive ? "DIFFICULTY  " + d.Difficulty.ToString("0.00") + "x" + arrow : "DIFFICULTY  1.00x  <color=#AAAAAA>(DDA OFF)</color>";
        float pulse = Mathf.Clamp01(1f - (Time.unscaledTime - d.LastEvaluationTime) / 1.5f);
        Color baseCol = new Color(0.07f, 0.05f, 0.11f, 0.85f);
        Color flash = d.LastAdjustment == "Increasing" ? new Color(0.7f, 0.25f, 0.15f, 0.95f) : d.LastAdjustment == "Decreasing" ? new Color(0.15f, 0.55f, 0.25f, 0.95f) : baseCol;
        badgeBg.color = Color.Lerp(baseCol, flash, pulse);

        if (!panel.activeSelf)
            return;

        // ---------------- panel
        PlayerPerformanceTracker t = d.Tracker;
        float skillNow = t.WindowOpen ? t.SkillScore : Mathf.Max(0f, d.LastSkill);
        skillFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(skillNow), 1f);
        skillFill.color = skillNow > d.UpperThreshold ? new Color(0.5f, 1f, 0.55f) : skillNow < d.LowerThreshold ? new Color(1f, 0.45f, 0.4f) : new Color(0.45f, 0.85f, 1f);
        SetMark(lowMark, d.LowerThreshold);
        SetMark(highMark, d.UpperThreshold);

        RoomController room = gm.CurrentRoom;
        RoomGenerator.LayoutInfo info = RoomGenerator.GetInfo(room);
        string dim = "#9C98B8";
        string hi = "#FFD27A";

        sb.Length = 0;
        sb.Append("<color=").Append(dim).Append(">1  PLAYER PERFORMANCE</color>  ");
        sb.Append(t.WindowOpen ? "window " + t.WindowTime.ToString("0.0") + " s" : "<color=" + dim + ">menunggu gelombang</color>").Append('\n');
        sb.AppendFormat("   Health {0:0.00}   Kill {1:0.00}   Damage {2:0.00}   Acc {3:0.00}\n", t.HealthScore, t.KillScore, t.DamageScore, t.AccuracyScore);
        sb.AppendFormat("   <color={0}>kills {1}   dmg taken {2:0}   hit {3}/{4}</color>\n", dim, t.Kills, t.DamageTaken, t.Hits, t.Shots);
        sb.AppendFormat("   SKILL = .35H + .30K + .20D + .15A = <color={0}><b>{1:0.00}</b></color>\n", hi, skillNow);

        sb.Append("<color=").Append(dim).Append(">2  DYNAMIC DIFFICULTY</color>  ").Append(d.Adaptive ? "ADAPTIVE" : "<color=#FF8A6A>STATIC (F7)</color>").Append('\n');
        sb.AppendFormat("   Difficulty <color={0}><b>{1:0.00}x</b></color>  (0.75..1.50)   Intensity {2:0.00}\n", hi, d.Difficulty, d.Intensity);
        sb.Append("   Rule: ").Append(d.LastReason).Append('\n');
        sb.Append("   History: ");
        int start = Mathf.Max(0, d.History.Count - 7);
        if (d.History.Count == 0)
            sb.Append("1.00");
        else
            sb.Append(d.History[start].before.ToString("0.00"));
        for (int i = start; i < d.History.Count; i++)
            sb.Append(" > ").Append(d.History[i].after.ToString("0.00"));
        sb.Append('\n');

        sb.Append("<color=").Append(dim).Append(">3  PARAMETER  ->  PCG + GAME AI</color>\n");
        sb.AppendFormat("   Enemy HP x{0:0.00}   DMG x{1:0.00}   Speed x{2:0.00}\n", d.EnemyHealthMultiplier, d.EnemyDamageMultiplier, d.EnemySpeedMultiplier);
        sb.AppendFormat("   AI cooldown x{0:0.00}   Vision x{1:0.00}   Heal drop x{2:0.0}\n", d.AICooldownMultiplier, d.AIPerceptionMultiplier, d.HealDropMultiplier);
        sb.AppendFormat("   Wave budget x{0:0.00}   Spawn dist {1:0.0}   Next cover {2}\n", d.WaveBudgetMultiplier, d.MinSpawnDistance, d.CoverCount);

        sb.Append("<color=").Append(dim).Append(">4  PCG</color>  seed run <color=").Append(hi).Append(">").Append(RoomGenerator.RunSeed).Append("</color>");
        if (info != null)
        {
            sb.AppendFormat("   room seed {0}\n", info.seed);
            sb.AppendFormat("   Cover {0}/{1}   attempts {2}   reach {3:0.000}\n", info.placed, info.requested, info.attempts, info.reachAfter);
            if (info.lastBudget > 0)
                sb.AppendFormat("   Wave: budget {0} -> {1}\n", info.lastBudget, info.lastWave);
        }
        else
        {
            sb.Append(room != null && room.isSafeRoom ? "\n   <color=" + dim + ">safe room (tanpa PCG)</color>\n" : "\n");
        }
        panelText.text = sb.ToString();
    }

    private static bool AITestLabActive()
    {
        GameManager gm = GameManager.I;
        return gm != null && gm.CurrentRoom != null && gm.CurrentRoom.testRoom;
    }
}
