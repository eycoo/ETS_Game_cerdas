# Panduan EAS — Capy Conquest (Adaptive Game AI)

**PCG ↔ DDA ↔ Game AI + ML** · Kelompok: Mumtaz (5054241031), Farras (5054241038), Kayla (5054241028)

Dokumen ini menggantikan `Panduan_Video_Progress_EAS.md` (versi progress). Isinya: apa yang diimplementasikan, cara demo, hasil eksperimen, dan teks pengumpulan.

---

## 1. Peta requirement → implementasi

| Requirement EAS | Implementasi | File utama |
|---|---|---|
| PCG dengan constraint/validasi | Layout cover per tema (weighted random, jalur pintu & area reward kosong, cek overlap, jarak antar-prop), divalidasi BFS flood fill (pintu keluar + reward terjangkau, tidak ada area terkurung), retry 5× lalu fallback | `Scripts/PCG/RoomGenerator.cs`, `PCGLibrary.cs` |
| PCG wave/komposisi musuh | Budget = cost desain × D; musuh khas minimal N (bat ≥ 3 supaya flocking terlihat), batas per tipe (Wizard 2, Archer 3), maks 12; pool ikut stance (Defensive disederhanakan, Aggressive + tipe tamu + 1 wave ekstra) | `Scripts/PCG/WaveComposer.cs` |
| PCG spawn & resource | Titik spawn = sel NavGrid walkable + terjangkau + ≥ jarak minimum dari D; yuzu (heal) diletakkan antar-wave sesuai stance (Defensive 2, Balanced 1 bila HP < 60%, Aggressive 0) di sel terjangkau 3–7 m dari pemain | `RoomGenerator.PickSpawnPoint`, `Scripts/PCG/LootGenerator.cs` |
| DDA membaca performa | Per window (1 wave, maks 25 s): Health, Kill (cost ancaman/detik), Damage, Accuracy → Skill = 0.35H + 0.30K + 0.20D + 0.15A; rule HP < 30% (juga di tengah wave), damage besar, skill > 0.75 / < 0.35; naik butuh 2 window berturut-turut, ditahan saat HP < 60%, plafon D = 1.0 + 0.1 × nomor ruangan; boss tidak diskalakan | `Scripts/Director/AIDirector.cs` |
| DDA mengubah > 1 parameter | Stat musuh (HP, damage, speed), PCG (budget wave, jumlah cover, jarak spawn, pool musuh, wave ekstra, yuzu), Game AI (cooldown, jarak pandang, taktik), drop heal | `DifficultyParams.cs`, `TacticsDirector.cs` |
| Game AI decision making | Slime (Steering + Perception), Skeleton (FSM + Perception/Memory + A*), Archer (FSM + pemilihan posisi tembak), Wizard (Behavior Tree + Memory), Bat (Boids + FSM tukikan), Golem (Behavior Tree 2 fase), AutoPilot (Utility AI) | `Scripts/Enemies/*`, `Scripts/AI/Perception/*` |
| DDA mengubah **perilaku** AI | Stance Defensive/Balanced/Aggressive: attack token (1/2/4 penyerang), Skeleton **Flee** saat HP rendah (40%/20%/tidak), **Hold** menunggu giliran, **Flanking** mengepung (Aggressive), Archer jarak jaga ×1.25/1/0.85 + crossfire, Wizard teleport lebih awal / summon +1, shared alert 6/9/13 m | `Scripts/Director/TacticsDirector.cs` |
| ML (pengembangan) | Logistic regression memprediksi P(window berikutnya berat untuk pemain) dari 7 fitur window; dipakai sebagai rule prediktif di AI Director | `Scripts/ML/SkillModel.cs`, `DDADataset.cs`, `Tools/ml/train_skill_model.py` |
| Bukti/pengujian | AI Test Lab (uji perception/FSM/A* otomatis, PASS/FAIL), eksperimen AutoPilot DDA ON vs OFF + laporan grafik | `Scripts/Testing/AITestLab.cs`, `Editor/EASExperimentRunner.cs`, `Tools/eas_report.py` |

**Alur integrasi:**
`Pemain bermain → AIDirector mengukur window → (rule + prediksi ML) → D → DifficultyParams (angka) + TacticsDirector (perilaku) + WaveComposer/RoomGenerator/LootGenerator (PCG) → wave & ruangan berikutnya berubah`

---

## 2. Kontrol demo

| Tombol | Fungsi |
|---|---|
| `V` | AI Vision + panel **AI DIRECTOR**: indikator performa, P(struggle) ML, parameter turunan, taktik, grafik D, log |
| `F7` | DDA on/off (OFF = D terkunci 1.00) |
| `F8` | Model ML on/off (rule DDA tetap jalan) |
| `F1` | God mode |
| `F2` | Bunuh semua musuh di ruangan |
| `F10` | AutoPilot |

Menu utama: **AI TEST LAB** (uji AI otomatis). Menu editor: **Capy Conquest → 5. Run AI Test Lab**, **6. Run DDA Experiment (ON vs OFF)**, **7. Collect ML Dataset**.

Log: `%USERPROFILE%\AppData\LocalLow\Kelompok Capy ITS\Capy Conquest\dda_log.txt` (log Director) dan `dda_dataset.csv` (data ML).

### Urutan rekaman yang disarankan
1. **PCG:** tekan `V` di Ruang 1. Tunjukkan garis kuning (jalur pintu), kotak hijau (cover PCG), lingkaran biru (titik spawn), lingkaran merah (jarak spawn minimum). Restart → seed baru → layout berbeda.
2. **DDA membaca performa:** main bagus di Ruang 1–2 → panel menunjukkan Skill > 0.75, "tunggu konfirmasi 1/2", lalu D naik. Badge kiri atas berubah ke **AGGRESSIVE** saat D ≥ 1.20.
3. **Dampak terlihat:** di stance Aggressive skeleton mengepung (label `FLANK`, lingkaran oranye = titik kepung), ada wave tambahan dan tipe musuh tamu. Sengaja kena damage sampai HP < 30% → D turun, stance **DEFENSIVE**: skeleton menunggu giliran (`HOLD (wait attack token 1/1)`), skeleton sekarat **FLEE**, yuzu muncul di antara wave.
4. **ML:** di panel ada bar `ML P(struggle)`; rule `ML: risiko kesulitan` muncul di log saat model memprediksi pemain akan kesulitan. `F8` untuk membandingkan.
5. **Perbandingan:** `F7` → DDA OFF, D terkunci 1.00. Tunjukkan grafik `Docs/eas_report/difficulty.png` dan `outcomes.png`.
6. **AI Test Lab** dari menu utama: uji persepsi (lihat/dengar/ingat), FSM, A* berjalan otomatis dengan PASS/FAIL.

---

## 3. Machine Learning

| | |
|---|---|
| Input (fitur) | health, kill, damage, accuracy, hp_lost (HP hilang dalam window), duration/25, difficulty D saat itu |
| Target | 1 jika window **berikutnya** berat: HP < 30%, DamageScore < 0.15, atau pemain mati |
| Model | Logistic regression (numpy, bobot kelas seimbang, L2), fitur distandardisasi |
| Data | Eksperimen AutoPilot (expert/human/novice, beberapa seed, DDA ON dan OFF) |
| Pemakaian | P > 0.65 → D − 0.15 sebelum pemain benar-benar jatuh; P < 0.25 dan skill > 0.6 → D + 0.10 (tetap lewat konfirmasi 2 window) |
| Dampak | DDA menjadi **prediktif**, bukan hanya reaktif terhadap window yang sudah lewat |

Latih ulang setelah mengumpulkan data:
```bash
python Tools/ml/train_skill_model.py          # menulis Assets/Resources/SkillModel.json
python Tools/eas_report.py                    # grafik + tabel di Docs/eas_report/
```
Jika `SkillModel.json` tidak ada, game tetap berjalan dengan rule DDA saja (panel menulis "model belum dilatih").

---

## 4. Hasil eksperimen

<!-- RESULTS -->

---

## 5. Pengumpulan di Classroom

```
Kelompok Capy Conquest
- Mumtaz  — 5054241031
- Farras  — 5054241038
- Kayla   — 5054241028
Video demo EAS (PCG, DDA, Game AI, ML): <link video>
Repository: <link GitHub>
```
