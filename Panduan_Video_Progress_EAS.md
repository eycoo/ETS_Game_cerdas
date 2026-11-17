# Panduan Video Progress EAS — Capy Conquest
**PCG + DDA + Game AI** · Kelompok: Mumtaz (5054241031), Farras (5054241038), Kayla (5054241028)

Durasi target 6–8 menit. Isinya rekaman layar game asli dan suara anggota. Tidak perlu edit rumit.

---

## 1. Cara menyiapkan rekaman

1. Buka project `GameCerdas_CapyConquest` (atau repo `ETS_Game_cerdas`) di Unity, buka scene `MainMenu`, lalu tekan Play.
2. Gunakan tombol berikut saat demo:

| Tombol | Fungsi |
|---|---|
| **V** | Panel **AI DIRECTOR (DDA + PCG)** + garis debug AI (penempatan cover, jalur pintu, titik spawn) |
| **F7** | DDA on/off (difficulty statis 1.00), untuk membandingkan |
| **F1** | God mode, supaya tidak mati saat sedang menjelaskan |
| **F2** | Bunuh semua musuh di ruangan (mempercepat ke ruangan berikutnya) |

3. Badge **DIFFICULTY x.xx** di kiri atas selalu tampil dan berkedip setiap kali nilainya berubah.
4. Log DDA tersimpan di `%USERPROFILE%\AppData\LocalLow\<company>\<product>\dda_log.txt` dan bisa dibuka saat menjelaskan bagian integrasi.

**Urutan rekaman yang disarankan:**
- **Run A:** main normal, DDA on, tekan V. Perlihatkan ruangan 1 → 2: cover tersusun, wave muncul, dan difficulty naik.
- **Run B:** sengaja kena damage sampai HP < 30% dan perlihatkan difficulty turun (rule recovery).
- **Run C:** tekan F7 (DDA off) dan perlihatkan difficulty terkunci di 1.00.

---

## 2. Isi yang dijelaskan (ringkas)

### Konsep game
Top-down dungeon crawler 3D. Pemain (Capybara) melewati 5 ruangan: Garden, Barracks, Library, Cave, dan Boss Golem King. Setiap ruangan terdiri dari beberapa wave musuh dan pintu baru terbuka setelah semua wave habis.

### PCG — apa yang di-generate (`Assets/Scripts/PCG/RoomGenerator.cs`)

| Yang di-generate | Cara | Parameter utama |
|---|---|---|
| **Layout cover/prop** tiap ruangan | Prop dipilih dengan weighted random per tema (Garden: bush/rock/mushroom, dst.) | `CoverCount` (dari DDA), seed |
| **Komposisi wave** | Budget-based: setiap musuh punya *cost*. Musuh khas ruangan diisi dulu, sisanya weighted random | `WaveBudget` = base × difficulty, maks 12 musuh |
| **Titik spawn** | Sel acak di NavGrid, harus walkable, terjangkau, dan tidak terlalu dekat pemain | `MinSpawnDistance` (dari DDA) |

- **Controlled randomness (P09):** jalur pintu dan area reward dikosongkan, prop tidak boleh overlap (Physics.CheckBox), ada jarak minimum antar-prop, dan maksimal 30 percobaan per prop.
- **Validasi generate-and-test (P10):** setelah layout jadi, dilakukan BFS flood fill di NavGrid. Pintu keluar dan reward harus terjangkau, dan area yang bisa dijalani tidak boleh berkurang. Kalau gagal, layout di-generate ulang (maks 5×), lalu fallback ke ruangan kosong.
- **Seed:** `System.Random` dengan hash (run seed, nomor ruangan), jadi seed yang sama selalu menghasilkan ruangan yang sama.

### DDA — AI Director (`Assets/Scripts/Director/`)

**Indikator performa pemain** dihitung per evaluation window (1 wave, maks 25 detik):

`Skill = 0.35·Health + 0.30·Kill + 0.20·Damage + 0.15·Accuracy` (rumus P11)

| Rule (urut prioritas) | Aksi |
|---|---|
| HP < 30% (P15 *player low health*, juga dicek di tengah wave) | difficulty −0.15 |
| Damage besar dalam window (DamageScore < 0.15) | −0.15 |
| Skill > 0.75 | +0.10 |
| Skill < 0.35 | −0.15 |
| Selain itu | tetap |

Difficulty di-clamp di rentang 0.75–1.50. Window yang lebih pendek dari 8 detik tidak dievaluasi karena datanya terlalu sedikit.

**Parameter yang berubah** (D = difficulty, intensity = posisi D di 0..1):

| Ke mana | Parameter |
|---|---|
| Stat musuh | HP ×D, damage ×Lerp(1,D,0.5), speed ×Lerp(1,D,0.25) |
| **PCG** | budget wave ×D, cover ruangan berikutnya 9→3, jarak spawn minimum 7.5→4.5 |
| **Game AI** | cooldown serang/cast/hop/swoop ÷Lerp(1,D,0.6), jarak pandang ×Lerp(1,D,0.4) |
| Bantuan | peluang drop yuzu (heal) naik hingga 3× saat D < 1 |

### Game AI (NPC)

| Musuh | Perilaku | Metode keputusan |
|---|---|---|
| Slime | lompat mengejar, membelah | FSM + perception (sight/hearing) |
| Skeleton Warrior | patrol → chase → wind-up serang | FSM + A* NavGrid |
| Skeleton Archer | jaga jarak, tembak | FSM + line of sight |
| Wizard | cast, teleport, summon | FSM + cooldown |
| Eye Bat | swoop (menukik) | FSM + timer |
| Golem King (boss) | fase serangan | FSM bertahap |

Parameter cooldown dan persepsi di atas yang diubah oleh DDA.

### Integrasi sistem
`Performa pemain (HP, kill, damage, akurasi) → AI Director (skill score + rule) → difficulty → [PCG: budget wave, cover, jarak spawn] + [Game AI: cooldown, persepsi] + [stat musuh] → gameplay berubah`

---

## 3. Hasil pengujian (sebagai bukti di video)

**Uji PCG (edit mode):** 1.200 layout (100 seed × 4 ruangan × 3 jumlah cover), rata-rata ±2 ms per layout, tidak ada layout yang memblokir pintu/reward. Saat aturan penempatan dimatikan (uji negatif), BFS menolak 14,5% layout di ruangan 1. Artinya validasi BFS benar-benar bekerja.

**Uji DDA dengan AutoPilot** (seed 101/202/303):

| Profil | DDA OFF | DDA ON | Rentang difficulty (ON) |
|---|---|---|---|
| Expert (seed 101) | Victory 216 s, damage 90 | Victory 351 s, damage 242 | 1.10 – 1.50 |
| Human-like | 3/3 Victory | 1/3 Victory | 0.75 – 1.50 |
| Novice | 1/3 Victory | 0/3 Victory | 0.75 – 1.30 |

**Temuan (jujur, untuk dibahas di video):**
- DDA **membaca performa dengan benar**. Expert dibuat lebih sulit (D sampai 1.50, budget wave room 3 dari 9/14/15 menjadi 13/21/22, cover dari 7 menjadi 3). Saat HP pemain di bawah 30%, D turun sampai 0.75 dan ruangan berikutnya diberi 9 cover.
- **Masalahnya:** di ruangan 1 (slime, mudah) semua profil terlihat "dominan", sehingga D sudah naik ke 1.20–1.30 sebelum masuk Barracks/Library. Pemain lemah akhirnya kalah di ruangan 3 sebelum D sempat turun. Contoh log Novice seed 101: `1.00→1.10→1.20→1.30` di room 1–2, lalu di room 3 `HP 0.22 → 1.30→1.15`, game over.
- Kesimpulan: aturannya sudah responsif, tetapi kenaikan di awal terlalu cepat. Ini menjadi bahan progress berikutnya.

## 4. Progress berikutnya
1. Ekspektasi skill **per ruangan** (kill rate target berbeda untuk slime dan wizard), supaya ruangan mudah tidak menaikkan D berlebihan.
2. Batasi kenaikan D di 2 ruangan pertama, atau gunakan rata-rata beberapa window.
3. Uji ulang 3 profil × 3 seed dengan target: win rate Novice naik dan Expert tetap tertantang.
4. Uji coba ke pemain manusia (playtest teman) dan polish UI panel Director.

---

## 5. Naskah VO (±7 menit)

> Rekam suara masing-masing (HP juga bisa), simpan sebagai `vo_farras.m4a`, `vo_mumtaz.m4a`, `vo_kayla.m4a`. Video tinggal kususun seperti P10.

### Farras — Konsep & Progress (±1,5 menit) · *layar: menu → masuk ruangan 1*
"Halo, kami dari kelompok Capy Conquest: saya Farras, bersama Mumtaz dan Kayla. Game kami adalah top-down dungeon crawler. Pemain bermain sebagai capybara yang harus melewati lima ruangan, yaitu Garden, Barracks, Library, Cave, dan terakhir boss Golem King. Setiap ruangan berisi beberapa gelombang musuh, dan pintu baru terbuka setelah semua musuh dikalahkan.
Untuk EAS, kami menambahkan tiga sistem kecerdasan. Pertama, PCG untuk men-generate isi ruangan dan gelombang musuh. Kedua, DDA lewat AI Director yang menyesuaikan tingkat kesulitan dengan performa pemain. Ketiga, Game AI musuh yang parameternya ikut diatur oleh DDA. Ketiganya sudah berjalan di game, dan kami juga sudah melakukan pengujian otomatis."

### Mumtaz — PCG & DDA (±3 menit) · *layar: tekan V, perlihatkan cover, garis debug, panel Director*
"Bagian PCG men-generate tiga hal: susunan cover di setiap ruangan, komposisi gelombang musuh, dan titik spawn. Prop cover dipilih dengan weighted random sesuai tema ruangan. Penempatannya mengikuti aturan: jalur pintu dan area reward harus kosong, prop tidak boleh tumpang tindih, dan ada jarak minimum antar-prop. Garis kuning ini jalur pintu, kotak hijau adalah prop.
Setelah ruangan jadi, kami melakukan validasi dengan BFS di grid navigasi. Kalau pintu keluar atau reward tidak terjangkau, ruangan di-generate ulang. Dari 1.200 layout yang diuji, tidak ada yang memblokir jalan. Saat aturannya kami matikan, BFS menolak sekitar 14 persen layout, jadi validasinya memang bekerja. Semuanya memakai seed, sehingga seed yang sama menghasilkan ruangan yang sama.
Gelombang musuh memakai sistem budget. Setiap musuh punya cost, musuh khas ruangan dimasukkan lebih dulu, lalu sisanya diisi secara acak berbobot.
Lalu DDA. AI Director mengukur empat indikator: sisa HP, kecepatan membunuh, damage yang diterima, dan akurasi tembakan. Keempatnya digabung menjadi skill score dengan bobot 35, 30, 20, dan 15 persen. Evaluasi dilakukan setiap satu gelombang, bukan setiap frame. Kalau skill di atas 0,75, difficulty naik 0,1. Kalau di bawah 0,35, atau HP di bawah 30 persen, difficulty turun 0,15. Nilainya dibatasi antara 0,75 dan 1,5. Di kiri atas terlihat badge difficulty yang berubah saat evaluasi."

### Kayla — Game AI, Integrasi, Hasil, Next (±2,5 menit) · *layar: musuh beraksi, panel bagian 3, lalu tekan F7*
"Untuk Game AI, setiap musuh memakai finite state machine dengan persepsi penglihatan dan pendengaran, serta pathfinding A* di grid. Skeleton patroli lalu mengejar, archer menjaga jarak dan menembak, wizard bisa teleport dan memanggil musuh, dan bat menukik.
Integrasinya begini: performa pemain dibaca AI Director, lalu difficulty yang dihasilkan diteruskan ke tiga tempat. Ke PCG, difficulty mengatur budget gelombang, jumlah cover di ruangan berikutnya, dan jarak spawn. Ke Game AI, difficulty mengatur cooldown serangan dan jarak pandang musuh. Ke stat musuh, difficulty mengatur HP, damage, dan kecepatan. Kalau pemain kesulitan, peluang drop heal juga naik.
Kami menguji dengan bot berprofil expert, human-like, dan novice, masing-masing dengan DDA hidup dan mati. Untuk pemain expert, DDA bekerja sesuai harapan: difficulty naik sampai 1,5 dan gelombangnya jadi lebih besar. Tapi kami juga menemukan masalah. Di ruangan pertama yang mudah, semua pemain terlihat dominan, sehingga difficulty sudah naik sebelum masuk ruangan yang sulit, dan pemain novice malah lebih sering kalah.
Progress berikutnya adalah membuat target skill per ruangan, membatasi kenaikan di awal permainan, lalu menguji ulang dan melakukan playtest dengan pemain asli. Sekian dari kami, terima kasih."

---

## 6. Pengumpulan di Classroom

```
Kelompok Capy Conquest
- Mumtaz  — 5054241031
- Farras  — 5054241038
- Kayla   — 5054241028
Video progress EAS (PCG, DDA, Game AI): <link video>
Repository: <link GitHub ETS_Game_cerdas>
```

## 7. Push ke GitHub (dilakukan sendiri)

Semua file baru dan perubahan sudah kusalin ke `C:\Users\Mumtaza\ETS_Game_cerdas`. Packages dan ProjectSettings sengaja tidak disalin karena di project kerja ada paket MCP. Repo itu juga masih menyimpan perubahan revisi ETS yang belum di-commit, jadi semuanya ikut masuk ke commit ini.

```bash
cd C:\Users\Mumtaza\ETS_Game_cerdas
git status                      # cek: Scripts/Director, Scripts/PCG, Prefabs/PCG, dll.
git checkout -b eas-progress    # opsional, kalau mau branch terpisah
git add -A
git commit -m "EAS progress: PCG room/wave generator, AI Director DDA, AI parameter integration"
git push -u origin eas-progress   # atau: git push (kalau langsung di main)
```

Setelah itu, buka repo di Unity sekali untuk memastikan tidak ada error compile sebelum link-nya dikumpulkan.
