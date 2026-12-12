# Naskah Kayla — Progress EAS (±2 menit)

> Angka dari `train_skill_model.py` dan `Docs/eas_report/report.md` (12 run AutoPilot, 2 Des 2026).

| # | Layar (tampilkan) | Durasi |
|---|---|---|
| 1 | Game jalan, panel AI Director (HUD) terlihat | 10 dtk |
| 2 | Pergantian wave: toast "WAVE 2/3" + portal ungu, lalu baris log `jeda wave ... portal ...` | 30 dtk |
| 3 | Terminal: output `python Tools/ml/train_skill_model.py` (116 sampel, AUC 0.804, bobot fitur) | 25 dtk |
| 4 | Game: tekan **F8**, baris ML di HUD berubah ON/OFF + nilai `P(struggle)` di log | 25 dtk |
| 5 | `Docs/eas_report/report.md`: tabel hasil per profil, DDA ON vs OFF | 30 dtk |

---

**[1 — HUD]**
"Saya Kayla. Di progress kali ini saya menambah dua hal: spawn timing yang ikut DDA, dan model machine learning yang sekarang sudah dilatih dan aktif di game."

**[2 — pergantian wave]**
"Sebelumnya, jeda antar-wave dan lama portal sebelum musuh muncul selalu tetap. Sekarang keduanya dibaca dari difficulty. Kalau pemain kesulitan, jeda antar-wave bisa sampai 2,5 detik dan portal terlihat 1,2 detik, jadi pemain punya waktu bersiap. Kalau pemain dominan, jeda tinggal setengah detik dan portal 0,45 detik, sehingga wave datang lebih agresif. Setiap perubahan tercatat di log seperti yang terlihat di sini."

**[3 — training]**
"Untuk ML, data kami ambil dari 13 run AutoPilot dengan tiga profil, novice, human, dan expert, dengan DDA nyala dan mati. Hasilnya 116 sampel. Setiap sampel berisi tujuh fitur: HP, kill, damage, akurasi, HP yang hilang, durasi, dan difficulty. Targetnya: apakah window **berikutnya** berat untuk pemain. Logistic regression mendapat AUC 0,80, jadi model sudah bisa membedakan window yang berisiko dari yang aman. Bobotnya juga masuk akal: HP rendah dan damage besar menaikkan risiko, begitu juga difficulty tinggi. Tapi datanya timpang. Hanya 17 persen yang tergolong kesulitan, jadi akurasinya, 0,52, belum melampaui baseline 0,92. Langkah berikutnya adalah menambah data dan mengatur ulang ambang prediksi."

**[4 — F8 di game]**
"Model ini dibaca langsung oleh AI Director. Kalau peluang kesulitan di atas 0,65, difficulty diturunkan **sebelum** pemain jatuh. Jadi DDA kami tidak hanya reaktif, tapi juga prediktif. Dengan F8, ML bisa dimatikan untuk perbandingan, dan rule DDA tetap berjalan."

**[5 — hasil eksperimen]**
"Ini hasil 12 run dengan seed yang sama untuk DDA nyala dan mati. Profil human menang di kedua run dengan DDA, sedangkan tanpa DDA satu run kalah di ruangan 4. Profil expert jadi lebih tertantang: difficulty naik sampai 1,3 dan run-nya berakhir di ruangan 4. Profil novice masih kalah walaupun difficulty sudah di batas bawah 0,75, jadi bantuan di level terendah masih perlu diperkuat. Karena tiap profil baru diuji satu sampai dua run, hasil ini belum kami anggap kesimpulan akhir. Sekian dari saya, terima kasih."
