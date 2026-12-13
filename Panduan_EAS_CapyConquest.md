# Panduan EAS — Capy Conquest (Adaptive Game AI)

**PCG ↔ DDA ↔ Game AI + ML** · Kelompok: Mumtaz (5054241031), Farras (5054241038), Kayla (5054241028)

Dokumen ini menjelaskan konsep game, teknik AI dan integrasinya, cara demo, hasil pengujian dan evaluasi, keterbatasan, pembagian tugas, serta alur presentasi UAS.

---

## Konsep game dan gameplay loop

Capy Conquest adalah game aksi *roguelite* 3D bergaya Archero. Capy menjelajahi dungeon berisi Capy Camp dan enam ruangan (Slime Garden, Skeleton Barracks, Wizard Library, Bat Cave, Goblin Mines, Golem Throne), mengalahkan gelombang musuh di setiap ruangan, lalu merebut Golden Yuzu dari boss Golem King. Permainan menang saat Golden Yuzu diambil dan kalah saat HP Capy habis, dan satu permainan selesai dalam 3 sampai 5 menit.

```text
Masuk ruangan (layout cover dari PCG, pintu terkunci)
        ↓
Gelombang musuh muncul (komposisi dari PCG sesuai difficulty D)
        ↓
Musuh melihat/mendengar Capy → memutuskan aksi (FSM, BT, steering, flocking) → bergerak dengan A*
        ↓
Capy bertarung, mengumpulkan XP, naik level, memilih skill
        ↓
AI Director menilai performa per gelombang → D dan stance taktik berubah
        ↓
Ruangan bersih → pintu terbuka, hadiah → ruangan berikutnya
        ↓
Goblin Chief → Golem King → Golden Yuzu (menang)   |   HP habis (kalah)
```

## Checklist requirement final project

| Requirement (RPS dan slide Pertemuan 15) | Di Capy Conquest |
|---|---|
| 1 playable level | Satu dungeon (scene `CapyConquest.unity`) berisi Capy Camp dan 6 ruangan |
| 1 player controller | `PlayerController`: WASD, bidik dengan mouse, dash dengan i-frame |
| Minimal 3 NPC/enemy | 9 jenis musuh, dari Slime sampai Golem King |
| Minimal 3 AI behavior | Steering, FSM, Behavior Tree, Flocking, Utility AI (Autopilot) |
| Perception system | Vision cone, line of sight, pendengaran, memori posisi terakhir, shared alert (`Perception.cs`) |
| Navigation/pathfinding | A\* di grid ruangan (`NavGrid.cs`) |
| Decision making | FSM (Skeleton, Archer, Goblin), Behavior Tree (Wizard, Goblin Chief, Golem), Utility AI (Autopilot), rule + ML (AI Director) |
| Fitur advanced | PCG ruangan dan gelombang, DDA (AI Director), ML (MLP), RL (Unity ML-Agents) |
| Win / lose condition | Ambil Golden Yuzu / HP habis, keduanya dengan layar hasil dan tombol ulang |
| UI | HUD HP, XP, level, kartu skill, pause, menu utama, layar menang/kalah, panel AI Director |
| Audio atau visual feedback | Musik dan efek suara, angka damage, tanda bahaya merah, kilatan saat terkena, tanda `!` saat musuh melihat Capy |
| Asset non-default | Model FBX/OBJ untuk karakter dan Goblin Mines, tekstur dan suara dibuat prosedural |
| AI debug mode | Tombol `V`: state, target, FOV, jalur A\*, skor utility, difficulty, seed PCG, log state |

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

### Diagram arsitektur AI

```text
                 ┌──────────────────────────────┐
                 │ Pemain (atau Autopilot,      │
                 │ Utility AI 16 arah)          │
                 └──────────────┬───────────────┘
                                │ gerak, serang, dash
                                ↓
 ┌─────────────────────────── ENEMY AI (lokal) ────────────────────────────┐
 │ Perception (lihat, dengar, ingat, shared alert)                         │
 │      ↓                                                                  │
 │ Keputusan: FSM (Skeleton, Archer, Goblin) · Behavior Tree (Wizard,      │
 │ Goblin Chief, Golem) · Steering (Slime) · Flocking (Bat)                │
 │      ↓                                                                  │
 │ Gerak: A* NavGrid / steering  →  Serangan                               │
 └──────────────────────────────┬──────────────────────────────────────────┘
                                │ HP, kill, damage, akurasi per gelombang
                                ↓
                 ┌──────────────────────────────┐
                 │ AI DIRECTOR (global)         │
                 │ rule DDA + ML P(struggle)    │
                 │ → difficulty D (0.75..1.50)  │
                 └──────────────┬───────────────┘
        ┌───────────────────────┼────────────────────────┐
        ↓                       ↓                        ↓
 ┌──────────────┐       ┌───────────────┐       ┌──────────────────────┐
 │ Difficulty-  │       │ Tactics-      │       │ PCG                  │
 │ Params       │       │ Director      │       │ RoomGenerator (cover,│
 │ HP, damage,  │       │ stance, attack│       │ validasi BFS)        │
 │ speed,       │       │ token, flank, │       │ WaveComposer (budget)│
 │ cooldown,    │       │ flee, radius  │       │ LootGenerator (yuzu) │
 │ jarak pandang│       │ alert         │       │ jeda & jarak spawn   │
 └──────┬───────┘       └───────┬───────┘       └──────────┬───────────┘
        └───────────────────────┴──────────────────────────┘
                                ↓
              Gelombang dan ruangan berikutnya berubah
```

Enemy AI berpikir lokal (apakah saya melihat Capy, haruskah saya menyerang), sedangkan AI Director berpikir global (apakah pemain terlalu nyaman atau terlalu tertekan). Keduanya bertemu lewat `DifficultyParams` dan `TacticsDirector`, sehingga keputusan Director terlihat langsung pada perilaku musuh.

---

## 2. Kontrol demo

| Tombol | Fungsi |
|---|---|
| `V` | AI Vision + panel **AI DIRECTOR**: indikator performa, P(struggle) ML, parameter turunan (termasuk spawn timing), taktik, seed, grafik D, log Director, dan **STATE LOG** (perubahan state musuh terbaru, juga masuk Console dengan awalan `[AI]`) |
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

## 5. Skenario uji

| No | Skenario | Cara menjalankan | Hasil yang diharapkan |
|---|---|---|---|
| 1 | Perception, memori, A\*, FSM, BT, Utility AI, flocking | Menu utama → **AI TEST LAB** (12 uji otomatis T1–T12) | Semua uji PASS |
| 2 | Seed PCG berbeda | Restart beberapa kali, tekan `V` di Ruang 1 | Layout cover berbeda, pintu keluar dan area reward tetap terjangkau dari pintu masuk (log `PCG R1 seed ...` mencatat percobaan dan jumlah layout yang ditolak BFS) |
| 3 | Pemain dominan | Main bersih di Ruang 1–2 atau tekan `F6` | Skill > 0.75 dua window berturut-turut → D naik, stance AGGRESSIVE: skeleton `FLANK`, wave tambahan, tipe musuh tamu |
| 4 | Pemain low health | Biarkan HP turun di bawah 30% | D langsung turun, stance DEFENSIVE: skeleton `HOLD` dan `FLEE`, yuzu muncul di antara wave |
| 5 | Musuh kehilangan target | Lari ke balik cover saat dikejar skeleton | State `SEARCH` ke posisi terakhir, lalu lupa dan kembali `PATROL` (terlihat di STATE LOG) |
| 6 | DDA OFF vs ON | `F7`, atau menu editor **6. Run DDA Experiment** | DDA OFF mengunci D 1.00; perbandingannya di tabel 4a |
| 7 | Prediksi ML | Perhatikan bar `ML P` di panel, tekan `F8` | Rule `ML: risiko kesulitan` menurunkan D sebelum HP jatuh; `F8` mematikannya tanpa menghentikan rule DDA |
| 8 | Win dan lose | Kalahkan Golem King / biarkan HP habis | Layar VICTORY dengan rank, atau GAME OVER dengan tombol TRY AGAIN |
| 9 | Log state AI | Tekan `V`, lalu bertarung di ruangan mana pun | STATE LOG di panel dan Console menulis setiap perubahan keputusan musuh, misalnya `Skeleton #4  CHASE -> WINDUP  (melihat Capy)` |

### Hasil AI Test Lab (versi final, 12 / 12 PASS)

| Uji | Hasil terukur |
|---|---|
| T1 Vision cone | Dari belakang (180°, 5 m) tidak terlihat selama 1.5 s, dari depan terlihat setelah 0.03 s |
| T2 Line of sight | Di balik cover tersembunyi, keluar dari cover terlihat setelah 0.02 s |
| T3 Hearing | Skeleton 5 m menjadi SUSPICIOUS dan INVESTIGATE, skeleton 16.6 m tetap UNAWARE |
| T4 Memory | Mendatangi posisi terakhir (galat 0.00 m) dalam 1.5 s, lupa setelah 5.0 s lalu PATROL |
| T5 Shared alert | Skeleton kedua (7.6 m, membelakangi) menerima posisi Capy tanpa melihatnya |
| T6 A\* | Jalur 13.3 m mengitari tembok (garis lurus 5.5 m), 221 sel dalam 0.44 ms, Capy tercapai dalam 4.6 s |
| T7 Retreat | Archer mundur 0.02 s setelah Capy mendekat, jarak 2.2 → 4.5 m |
| T8 Posisi taktis | Archer berjalan 5.7 m ke sel dengan garis pandang, lalu AIM |
| T9 BT Wizard | REPOSITION → CAST SPELL → TELEPORT, jarak baru 7.5 m |
| T10 Golem fase 2 | HP 45% → ENRAGE dalam 0.06 s, lalu ROCK RAIN dan CHARGE |
| T11 Utility AI | Dua orb ditembakkan, Autopilot bergeser 4.0 m tanpa terkena damage |
| T12 Flocking | Jarak tetangga terdekat rata-rata 1.5 m, 0% sampel berdesakan, 100% tetap di dalam ruangan |

Pada run Autopilot profil expert dengan DDA ON (seed 4242), kelima ruangan PCG lolos validasi BFS pada percobaan pertama dan tidak ada error di Console dari kode game. STATE LOG mencatat keputusan seperti Skeleton `RECOVER -> FLEE` saat stance Defensive, Wizard `REPOSITION -> SUMMON`, dan Slime `WANDER -> SEEK`. Run ini berakhir GameOver di Ruang 4, sama dengan baris Expert DDA ON di tabel 4a.

## 6. Keterbatasan

- DDA dan model ML dievaluasi dengan Autopilot berprofil expert, human, dan novice, belum dengan pemain manusia, sehingga angka di tabel 4a dan 4b menggambarkan perilaku sistem dan belum tentu pengalaman pemain sungguhan.
- Autopilot expert menang dengan DDA OFF tetapi kalah di Ruang 4 (Bat Cave) dengan DDA ON, baik saat D naik ke 1.30 (tabel 4a) maupun saat D sudah turun ke 0.75 (uji ulang versi final). Artinya tekanan dari ruangan-ruangan sebelumnya ikut terbawa lewat HP, dan Bat Cave masih menjadi lonjakan kesulitan yang belum bisa diredam DDA.
- Pada profil novice, D sudah turun ke batas bawah 0.75 tetapi pemain tetap kalah di Ruang 4, jadi bantuan dari Director belum cukup untuk pemain yang sangat lemah.
- Model ML dilatih dari 155 window hasil Autopilot, jadi distribusi datanya bisa berbeda dari pemain manusia.
- Agen ML-Agents (`CapyCollector`) berjalan di arena terpisah dan belum menjadi musuh di dungeon.
- Aturan AI Director memakai threshold yang dituning manual, sehingga perubahan desain musuh perlu diikuti tuning ulang.

## 7. Pembagian tugas

| Anggota | Kontribusi utama |
|---|---|
| Mumtaz (5054241031) | Game dasar ETS (gameplay, musuh, perception, A\*, AI Vision, AI Test Lab), PCG ruangan dan gelombang serta AI Director versi progress, log state AI |
| Farras (5054241038) | Repository GitHub (`.gitignore`, `.gitattributes`, README), pembuka presentasi |
| Kayla (5054241028) | Model karakter dan bidikan gaya HoloCure, DDA final (stance taktik, spawn timing), model ML SkillModel, Unity ML-Agents, Ruang 5 Goblin Mines, UI panel baru |

## 8. Presentasi UAS

Urutan mengikuti struktur presentasi final project di slide Pertemuan 15, dengan total sekitar 12 menit dan demo langsung dari game.

| Bagian | Pembicara | Yang ditampilkan |
|---|---|---|
| 1. Judul dan anggota, 2. Konsep game, 3. Gameplay loop (±3 menit) | Farras | Menu utama, Capy Camp, lalu diagram gameplay loop di dokumen ini |
| 4. Teknik AI, 5. Arsitektur AI (±2 menit) | Mumtaz | Tabel teknik AI per musuh di README dan diagram arsitektur AI |
| 6. Demo gameplay, 7. Demo AI debug (±4 menit) | Mumtaz | Ruang 1–2 dengan `V`: tanda `!` saat skeleton melihat Capy, jalur A\*, STATE LOG, debug PCG (cover, spawn, seed). Lalu `F6` sampai AGGRESSIVE (flank, wave tambahan) dan `F5` sampai DEFENSIVE (hold, flee, yuzu) |
| 8. Evaluasi dan hasil pengujian (±2 menit) | Kayla | AI TEST LAB dari menu utama, tabel DDA ON vs OFF, grafik `Docs/eas_report/`, hasil ML dan ML-Agents |
| 9. Kendala dan pengembangan, 10. Kesimpulan (±1 menit) | Kayla | Bagian keterbatasan, lalu `F4` ke Goblin Mines dan Golem Throne sampai VICTORY |

Tombol cadangan bila demo macet: `F1` god mode, `F2` kalahkan semua musuh di ruangan, `F4` lompat ke ruangan berikutnya.

### Kemungkinan pertanyaan dosen

**Apa beda Enemy AI dan AI Director di game ini?** Enemy AI memutuskan aksi satu musuh dari apa yang ia lihat dan ingat, sedangkan AI Director mengatur pengalaman seluruh permainan dari performa pemain, lalu mengubah stat, taktik, dan konten PCG.

**Apa input dan output AI Director?** Inputnya HP, kecepatan membunuh (cost ancaman per detik), damage yang diterima, akurasi, dan prediksi ML per gelombang. Outputnya difficulty D yang diterjemahkan menjadi parameter musuh, stance taktik, budget dan jeda gelombang, jumlah cover, jarak spawn, dan drop yuzu.

**Mengapa D naik pelan tetapi turun langsung?** Kenaikan butuh dua window bagus berturut-turut dan ditahan saat HP di bawah 60%, karena menaikkan tekanan terlalu cepat terasa tidak adil, sedangkan pemain yang sedang tertekan perlu dibantu saat itu juga.

**Bagaimana membuktikan DDA benar-benar bekerja?** Dengan eksperimen DDA ON vs OFF pada seed yang sama (tabel 4a), grafik D per waktu, dan log Director yang mencatat alasan setiap perubahan.

**Bagaimana PCG menjamin ruangan selalu bisa dimainkan?** Setiap layout diuji dengan BFS flood fill dari pintu masuk; jika pintu keluar atau area reward tidak terjangkau, layout ditolak dan dibuat ulang sampai 5 kali. Jika kelimanya gagal, ruangan dipakai tanpa cover tambahan.

**Mengapa titik spawn diberi jarak minimum?** Supaya musuh tidak muncul tepat di samping Capy, karena itu tidak memberi kesempatan bereaksi. Jaraknya ikut D (7.5 m saat mudah, 4.5 m saat sulit).

**Apa kelemahan Director berbasis rule ini?** Threshold-nya dituning manual dan hasil expert DDA ON menunjukkan tekanan masih bisa berlebihan, sehingga langkah berikutnya adalah menurunkan plafon D atau mengujinya dengan pemain manusia.

## 9. Pengumpulan di Classroom

```
Kelompok Capy Conquest
- Mumtaz  — 5054241031
- Farras  — 5054241038
- Kayla   — 5054241028
Video demo EAS (PCG, DDA, Game AI, ML): <link video>
Repository: <link GitHub>
```
