using UnityEngine;

// Tampilan AI Director untuk demo:
//   - badge "DIFFICULTY x.xx" di kiri atas, selalu tampil dan berkedip setiap kali nilainya berubah
//   - panel "AI DIRECTOR (DDA + PCG)" saat AI Vision (V) aktif: indikator performa, prediksi ML,
//     rule, parameter turunan (PCG, Game AI, taktik, stat musuh, bantuan), grafik D, dan log.
// Memakai IMGUI supaya tidak bergantung pada layout UI yang dibangun GameUI.
public class DirectorHUD : MonoBehaviour
{
    public static Vector2 BadgeOffset = new Vector2(24f, 150f);

    private GUIStyle badge;
    private GUIStyle title;
    private GUIStyle body;
    private GUIStyle small;
    private Texture2D white;
    private Font font;

    private void Ensure()
    {
        if (badge != null)
            return;
        white = Texture2D.whiteTexture;
        font = GameDatabase.I != null ? GameDatabase.I.bodyFont : null;
        Font titleFont = GameDatabase.I != null ? GameDatabase.I.titleFont : null;

        badge = new GUIStyle();
        badge.font = titleFont;
        badge.fontSize = 22;
        badge.alignment = TextAnchor.MiddleCenter;
        badge.normal.textColor = Color.white;

        title = new GUIStyle(badge);
        title.fontSize = 18;
        title.alignment = TextAnchor.MiddleLeft;

        body = new GUIStyle();
        body.font = font;
        body.fontSize = 14;
        body.richText = true;
        body.wordWrap = false;
        body.normal.textColor = new Color(0.92f, 0.94f, 1f);

        small = new GUIStyle(body);
        small.fontSize = 11;
        small.wordWrap = true;
        small.normal.textColor = new Color(0.75f, 0.8f, 0.9f);
    }

    private void OnGUI()
    {
        AIDirector d = AIDirector.I;
        if (d == null || GameManager.I == null)
            return;
        Ensure();

        float scale = Screen.height / 1080f;
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        DrawBadge(d);
        if (AIDebugDraw.Enabled)
            DrawPanel(d);

        GUI.matrix = old;
    }

    private void DrawBadge(AIDirector d)
    {
        float since = Time.unscaledTime - d.LastChangeTime;
        float flash = since < 1.2f ? Mathf.Abs(Mathf.Sin(since * Mathf.PI * 4f)) * (1f - since / 1.2f) : 0f;
        Color tone = DifficultyColor(d.Difficulty);

        Rect r = new Rect(BadgeOffset.x, BadgeOffset.y, 340f, 40f);
        Fill(r, new Color(0.06f, 0.05f, 0.12f, 0.82f));
        Fill(new Rect(r.x, r.y, 6f, r.height), tone);
        Fill(r, new Color(tone.r, tone.g, tone.b, 0.45f * flash));

        string label = "DIFFICULTY " + d.Difficulty.ToString("0.00");
        if (!AIDirector.DDAEnabled)
            label += "  (OFF)";
        else
            label += "  " + TacticsDirector.Stance.ToString().ToUpper();
        badge.normal.textColor = Color.Lerp(Color.white, tone, 0.35f + 0.65f * flash);
        GUI.Label(new Rect(r.x + 8f, r.y, r.width - 8f, r.height), label, badge);
    }

    // Di kiri (di bawah badge) karena sisi kanan dipakai panel legenda AI Vision bawaan GameUI.
    private void DrawPanel(AIDirector d)
    {
        float w = 470f;
        Rect r = new Rect(BadgeOffset.x, BadgeOffset.y + 52f, w, 860f);
        Fill(r, new Color(0.05f, 0.04f, 0.1f, 0.86f));
        Fill(new Rect(r.x, r.y, r.width, 4f), new Color(0.55f, 0.85f, 1f));

        float x = r.x + 16f;
        float y = r.y + 12f;
        GUI.Label(new Rect(x, y, w, 26f), "AI DIRECTOR  (DDA + PCG)", title);
        y += 30f;
        Line(ref y, x, string.Format("Seed <b>{0}</b>  DDA <b>{1}</b>  PCG <b>{2}</b>  ML <b>{3}</b>  D <b>{4:0.00}</b>",
            d.RunSeed, AIDirector.DDAEnabled ? "ON" : "OFF", GameSettings.ProceduralRooms ? "ON" : "OFF",
            !SkillModel.Available ? "-" : (SkillModel.Enabled ? "ON" : "OFF"), d.Difficulty));

        // 1) indikator performa
        y += 6f;
        Section(ref y, x, "1  PERFORMA PEMAIN  (window " + (d.WindowOpen ? d.WindowElapsed.ToString("0.0") + "s" : "-") + ")");
        if (d.HasEvaluation)
        {
            AIDirector.Evaluation e = d.Last;
            Bar(ref y, x, "Health   x0.35", e.health);
            Bar(ref y, x, "Kill     x0.30", e.kill);
            Bar(ref y, x, "Damage   x0.20", e.damage);
            Bar(ref y, x, "Accuracy x0.15", e.accuracy);
            Bar(ref y, x, "SKILL", e.skill);
            if (e.pStruggle >= 0f)
                Bar(ref y, x, "ML P(struggle)", e.pStruggle);
            Line(ref y, x, string.Format("R{0} W{1}  rule <b>{2}</b>  D {3:0.00} -> <b>{4:0.00}</b>", e.room, e.wave + 1, e.rule, e.before, e.after));
        }
        else
        {
            Line(ref y, x, "<i>belum ada evaluasi (menunggu wave pertama selesai)</i>");
        }

        // 2) parameter turunan
        y += 6f;
        Section(ref y, x, "2  PARAMETER DARI D");
        Line(ref y, x, string.Format("PCG     budget x{0:0.00}   cover next {1}   spawn min {2:0.0} m",
            DifficultyParams.WaveBudget, DifficultyParams.CoverCount, DifficultyParams.MinSpawnDistance));
        Line(ref y, x, string.Format("Game AI cooldown /{0:0.00}   sight x{1:0.00}", DifficultyParams.CooldownDivisor, DifficultyParams.SightMultiplier));
        Line(ref y, x, string.Format("Musuh   HP x{0:0.00}   dmg x{1:0.00}   speed x{2:0.00}",
            DifficultyParams.EnemyHealth, DifficultyParams.EnemyDamage, DifficultyParams.EnemySpeed));
        Line(ref y, x, string.Format("Bantuan drop yuzu x{0:0.00}   yuzu PCG antar-wave {1}", DifficultyParams.YuzuDropMultiplier,
            LootGenerator.HealCount(TacticsDirector.Stance, 0f) + (TacticsDirector.Stance == TacticStance.Balanced ? " (jika HP<60%)" : "")));

        // 2b) taktik (DDA -> keputusan AI)
        y += 6f;
        Section(ref y, x, "2b TAKTIK AI  stance " + TacticsDirector.Stance.ToString().ToUpper());
        Line(ref y, x, string.Format("attack token {0}/{1}   kabur HP < {2:0%}   flanking {3}",
            TacticsDirector.TokensInUse, TacticsDirector.MaxAttackers, TacticsDirector.FleeHealth, TacticsDirector.Flanking ? "<b>ON</b>" : "off"));
        Line(ref y, x, string.Format("shared alert {0:0} m   archer jarak x{1:0.00}   wave +{2}",
            TacticsDirector.AlertShareRadius, TacticsDirector.ArcherDistanceMultiplier, WaveComposer.ExtraWaves(TacticsDirector.Stance)));

        // 2c) grafik D sepanjang run
        y += 4f;
        Graph(new Rect(x, y, w - 32f, 64f), d);
        y += 70f;

        // 3) PCG ruangan saat ini
        y += 6f;
        Section(ref y, x, "3  PCG RUANGAN INI");
        RoomController room = GameManager.I.CurrentRoom;
        if (room != null && room.Layout != null)
        {
            RoomGenerator.Result l = room.Layout;
            Line(ref y, x, string.Format("R{0} {1}  seed {2}", room.roomNumber, room.roomName, l.seed));
            Line(ref y, x, string.Format("cover {0}/{1}   percobaan {2}   ditolak BFS {3}{4}   {5:0.0} ms",
                l.placed, l.requested, l.attempts, l.rejectedByBfs, l.fallback ? "  FALLBACK" : "", l.milliseconds));
            if (!string.IsNullOrEmpty(room.LastWaveInfo))
            {
                Line(ref y, x, string.Format("wave {0}: budget <b>{1}</b>", room.WaveIndex + 1, room.LastWaveBudget));
                GUI.Label(new Rect(x, y, w - 32f, 34f), room.LastWaveInfo, small);
                y += 34f;
            }
        }
        else
        {
            Line(ref y, x, "<i>ruangan aman / boss (tanpa PCG)</i>");
        }
        GUI.Label(new Rect(x, y, w - 32f, 30f), "garis kuning = jalur pintu, kotak hijau = cover PCG, lingkaran biru = titik spawn, merah = jarak spawn minimum", small);
        y += 34f;

        // 4) log
        Section(ref y, x, "4  LOG DIRECTOR");
        for (int i = 0; i < d.History.Count; i++)
        {
            GUI.Label(new Rect(x, y, w - 32f, 30f), d.History[i], small);
            y += 28f;
        }
    }

    // Grafik garis difficulty terhadap waktu game, dengan garis bantu batas stance.
    private void Graph(Rect r, AIDirector d)
    {
        Fill(r, new Color(1f, 1f, 1f, 0.06f));
        float lo = AIDirector.MinDifficulty;
        float hi = AIDirector.MaxDifficulty;
        float t0 = 0f;
        float t1 = Mathf.Max(30f, GameManager.I != null ? GameManager.I.Stats.time : 30f);
        foreach (float g in new[] { TacticsDirector.DefensiveBelow, 1f, TacticsDirector.AggressiveFrom })
        {
            float gy = r.yMax - Mathf.InverseLerp(lo, hi, g) * r.height;
            Fill(new Rect(r.x, gy, r.width, 1f), new Color(1f, 1f, 1f, g == 1f ? 0.25f : 0.12f));
        }
        Vector2 prev = Vector2.zero;
        bool has = false;
        for (int i = 0; i <= d.Trace.Count; i++)
        {
            Vector2 pt = i < d.Trace.Count ? d.Trace[i] : new Vector2(t1, d.Difficulty);
            float px = r.x + Mathf.InverseLerp(t0, t1, pt.x) * r.width;
            float py = r.yMax - Mathf.InverseLerp(lo, hi, pt.y) * r.height;
            if (has)
            {
                // Grafik tangga: horizontal lalu vertikal.
                Fill(new Rect(prev.x, prev.y - 1f, Mathf.Max(1f, px - prev.x), 2f), DifficultyColor(d.Trace[Mathf.Max(0, i - 1)].y));
                Fill(new Rect(px - 1f, Mathf.Min(prev.y, py), 2f, Mathf.Abs(py - prev.y) + 1f), new Color(1f, 1f, 1f, 0.6f));
            }
            prev = new Vector2(px, py);
            has = true;
        }
        GUI.Label(new Rect(r.x + 4f, r.y + 2f, 200f, 16f), "D " + hi.ToString("0.00"), small);
        GUI.Label(new Rect(r.x + 4f, r.yMax - 16f, 200f, 16f), "D " + lo.ToString("0.00") + "   (" + d.Evaluations.Count + " evaluasi)", small);
    }

    private void Section(ref float y, float x, string text)
    {
        body.normal.textColor = new Color(0.55f, 0.85f, 1f);
        GUI.Label(new Rect(x, y, 440f, 20f), "<b>" + text + "</b>", body);
        body.normal.textColor = new Color(0.92f, 0.94f, 1f);
        y += 22f;
    }

    private void Line(ref float y, float x, string text)
    {
        GUI.Label(new Rect(x, y, 440f, 20f), text, body);
        y += 20f;
    }

    private void Bar(ref float y, float x, string label, float value)
    {
        GUI.Label(new Rect(x, y, 140f, 20f), label, body);
        Rect back = new Rect(x + 140f, y + 4f, 230f, 12f);
        Fill(back, new Color(1f, 1f, 1f, 0.12f));
        Fill(new Rect(back.x, back.y, back.width * Mathf.Clamp01(value), back.height), Color.Lerp(new Color(1f, 0.4f, 0.35f), new Color(0.45f, 1f, 0.55f), value));
        GUI.Label(new Rect(back.xMax + 10f, y, 60f, 20f), value.ToString("0.00"), body);
        y += 20f;
    }

    private void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    private static Color DifficultyColor(float d)
    {
        if (d < 1f)
            return Color.Lerp(new Color(0.45f, 1f, 0.6f), new Color(1f, 1f, 1f), Mathf.InverseLerp(AIDirector.MinDifficulty, 1f, d));
        return Color.Lerp(new Color(1f, 1f, 1f), new Color(1f, 0.45f, 0.3f), Mathf.InverseLerp(1f, AIDirector.MaxDifficulty, d));
    }
}
