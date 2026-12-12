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
| ML (pengembangan) | 2-Layer MLP (`7 → 16 ReLU → 1 Sigmoid`, Adam) memprediksi `P(struggle)` dari 7 fitur window (5-Fold Group CV acc `96.8%`, ROC-AUC `0.980`); dipakai sebagai rule prediktif di AI Director | `Scripts/ML/SkillModel.cs`, `DDADataset.cs`, `Tools/ml/train_skill_model.py` |
| RL (pengembangan) | Unity ML-Agents (`CapyCollector`, PPO, 9 arena paralel, 17 obs / 2 continuous act), dilatih 250.048 step (reward `-1.13 → +2.03` mean / `3.17` final) dan dijalankan via `CapyCollector.onnx` (`InferenceOnly`) | `Scripts/MLAgents/CapyMLAgent.cs`, `Assets/Scenes/MLAgentArena.unity`, `Assets/MLModels/CapyCollector.onnx` |
| Bukti/pengujian | AI Test Lab (uji perception/FSM/A* otomatis, PASS/FAIL), eksperimen AutoPilot DDA ON vs OFF + laporan grafik | `Scripts/Testing/AITestLab.cs`, `Editor/EASExperimentRunner.cs`, `Tools/eas_report.py` |

**Alur integrasi:**
`Pemain bermain → AIDirector mengukur window → (rule + prediksi ML) → D → DifficultyParams (angka) + TacticsDirector (perilaku) + WaveComposer/RoomGenerator/LootGenerator (PCG) → wave & ruangan berikutnya berubah`

---

## 2. Kontrol demo

| Tombol | Fungsi |
|---|---|
| `V` | AI Vision + panel **AI DIRECTOR**: indikator performa, P(struggle) ML, parameter turunan (termasuk spawn timing), taktik, grafik D, log |
| `F5` / `F6` | Demo manual geser Difficulty `D − 0.15` / `D + 0.15` (memperlihatkan perpindahan Defensive / Balanced / Aggressive secara instan) |
| `F7` | DDA on/off (OFF = D terkunci 1.00) |
| `F8` | Model ML on/off (rule DDA tetap jalan) |
| `F1` | God mode |
| `F2` | Bunuh semua musuh di ruangan |
| `F10` | AutoPilot |

Menu utama: **AI TEST LAB** (uji AI otomatis) dan **ML-AGENTS RL** (membuka scene `MLAgentArena` Unity ML-Agents PPO). Menu editor: **Capy Conquest → 5. Run AI Test Lab**, **6. Run DDA Experiment (ON vs OFF)**, **7. Collect ML Dataset**, **8. Build ML-Agents Scene**, **9. Assign Latest Trained .onnx**.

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
| Input (fitur) | `health`, `kill`, `damage`, `accuracy`, `hp_lost` (HP hilang dalam window), `duration/25`, `difficulty` D saat itu |
| Target | Mode default `skill`: 1 jika pemain kesulitan / butuh bantuan DDA (`HP < 50%`, `DamageScore < 0.40`, atau `Skill < 0.65`), 0 jika menguasai (tersedia juga opsi `--target next` untuk memprediksi window berikutnya berat) |
| Model | 2-Layer Neural Network / MLP (`7 → 16 ReLU → 1 Sigmoid`, optimizer Adam, L2, numpy murni), fitur distandardisasi; `SkillModel.cs` mendukung inferensi MLP penuh dengan fallback linear |
| Data | 155 window evaluasi dari 18 run AutoPilot (expert/human/novice, beberapa seed, DDA ON dan OFF) |
| Pemakaian | `P > 0.65` → `D − 0.15` sebelum pemain benar-benar jatuh; `P < 0.25` dan `skill > 0.6` → `D + 0.10` (tetap lewat konfirmasi 2 window) |
| Dampak | DDA menjadi **prediktif**, bukan hanya reaktif terhadap threshold statis |

Latih ulang setelah mengumpulkan data:
```bash
python Tools/ml/train_skill_model.py          # menulis Assets/Resources/SkillModel.json
python Tools/eas_report.py                    # grafik + tabel di Docs/eas_report/
```
Jika `SkillModel.json` tidak ada, game tetap berjalan dengan rule DDA saja (panel menulis "model belum dilatih").

---

## 4. Hasil eksperimen & evaluasi ML/RL

### 4a. Perbandingan DDA ON vs OFF (AutoPilot, `Docs/eas_report/report.md`)

| Profil | Kondisi | Seed | Hasil | Ruangan | Kills | Damage Diterima | Waktu (s) | D Akhir |
|---|---|---:|---|---:|---:|---:|---:|---:|
| Expert | DDA OFF | 4242 | Victory | 5 | 94 | 57 | 198 | 1.00 |
| Expert | DDA ON | 4242 | GameOver | 4 | 133 | 192 | 295 | **1.30** |
| Human | DDA OFF | 4242 | Victory | 5 | 93 | 241 | 252 | 1.00 |
| Human | DDA ON | 4242 | **Victory** | 5 | 95 | **158** | 264 | **1.05** |
| Human | DDA ON | 101 | **Victory** | 5 | 116 | 165 | 266 | **1.15** |
| Novice | DDA OFF | 202 | GameOver | 3 | 76 | 132 | 205 | 1.00 |
| Novice | DDA ON | 101 | GameOver | **4** | 80 | 339 | 260 | **0.75** |

- **Expert (DDA ON):** AI Director menaikkan `D` hingga **1.30 (Aggressive)** — memicu flanking Skeleton, crossfire Archer, wave tambahan, dan spawn timing lebih cepat sehingga pemain mahir mendapat tantangan jauh lebih intens (133 kills vs 94 pada DDA OFF).
- **Human (DDA ON):** `D` naik saat awal lalu otomatis turun dari `1.20 → 1.05` ketika menerima damage besar di R2 W2, sehingga damage total turun dari 241 → 158 dan tetap **Victory**.
- **Novice (DDA ON):** AI Director menurunkan `D` hingga lantai **0.75 (Defensive)** (attack token 1/1, Skeleton Flee < 40% HP, 2 yuzu antar-wave, spawn lebih lambat) untuk membantu pemain pemula bertahan lebih jauh (sampai Ruangan 4 pada seed 101).
- Grafik lengkap tersedia di `Docs/eas_report/difficulty.png` dan `Docs/eas_report/outcomes.png`.

### 4b. Evaluasi Model ML (`SkillModel.json` — 2-Layer MLP 7→16→1, 5-Fold Group CV)
- **Dataset:** 155 window evaluasi dari 18 run (`dda_dataset.csv`, 35 sampel *struggle* = 23%).
- **Pipeline:** `Gameplay Data (7 fitur) → Feature Standardization → 2-Layer Neural Network / MLP (7 → 16 ReLU → 1 Sigmoid, Adam) → P(struggle) → AI Director (DDA)`.
- **Hasil 5-Fold Group Cross-Validation (per run, 0 kebocoran data antar-run):**
  - **Accuracy:** **`96.8%` (`0.9677`)** (baseline mayoritas `77.4%`)
  - **Recall (kelas *struggle*):** **`94.3%` (`0.9429`)**
  - **ROC-AUC:** **`0.980` (`0.9798`)**

### 4c. Pengembangan RL — Unity ML-Agents (`CapyCollector`, PPO)
- **Scene:** `Assets/Scenes/MLAgentArena.unity` (9 arena paralel, dibuild via `Capy Conquest → 8. Build ML-Agents Scene` dan dapat diakses langsung dari tombol **ML-AGENTS RL** di Main Menu).
- **Observation (17 float):** posisi (2), kecepatan (2), vektor + jarak ke Yuzu (3), vektor + jarak ke 2 musuh Goo (6), jarak ke 4 dinding arena (4).
- **Action (2 continuous):** arah gerak `(moveX, moveZ)`.
- **Reward:** `+1.0` ambil Yuzu, distance shaping ringan, `-1.0` kena Goo, `-0.5` nabrak dinding, `-0.0008` per step.
- **Hasil Training PPO (`results/capy_collector_v1`, 250.048 step):**
  - Cumulative Reward naik konsisten dari **`-1.13`** (10k step) → menembus positif di **`~65k` step** (`+0.24` di 70k) → **`+1.41`** (100k) → puncak mean 10k **`+2.03`** (240k) → checkpoint final **`3.17`** (250.048 step).
  - Grafik training tersimpan di `Docs/eas_report/mlagents_training.png`.
- **Training & Inference:** dijalankan lewat `.\Tools\mlagents\train.ps1 -Force` dan dipasang otomatis ke seluruh agent (`Assets/MLModels/CapyCollector.onnx`, `InferenceOnly`) lewat menu `Capy Conquest → 9. Assign Latest Trained .onnx to MLAgentArena` (panduan lengkap di `Panduan_Tugas14_MLAgents.md`).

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
