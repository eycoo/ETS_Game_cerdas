# Naskah Kayla — Progress EAS (±2 menit)

> Isi angka `[...]` dari output `train_skill_model.py` dan `Docs/eas_report.html` setelah eksperimen selesai.

| # | Layar (tampilkan) | Durasi |
|---|---|---|
| 1 | Game jalan, panel AI Director (HUD) terlihat | 10 dtk |
| 2 | Pergantian wave: toast "WAVE 2/3" + portal ungu, lalu baris log `jeda wave ... portal ...` | 30 dtk |
| 3 | Terminal: output `python Tools/ml/train_skill_model.py` (sampel, akurasi, baseline, AUC) | 25 dtk |
| 4 | Game: tekan **F8**, baris ML di HUD berubah ON/OFF + nilai `P(struggle)` di log | 25 dtk |
| 5 | `Docs/eas_report.html`: grafik D vs waktu, novice/human/expert, DDA ON vs OFF | 30 dtk |

---

**[1 — HUD]**
"Saya Kayla. Di progress kali ini saya menambah dua hal: spawn timing yang ikut DDA, dan model machine learning yang sekarang sudah dilatih dan aktif di game."

**[2 — pergantian wave]**
"Sebelumnya, jeda antar-wave dan lama portal sebelum musuh muncul selalu tetap. Sekarang keduanya dibaca dari difficulty. Kalau pemain kesulitan, jeda antar-wave bisa sampai 2,5 detik dan portal terlihat 1,2 detik, jadi pemain punya waktu bersiap. Kalau pemain dominan, jeda tinggal setengah detik dan portal 0,45 detik, sehingga wave datang lebih agresif. Setiap perubahan tercatat di log seperti yang terlihat di sini."

**[3 — training]**
"Untuk ML, data diambil dari [jumlah] run AutoPilot dengan tiga profil, novice, human, dan expert, dengan DDA nyala dan mati. Hasilnya [jumlah] sampel. Setiap sampel berisi tujuh fitur: HP, kill, damage, akurasi, HP yang hilang, durasi, dan difficulty. Targetnya: apakah window **berikutnya** berat untuk pemain. Logistic regression mendapat akurasi test [x], dibanding baseline [y], dengan AUC [z]."

**[4 — F8 di game]**
"Model ini dibaca langsung oleh AI Director. Kalau peluang kesulitan di atas 0,65, difficulty diturunkan **sebelum** pemain jatuh. Jadi DDA kami tidak hanya reaktif, tapi juga prediktif. Dengan F8, ML bisa dimatikan untuk perbandingan, dan rule DDA tetap berjalan."

**[5 — grafik]**
"Ini hasil eksperimen dengan seed yang sama. [Contoh: pemain novice dengan DDA bertahan sampai ruangan [n], tanpa DDA kalah di ruangan [m]. Pemain expert dengan DDA naik ke stance Aggressive.] Sekian dari saya, terima kasih."

---

### Catatan jujur (kalau hasilnya jelek)
Kalau akurasi ≤ baseline, ganti kalimat [3] dengan: "Akurasinya belum melampaui baseline, jadi datanya masih kurang. Run tambahan sedang kami kumpulkan." Jangan klaim model membantu kalau angkanya tidak mendukung.
