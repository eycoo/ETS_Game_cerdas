# Panduan Tugas Pert 14 (Unity ML-Agents) & Demo Zoom Progress FP

**Project:** Capy Conquest (Unity 6 `6000.6.3f1`)  
**Behavior ML-Agents:** `CapyCollector` (Reinforcement Learning — PPO)  
**Scene ML-Agents:** `Assets/Scenes/MLAgentArena.unity` (9 arena paralel)

---

## 1. Apa yang Sudah Disiapkan

| Komponen | Lokasi | Fungsi |
|---|---|---|
| Package Unity ML-Agents | `Packages/manifest.json` | `com.unity.ml-agents: 4.1.0` (Unity Inference Engine) |
| Agent RL | `Assets/Scripts/MLAgents/CapyMLAgent.cs` | Capybara belajar mengumpulkan Yuzu sambil menghindari 2 musuh Goo & dinding (17 Vector Observations, 2 Continuous Actions) |
| Musuh Arena | `Assets/Scripts/MLAgents/MLArenaHazard.cs` | Musuh Goo yang berpatroli + mengejar ringan (`chaseWeight = 0.35`) |
| HUD & Kamera Demo | `Assets/Scripts/MLAgents/MLAgentHUD.cs` | Menampilkan Episode, Total Yuzu, Avg Reward (20 ep), Best Reward, kontrol kamera (`0` overview, `1–3` zoom, `Space` 1x/4x) |
| Scene Builder 1-Klik | `Assets/Editor/CapyMLAgentSceneBuilder.cs` | Menu `Capy Conquest → 8. Build ML-Agents Scene` & `9. Assign Latest Trained .onnx` |
| Config PPO | `Tools/mlagents/capy_mlagent.yaml` | Hyperparameter PPO (`max_steps: 250000`, `hidden_units: 128`, `num_layers: 2`) |
| Script Training & TensorBoard | `Tools/mlagents/train.ps1`, `Tools/mlagents/tensorboard.ps1` | Menjalankan `mlagents-learn` dan grafik TensorBoard via Python 3.10 venv (`Tools/mlagents/.venv`) |

---

## 2. Langkah Menjalankan & Training (Sekitar 5–10 Menit)

1. **Buka Unity Editor** pada project `D:\Kuliah\Sem5\game-cerdas\ets`.
   - Unity otomatis memuat `com.unity.ml-agents` `4.1.0` dari `manifest.json` dan meng-compile script.
2. **Generate Scene ML-Agents (1 klik):**
   - Di menu atas Unity, klik **`Capy Conquest → 8. Build ML-Agents Scene (MLAgentArena)`**.
   - Scene `Assets/Scenes/MLAgentArena.unity` langsung terbuka dengan **9 arena paralel** (Kapi, Yuzu emas, 2 Goo).
3. **Uji Manual dulu (opsional, bagus untuk rekaman "sebelum training"):**
   - Pilih salah satu `CapyMLAgent`, ubah `Behavior Type` ke `Heuristic Only`, tekan **Play**, gerakkan pakai **WASD / Arrow Keys**.
   - Kembalikan `Behavior Type` ke **`Default`** sebelum training.
4. **Mulai Training PPO:**
   - Buka terminal PowerShell di folder project (`D:\Kuliah\Sem5\game-cerdas\ets`), jalankan:
     ```powershell
     .\Tools\mlagents\train.ps1 -Force
     ```
   - Tunggu sampai muncul tulisan **`Listening on port 5004. Start training by pressing the Play button in the Unity Editor.`**
   - Klik **Play** di Unity Editor!
   - Training dengan 9 arena paralel akan cepat naik reward-nya (dalam 2–5 menit di 100k–250k steps, Avg Reward biasanya sudah positif tinggi). Bisa dihentikan lebih cepat dengan `Ctrl+C` di terminal jika Mean Reward sudah tinggi & stabil (file `.onnx` tetap otomatis tersimpan di `results/capy_collector_v1/CapyCollector.onnx`).
5. **Buka Grafik TensorBoard (untuk bukti video & Zoom):**
   ```powershell
   .\Tools\mlagents\tensorboard.ps1
   ```
   Buka `http://localhost:6006` → tunjukkan grafik **`Environment/Cumulative Reward`** yang naik.
6. **Pasang Model `.onnx` Hasil Training (1 klik):**
   - Stop Play Mode di Unity.
   - Klik menu **`Capy Conquest → 9. Assign Latest Trained .onnx to MLAgentArena`**.
   - Model otomatis disalin ke `Assets/MLModels/CapyCollector.onnx`, dipasang ke semua 9 agent, dan mode diubah ke `InferenceOnly`.
   - Tekan **Play** → Capybara sekarang bergerak mandiri mengambil Yuzu & menghindari Goo tanpa perlu terminal Python!

---

## 3. Outline Video Tugas Pert 14 (± 3–5 Menit)

1. **Intro (± 20 detik):** Perkenalan kelompok & tujuan agent (`CapyCollector`: Capybara belajar mengumpulkan Yuzu sambil menghindari 2 musuh Goo menggunakan Unity ML-Agents + algoritma PPO).
2. **Arsitektur Agent (± 45 detik):**
   - Tunjukkan `CapyMLAgent.cs` sekilas:
     - **Observations (17 float):** posisi & kecepatan agent, vektor & jarak ke Yuzu, vektor & jarak ke 2 musuh Goo, jarak ke 4 dinding.
     - **Actions (2 continuous):** gerak X dan Z.
     - **Rewards:** `+1.0` ambil Yuzu (lantai flash hijau), distance shaping ringan, `-1.0` kena Goo (flash merah), `-0.5` nabrak dinding (flash oranye), `-0.0008` step penalty.
   - Tunjukkan `capy_mlagent.yaml` (algoritma PPO, 2 layer × 128 hidden units).
3. **Proses Training (± 60 detik):**
   - Rekam terminal `train.ps1` berjalan + 9 arena paralel di Unity (tekan `0` overview dan `1` zoom).
   - Tunjukkan angka `Mean Reward` naik di terminal & grafik `Cumulative Reward` di **TensorBoard** (`localhost:6006`).
4. **Hasil Inference `.onnx` (± 60 detik):**
   - Tunjukkan `BehaviorParameters` sudah terisi `CapyCollector.onnx` (`InferenceOnly`).
   - Tekan Play → zoom ke Arena #1 (`1`) dan Overview (`0`), tunjukkan HUD (Avg Reward & Total Yuzu terus naik, agent lincah menghindari Goo).

---

## 4. Rundown Demo Zoom (Tugas Pert 14 + Progress FP)

1. **Bagian 1 — Demo Tugas Pert 14 (ML-Agents):**
   - Buka scene `Assets/Scenes/MLAgentArena.unity`, tekan Play (sudah `InferenceOnly` pakai `.onnx`).
   - Tunjukkan overview (`0`) → zoom (`1`) → perlihatkan HUD + TensorBoard.
2. **Bagian 2 — Demo Progress FP (`CapyConquest.unity`):**
   - Buka `Assets/Scenes/MainMenu.unity` atau `CapyConquest.unity`, ikuti urutan di `Panduan_EAS_CapyConquest.md`:
     - Tekan **`V`** untuk panel **AI Vision + AI DIRECTOR**.
     - Tunjukkan **PCG** (cover + validasi BFS + spawn points), **DDA** (stance Defensive / Balanced / Aggressive), **ML `SkillModel` P(struggle)** (`F8` toggle), **perbandingan DDA ON/OFF** (`F7`), dan **AI Test Lab** dari Main Menu.
