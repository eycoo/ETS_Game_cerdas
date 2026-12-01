# Panduan Video Progress EAS #2 — Capy Conquest
**PCG + DDA + Game AI + ML** · Kelompok: Mumtaz (5054241031), Farras (5054241038), Kayla (5054241028)

Durasi target **6 menit**. Isinya rekaman layar game asli dan suara anggota. Fokus video ini: **apa yang berubah sejak video progress sebelumnya** (commit `8cc12d9`, branch `eas-progress`), bukan menjelaskan ulang sistem dari nol.

---

## 1. Cara menyiapkan rekaman

1. Buka project di Unity (branch `eas-recreate`), buka scene `MainMenu`, lalu tekan Play.
2. Gunakan tombol berikut saat demo:

| Tombol | Fungsi | Baru? |
|---|---|---|
| **V** | Panel **AI DIRECTOR** + garis debug AI. Panel sekarang juga menampilkan **taktik AI**, **grafik D**, dan **P(struggle) ML** | diperluas |
| **F7** | DDA on/off (difficulty statis 1.00) | sama |
| **F8** | Model ML on/off (rule DDA tetap jalan) | **baru** |
| **F1** | God mode | sama |
| **F2** | Bunuh semua musuh di ruangan | sama |
| **F10** | AutoPilot | sama |

3. Badge kiri atas sekarang berbunyi `DIFFICULTY 1.20 AGGRESSIVE`. Selain angka, badge menampilkan **sikap taktis** musuh (Defensive / Balanced / Aggressive).
4. Menu editor baru: **Capy Conquest → 6. Run DDA Experiment (ON vs OFF)** dan **7. Collect ML Dataset**. Grafik dibuat dengan `python Tools/eas_report.py` dan tersimpan di `Docs/eas_report/`.

**Urutan rekaman yang disarankan:**
- **Run A (DDA naik):** main bagus di Ruang 1–2 dengan `V`. Perlihatkan log "tunggu konfirmasi 1/2", lalu D naik. Saat badge menjadi **AGGRESSIVE**, perlihatkan skeleton berlabel `FLANK` dan lingkaran oranye (titik kepung).
- **Run B (DDA turun):** sengaja kena damage sampai HP < 30%. Badge menjadi **DEFENSIVE**, skeleton berlabel `HOLD (wait attack token 1/1)`, skeleton sekarat `FLEE`, dan yuzu muncul di antara wave.
- **Run C:** tekan `F7` (DDA off), lalu tunjukkan grafik `Docs/eas_report/difficulty.png`.

---

## 2. Apa yang berubah sejak video progress sebelumnya

### Basis project
| Sebelumnya | Sekarang |
|---|---|
| Branch `eas-progress` dibuat dari versi ETS lama (sebelum model FBX CapyQuest dan serangan gaya HoloCure) | Digabung ke versi `main` terbaru: model karakter FBX, bidik mouse, serang sambil berlari. Perception, AI Test Lab, dan eksperimen dari Mumtaz tetap dipertahankan. Kode yang dobel (dua AI Director, dua set prop PCG, dua cara menghitung akurasi) disatukan menjadi satu |

### DDA — menjawab temuan video sebelumnya
Di video sebelumnya kami menemukan masalah: *"di ruangan 1 semua profil terlihat dominan, D sudah naik sebelum masuk Library, pemain lemah kalah di ruangan 3."*

| Bagian | Sebelumnya | Sekarang |
|---|---|---|
| Kill score | kill per menit (target 16/menit), slime = wizard | **cost ancaman yang dikalahkan per detik** (cost dari PCG: slime kecil 1, wizard 5), target 0,4/detik |
| Kenaikan D | langsung +0,10 setiap window bagus | naik hanya setelah **2 window bagus berturut-turut** (konfirmasi). Penurunan tetap langsung (asimetris) |
| Awal permainan | tidak dibatasi | **plafon bertahap**: D maksimal 1,0 + 0,1 × nomor ruangan (R1 1,10 · R2 1,20 · R3 1,30 · R4 1,40) |
| HP menipis | skill tinggi tetap menaikkan D walau HP tinggal setengah | D **ditahan** (tidak naik) selama HP pemain < 60% |
| Boss | — | Boss Golem **tidak** diskalakan DDA (klimaks dengan tantangan tetap) |
| Prediksi | hanya reaktif | rule **ML**: P(struggle) > 0,65 → D −0,15 sebelum pemain jatuh |
| Output ke game | angka saja | angka **+ sikap taktis musuh** (lihat bawah) |

### DDA → Game AI: sekarang mengubah keputusan, bukan hanya angka
Sebelumnya DDA hanya mengubah cooldown dan jarak pandang. Sekarang D menentukan **stance** (`TacticsDirector.cs`):

| Stance | D | Perilaku musuh |
|---|---|---|
| **Defensive** | < 0,95 | Maks **1 penyerang** sekaligus (*attack token*); skeleton lain **HOLD** melingkar menunggu giliran; skeleton HP < 40% **FLEE**; archer menjaga jarak ×1,25; wizard teleport lebih cepat; shared alert hanya 6 m |
| **Balanced** | 0,95–1,2 | Maks 2 penyerang; kabur saat HP < 20%; shared alert 9 m |
| **Aggressive** | ≥ 1,2 | Maks 4 penyerang; skeleton **FLANK** (mengepung dari samping/belakang); archer **crossfire** (memilih sudut tembak yang belum dipakai teman); wizard +1 summon; shared alert 13 m; tidak ada yang kabur |

### PCG tambahan
| Sebelumnya | Sekarang |
|---|---|
| Pool musuh tetap per ruangan | Pool ikut stance: Defensive **disederhanakan** (musuh khas + 1 tipe), Aggressive **+1 tipe tamu** dari ruangan lain |
| Jumlah wave tetap | Stance Aggressive saat masuk ruangan → **+1 wave** (budget 70% wave terakhir) |
| Bantuan hanya peluang drop heal | **Resource PCG**: yuzu diletakkan di antara wave (Defensive 2, Balanced 1 jika HP < 60%, Aggressive 0), di sel terjangkau BFS, 3–7 m dari pemain, ≥ 2 m antar-buah |
| — | Validasi wave: tidak boleh kosong; batas per tipe (Wizard 2, Archer 3) |

### Machine Learning (baru)
| | |
|---|---|
| Data | setiap window DDA ditulis ke `dda_dataset.csv` (`DDADataset.cs`) |
| Fitur | health, kill, damage, accuracy, HP hilang, durasi window, D |
| Target | apakah window **berikutnya** berat (HP < 30%, damage besar, atau mati) |
| Model | logistic regression (`Tools/ml/train_skill_model.py`) → `Resources/SkillModel.json` → dibaca `SkillModel.cs` |
| Di game | bar `ML P(struggle)` di panel, rule `ML: risiko kesulitan`, `F8` on/off |

### Pengujian
| Sebelumnya | Sekarang |
|---|---|
| AutoPilot bisa **buntu**: menebas cover terus karena wizard/slime bersembunyi di belakangnya (akurasi 5%, satu wave sampai 300 detik, satu run macet 3.000 detik) | AutoPilot mencari posisi yang punya **garis pandang**, dan jika 6 detik tidak ada serangan yang kena ia berhenti "diam menyerang" lalu mendekat. Ruang Library turun dari ±250 s ke ±50 s |
| Eksperimen dijalankan manual | Menu **6. Run DDA Experiment** (3 profil × DDA ON/OFF) + **7. Collect ML Dataset**, lalu `eas_report.py` membuat grafik dan tabel |

---

## 3. Hasil pengujian (seed 4242, PCG ON)

Pengujian kami lakukan berulang. Setiap putaran menemukan masalah yang langsung kami perbaiki:

| Putaran | Temuan | Perbaikan |
|---|---|---|
| 1 | AutoPilot buntu di belakang cover, hasil uji tidak valid | AutoPilot mencari garis pandang dan mendekat saat buntu |
| 2 | Boss ikut diskalakan DDA: di D 1,5 boss HP ×1,5, expert kalah di boss | Boss dikecualikan dari DDA |
| 3 | D terus naik walau HP pemain tinggal 37–54%, expert kalah di Library | D ditahan selama HP < 60% |
| 4 | Ruang 2 terlalu mudah: human naik ke D 1,4 lalu kalah di Library | Plafon D bertahap per ruangan (**belum diuji ulang**) |

Hasil putaran 3 (sesudah perbaikan bot, boss, dan HP < 60%; sebelum plafon per ruangan):

| Profil | DDA OFF | DDA ON | Jalur D (ON) |
|---|---|---|---|
| Expert | Victory 196 s, damage 46 | **Victory 291 s, damage 152** | naik, lalu turun saat HP menipis, akhir 0.90 |
| Human-like | Victory 202 s, damage 159 | GameOver di Library, t = 150 s | 1.00 → **1.40** (Ruang 2) → 1.10 |
| Novice | *(belum diuji)* | *(belum diuji)* | — |

**Temuan (jujur, untuk dibahas di video):**
- Untuk expert, DDA bekerja sesuai tujuan. Run menjadi ±1,5× lebih panjang dengan damage ±3× lebih besar, tetapi tetap menang, dan D turun lagi saat HP-nya menipis.
- Untuk human, Ruang 2 masih terlalu mudah, sehingga D sudah 1,4 sebelum Library dan pemain kalah. Karena itu kami menambah **plafon D per ruangan**, tetapi uji ulangnya belum selesai.
- Model ML sudah terpasang (pipeline data → training → game), tetapi **belum dilatih**: dataset dari eksperimen ikut diulang setiap kali aturan DDA berubah.

## 4. Progress berikutnya
1. Uji ulang 3 profil × DDA ON/OFF dengan plafon per ruangan. Target: human dan novice menang dengan DDA ON, expert tetap tertantang.
2. Kumpulkan dataset (menu 7), latih SkillModel, lalu bandingkan DDA rule-only dengan DDA + ML (`F8`).
3. Uji beberapa seed dan playtest dengan pemain asli.

---

## 5. Naskah VO (±6 menit)

> Rekam suara masing-masing, simpan sebagai `vo_mumtaz.m4a`, `vo_farras.m4a`, `vo_kayla.m4a`.

### Mumtaz — Pembuka & perbaikan DDA (±2 menit) · *layar: menu → Ruang 1–2 dengan V, perlihatkan log "tunggu konfirmasi" dan badge*
"Halo, kami kelompok Capy Conquest: saya Mumtaz, bersama Farras dan Kayla. Ini progress kedua EAS kami. Di video sebelumnya, PCG, DDA, dan Game AI sudah terhubung, tetapi kami menemukan satu masalah: di ruangan pertama yang mudah, semua pemain terlihat dominan, difficulty sudah naik sebelum masuk Library, dan pemain lemah kalah di sana.

Sejak itu ada empat perubahan di AI Director. Pertama, kill score tidak lagi menghitung jumlah musuh per menit, tetapi **cost ancaman per detik**. Cost-nya kami ambil dari sistem PCG, jadi mengalahkan wizard bernilai lima kali slime kecil. Kedua, difficulty baru naik setelah **dua window bagus berturut-turut**. Di log terlihat tulisan 'tunggu konfirmasi satu per dua'. Turunnya tetap langsung, karena pemain yang tertekan butuh bantuan segera. Ketiga, ada **plafon bertahap**: difficulty maksimal 1,1 di ruangan pertama, 1,2 di ruangan kedua, dan seterusnya, supaya ruangan yang mudah tidak membuat difficulty melonjak sebelum Library. Keempat, difficulty **ditahan** selama HP pemain di bawah 60 persen. Darah yang menipis bukan tanda pemain dominan. Boss juga sengaja tidak ikut diskalakan. Terakhir, ada rule berbasis **machine learning** yang nanti dijelaskan Kayla.

Selain itu, project kami sekarang sudah digabung ke versi game terbaru dengan model karakter baru dan bidikan mouse. Perception, AI Test Lab, dan eksperimen otomatis dari progress sebelumnya tetap ada, dan kode yang dobel sudah kami satukan."

### Farras — DDA mengubah perilaku AI & PCG tambahan (±2 menit) · *layar: badge AGGRESSIVE, skeleton FLANK; lalu HP rendah → DEFENSIVE, HOLD, FLEE, yuzu muncul*
"Saya Farras. Di video sebelumnya, DDA hanya mengubah angka: cooldown serangan dan jarak pandang. Sekarang difficulty juga mengubah **keputusan** musuh lewat tiga sikap taktis, yang terlihat di badge kiri atas.

Saat **Aggressive**, empat musuh boleh menyerang bersamaan. Skeleton tidak lagi berjalan lurus ke Capy, tetapi **mengepung** ke titik di samping dan belakang, ditandai lingkaran oranye ini. Archer memilih sudut tembak yang belum dipakai temannya, jadi Capy terkena tembakan silang.

Saat **Defensive**, kami memakai pola *attack token*: hanya satu musuh jarak dekat yang boleh menyerang. Yang lain berstatus **HOLD**, melingkar menunggu giliran. Skeleton yang darahnya di bawah 40 persen akan **FLEE**, kabur ke sel grid yang jauh dari Capy.

PCG juga bertambah. Pool musuh sekarang ikut sikap tadi. Saat Defensive, jenis musuh disederhanakan. Saat Aggressive, ada satu tipe musuh tamu dari ruangan lain dan **satu wave tambahan**. Lalu ada **resource**: di antara wave, buah yuzu diletakkan di arena, dua buah saat Defensive dan nol saat Aggressive. Posisinya divalidasi BFS, harus terjangkau dan berjarak tiga sampai tujuh meter dari Capy."

### Kayla — ML, hasil uji, dan next (±2 menit) · *layar: panel AI Director (baris ML menulis "model belum dilatih"), file `dda_dataset.csv` dan `train_skill_model.py`; lalu log/grafik difficulty*
"Saya Kayla. Tambahan terbesar progress ini adalah **machine learning**. Setiap window evaluasi disimpan sebagai data dengan tujuh fitur: HP, kill, damage, akurasi, HP yang hilang, durasi, dan difficulty saat itu. Targetnya: apakah window **berikutnya** akan berat bagi pemain. Model logistic regression memprediksi peluang itu. Kalau peluangnya di atas 0,65, difficulty diturunkan sebelum pemain benar-benar jatuh. Dengan begitu DDA kami tidak hanya reaktif, tetapi juga prediktif. Pipeline-nya sudah terpasang di game, dari pencatatan data, script training, sampai pembacaan model dengan tombol F8. Modelnya sendiri belum dilatih, karena dataset ikut diulang setiap kali aturan DDA kami ubah.

Pengujian kami lakukan berulang dengan bot AutoPilot, dan setiap putaran menemukan masalah. Bot sempat buntu menebas cover, boss ikut diperkuat DDA, dan difficulty tetap naik walau darah pemain tinggal setengah. Ketiganya sudah kami perbaiki. Hasilnya, pemain expert dengan DDA tetap menang, tetapi run-nya sekitar satu setengah kali lebih panjang dan damage-nya tiga kali lebih besar, jadi tantangannya naik. Difficulty juga turun lagi saat darahnya menipis.

Profil human masih kalah di Library karena difficulty sudah 1,4 dari ruangan 2. Untuk itu kami menambah plafon difficulty per ruangan, dan uji ulangnya sedang berjalan. Model ML juga akan dilatih dari dataset eksperimen tersebut. Sekian dari kami, terima kasih."

---

## 6. Pengumpulan di Classroom

```
Kelompok Capy Conquest
- Mumtaz  — 5054241031
- Farras  — 5054241038
- Kayla   — 5054241028
Video progress EAS #2 (PCG, DDA, Game AI, ML): <link video>
Repository: <link GitHub>
```
