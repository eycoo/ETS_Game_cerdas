using UnityEngine;

// Tampilan AI Director yang ringkas & bergaya card ber-border warna + shading.
// Otomatis tersembunyi di AI Test Lab agar tidak menumpuk di atas checklist skenario uji.
public class DirectorHUD : MonoBehaviour
{
    public static Vector2 BadgeOffset = new Vector2(24f, 168f);

    private GUIStyle badge;
    private GUIStyle title;
    private GUIStyle body;
    private GUIStyle small;
    private Texture2D white;
    private bool panelCollapsed;

    private void Ensure()
    {
        if (badge != null) return;
        white = Texture2D.whiteTexture;
        Font bodyFont = GameDatabase.I != null ? GameDatabase.I.bodyFont : null;
        Font titleFont = GameDatabase.I != null ? GameDatabase.I.titleFont : null;

        badge = new GUIStyle { font = titleFont, fontSize = 20, alignment = TextAnchor.MiddleCenter };
        badge.normal.textColor = Color.white;

        title = new GUIStyle(badge) { fontSize = 16, alignment = TextAnchor.MiddleLeft };

        body = new GUIStyle { font = bodyFont, fontSize = 13, richText = true, wordWrap = false };
        body.normal.textColor = new Color(0.95f, 0.96f, 1f);

        small = new GUIStyle(body) { fontSize = 11, wordWrap = true };
        small.normal.textColor = new Color(0.78f, 0.83f, 0.92f);
    }

    private void OnGUI()
    {
        AIDirector d = AIDirector.I;
        if (d == null || GameManager.I == null) return;
        // Sembunyikan saat di AI Test Lab supaya tidak menumpuk di atas panel T1..T12!
        if (GameManager.I.CurrentRoom != null && GameManager.I.CurrentRoom.testRoom) return;
        if (FindAnyObjectByType<AITestLab>() != null) return;

        Ensure();

        float scale = Screen.height / 1080f;
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        DrawBadge(d);
        if (AIDebugDraw.Enabled && !panelCollapsed)
            DrawCompactPanel(d);

        GUI.matrix = old;
    }

    private void DrawBadge(AIDirector d)
    {
        float since = Time.unscaledTime - d.LastChangeTime;
        float flash = since < 1.2f ? Mathf.Abs(Mathf.Sin(since * Mathf.PI * 4f)) * (1f - since / 1.2f) : 0f;
        Color accent = StanceColor(TacticsDirector.Stance);

        Rect r = new Rect(BadgeOffset.x, BadgeOffset.y, 286f, 40f);
        DrawShadedCard(r, accent, new Color(0.10f, 0.08f, 0.17f, 0.92f), 3f);
        if (flash > 0.01f)
            Fill(r, new Color(accent.r, accent.g, accent.b, 0.35f * flash));

        string stanceTxt = !AIDirector.DDAEnabled ? "DDA OFF" : TacticsDirector.Stance.ToString().ToUpper();
        string chev = AIDebugDraw.Enabled ? (panelCollapsed ? "  [+]" : "  [-]") : "";
        badge.normal.textColor = Color.Lerp(Color.white, accent, 0.25f + 0.5f * flash);
        GUI.Label(new Rect(r.x + 8f, r.y - 1f, r.width - 16f, r.height),
            "D " + d.Difficulty.ToString("0.00") + "  ·  " + stanceTxt + chev, badge);
        if (AIDebugDraw.Enabled && GUI.Button(r, GUIContent.none, GUIStyle.none))
            panelCollapsed = !panelCollapsed;
    }

    private void DrawCompactPanel(AIDirector d)
    {
        float w = 345f;
        float h = 485f;
        Rect r = new Rect(BadgeOffset.x, BadgeOffset.y + 50f, w, h);
        Color accent = StanceColor(TacticsDirector.Stance);
        DrawShadedCard(r, accent, new Color(0.09f, 0.07f, 0.16f, 0.93f), 3f);

        float x = r.x + 14f;
        float y = r.y + 12f;
        float cw = w - 28f;

        // Header + status chips
        title.normal.textColor = accent;
        GUI.Label(new Rect(x, y, cw, 22f), "AI DIRECTOR", title);
        string status = string.Format("DDA <b>{0}</b> · ML <b>{1}</b> · Seed {2}",
            AIDirector.DDAEnabled ? "ON" : "OFF",
            !SkillModel.Available ? "-" : (SkillModel.Enabled ? "ON" : "OFF"),
            d.RunSeed);
        GUI.Label(new Rect(x + 112f, y + 2f, cw - 112f, 20f), status, small);
        y += 28f;

        // Performance + ML bars (compact)
        if (d.HasEvaluation)
        {
            AIDirector.Evaluation e = d.Last;
            Bar(ref y, x, cw, "HP", e.health, new Color(0.35f, 0.92f, 0.48f));
            Bar(ref y, x, cw, "Kill", e.kill, new Color(1f, 0.78f, 0.28f));
            Bar(ref y, x, cw, "Dmg", e.damage, new Color(0.42f, 0.82f, 1f));
            Bar(ref y, x, cw, "Skill", e.skill, accent);
            if (e.pStruggle >= 0f)
                Bar(ref y, x, cw, "ML P", e.pStruggle, new Color(0.88f, 0.48f, 1f));
            GUI.Label(new Rect(x, y, cw, 18f),
                string.Format("R{0} W{1}: <b>{2}</b> ({3:0.00}→{4:0.00})", e.room, e.wave + 1, e.rule, e.before, e.after), small);
            y += 20f;
        }
        else
        {
            GUI.Label(new Rect(x, y, cw, 20f), "<i>Menunggu evaluasi wave 1...</i>", small);
            y += 22f;
        }

        // Compact Params & Tactics
        y += 4f;
        Fill(new Rect(x, y, cw, 1f), new Color(1f, 1f, 1f, 0.12f));
        y += 6f;
        GUI.Label(new Rect(x, y, cw, 18f),
            string.Format("<b>PCG</b>  Budget x{0:0.00} · Cover {1} · Gap {2:0.0}s",
            DifficultyParams.WaveBudget, DifficultyParams.CoverCount, DifficultyParams.WaveGap), body);
        y += 20f;
        GUI.Label(new Rect(x, y, cw, 18f),
            string.Format("<b>AI</b>   Token {0}/{1} · Flank {2} · Wave +{3}",
            TacticsDirector.TokensInUse, TacticsDirector.MaxAttackers,
            TacticsDirector.Flanking ? "ON" : "off", WaveComposer.ExtraWaves(TacticsDirector.Stance)), body);
        y += 24f;

        // Mini sparkline graph of D
        Graph(new Rect(x, y, cw, 54f), d, accent);
        y += 62f;

        // Last 2 concise log lines
        Fill(new Rect(x, y, cw, 1f), new Color(1f, 1f, 1f, 0.12f));
        y += 6f;
        int start = Mathf.Max(0, d.History.Count - 2);
        for (int i = start; i < d.History.Count; i++)
        {
            string line = d.History[i];
            if (line.Length > 62) line = line.Substring(0, 59) + "...";
            GUI.Label(new Rect(x, y, cw, 28f), line, small);
            y += 26f;
        }

        // Log perubahan state musuh (AILog), baris terbaru di bawah
        Fill(new Rect(x, y, cw, 1f), new Color(1f, 1f, 1f, 0.12f));
        y += 4f;
        GUI.Label(new Rect(x, y, cw, 16f), "<b>STATE LOG</b>", small);
        y += 16f;
        if (AILog.Recent.Count == 0)
            GUI.Label(new Rect(x, y, cw, 16f), "<i>belum ada perubahan state</i>", small);
        for (int i = 0; i < AILog.Recent.Count; i++)
        {
            string line = AILog.Recent[i];
            if (line.Length > 56) line = line.Substring(0, 53) + "...";
            GUI.Label(new Rect(x, y, cw, 16f), line, small);
            y += 15f;
        }

        // Hotkey footer
        GUI.Label(new Rect(x, r.yMax - 22f, cw, 18f), "[V] Vision  [F5/6] D-/+  [F7] DDA  [F8] ML  [F10] Auto", small);
    }

    private void DrawShadedCard(Rect r, Color border, Color fill, float b)
    {
        // Drop shadow
        Fill(new Rect(r.x + 3f, r.y + 5f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
        // Outer fun colored border + bottom shade lip
        Color darkBorder = Color.Lerp(border, Color.black, 0.35f);
        Fill(r, darkBorder);
        Fill(new Rect(r.x, r.y, r.width, r.height - 3f), border);
        // Dark interior
        Fill(new Rect(r.x + b, r.y + b, r.width - b * 2f, r.height - b * 2f - 3f), fill);
        // Subtle top gloss strip
        Fill(new Rect(r.x + b + 4f, r.y + b + 2f, r.width - (b + 4f) * 2f, 3f), new Color(1f, 1f, 1f, 0.12f));
    }

    private void Graph(Rect r, AIDirector d, Color accent)
    {
        Fill(r, new Color(0f, 0f, 0f, 0.28f));
        float lo = AIDirector.MinDifficulty;
        float hi = AIDirector.MaxDifficulty;
        float t1 = Mathf.Max(30f, GameManager.I != null ? GameManager.I.Stats.time : 30f);
        float midY = r.yMax - Mathf.InverseLerp(lo, hi, 1f) * r.height;
        Fill(new Rect(r.x, midY, r.width, 1f), new Color(1f, 1f, 1f, 0.18f));

        Vector2 prev = Vector2.zero;
        bool has = false;
        for (int i = 0; i <= d.Trace.Count; i++)
        {
            Vector2 pt = i < d.Trace.Count ? d.Trace[i] : new Vector2(t1, d.Difficulty);
            float px = r.x + Mathf.InverseLerp(0f, t1, pt.x) * r.width;
            float py = r.yMax - Mathf.InverseLerp(lo, hi, pt.y) * r.height;
            if (has)
            {
                Fill(new Rect(prev.x, prev.y - 1f, Mathf.Max(1f, px - prev.x), 2.5f), accent);
                Fill(new Rect(px - 1f, Mathf.Min(prev.y, py), 2f, Mathf.Abs(py - prev.y) + 1f), new Color(1f, 1f, 1f, 0.55f));
            }
            prev = new Vector2(px, py);
            has = true;
        }
        GUI.Label(new Rect(r.x + 5f, r.y + 2f, 120f, 16f), "D " + hi.ToString("0.0"), small);
        GUI.Label(new Rect(r.x + 5f, r.yMax - 16f, 160f, 16f), "D " + lo.ToString("0.00") + " (" + d.Evaluations.Count + " eval)", small);
    }

    private void Bar(ref float y, float x, float cw, string label, float value, Color barColor)
    {
        GUI.Label(new Rect(x, y, 50f, 18f), label, small);
        Rect back = new Rect(x + 52f, y + 4f, cw - 92f, 10f);
        Fill(back, new Color(1f, 1f, 1f, 0.12f));
        Fill(new Rect(back.x, back.y, back.width * Mathf.Clamp01(value), back.height), barColor);
        GUI.Label(new Rect(back.xMax + 6f, y, 36f, 18f), value.ToString("0.00"), small);
        y += 18f;
    }

    private void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    private static Color StanceColor(TacticStance s)
    {
        switch (s)
        {
            case TacticStance.Defensive: return new Color(0.35f, 0.92f, 0.55f);
            case TacticStance.Aggressive: return new Color(1f, 0.42f, 0.35f);
            default: return new Color(1f, 0.78f, 0.28f);
        }
    }
}
