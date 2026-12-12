# Naskah Kayla — Progress Game Cerdas: Unity ML-Agents (±2 menit)

> Angka diambil dari hasil training aktual `CapyCollector` (`results/capy_collector_v1`, 250.048 step PPO, 9 arena paralel, 11 Des 2026).

| # | Layar (tampilkan) | Durasi |
|---|---|---|
| 1 | Scene `MLAgentArena`, tekan `0` → overview 9 arena | 15 dtk |
| 2 | `CapyMLAgent.cs`: bagian observation, action, reward | 35 dtk |
| 3 | `capy_mlagent.yaml` lalu terminal `train.ps1` jalan + Unity Play | 25 dtk |
| 4 | TensorBoard `localhost:6006` / `Docs/eas_report/mlagents_training.png` → grafik `Environment/Cumulative Reward` | 20 dtk |
| 5 | Play mode `InferenceOnly` (`Assets/MLModels/CapyCollector.onnx`), tekan `1` zoom + HUD | 25 dtk |

---

**[1 — overview arena]**
"Saya Kayla. Di bagian reinforcement learning, kami menambahkan agent RL ke Capy Conquest pakai Unity ML-Agents di scene `MLAgentArena`. Di sini ada sembilan arena paralel supaya training jauh lebih cepat."

**[2 — kode agent]**
"Tugas agent: Capybara harus mengumpulkan Yuzu sambil menghindari dua musuh Goo yang ikut mengejar pelan. Agent menerima 17 observasi: posisi dan kecepatannya sendiri, arah dan jarak ke Yuzu, arah dan jarak ke dua Goo, dan jarak ke empat dinding. Aksinya dua nilai kontinu, gerak X dan Z. Reward-nya: plus 1 setiap ambil Yuzu, minus 1 kalau kena Goo, minus 0,5 kalau nabrak dinding, ditambah distance shaping ringan dan penalti langkah kecil supaya agent tidak diam. Warna lantai berubah—hijau, merah, atau oranye—jadi setiap kejadian langsung terlihat."

**[3 — training]**
"Algoritmanya PPO, jaringan dua layer masing-masing 128 unit, dilatih sampai 250 ribu step. Training dijalankan lewat `mlagents-learn` pada sembilan arena paralel sekaligus."

**[4 — TensorBoard]**
"Di grafik cumulative reward, awalnya reward minus 1,13 di 10 ribu step karena agent masih bergerak acak dan sering kena Goo atau dinding. Sekitar 65 ribu step reward mulai menembus nol, naik ke plus 1,41 di 100 ribu step, mencapai rata-rata plus 2,03 di 240 ribu step, dan checkpoint final di 250 ribu step menyentuh reward 3,17."

**[5 — inference]**
"Model hasil training disimpan sebagai `CapyCollector.onnx` dan dipasang ke kesembilan agent dalam mode `InferenceOnly`, jadi sudah berjalan mandiri di Unity tanpa perlu Python. Scene ini juga bisa diakses langsung lewat tombol `ML-AGENTS RL` di Main Menu. Sekarang Capybara bergerak sendiri mengejar Yuzu sambil menghindari Goo dan dinding. Sekian, terima kasih."
