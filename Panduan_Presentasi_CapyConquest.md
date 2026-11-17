# Panduan Presentasi ETS: Capy Conquest (versi lengkap)

| | |
|---|---|
| Project | **Capy Conquest** |
| Topik | **No. 3 Dungeon Hunter: Intelligent Enemy Dungeon** |
| Anggota | Farras (5054241038), Mumtaz (5054241031), Kayla (5054241028) |
| Mata kuliah | Game Cerdas, Teknik Informatika ITS |

> NRP Farras dan Kayla ditulis dengan awalan yang sama seperti NRP Mumtaz. Cek lagi sebelum dikumpulkan.

Durasi sekitar **13 menit** ditambah tanya jawab, tanpa slide. Yang ditampilkan hanya game dan Unity Editor. Naskah ini dipakai untuk **video demo** yang dikumpulkan di Classroom (demo Pertemuan 8 sudah selesai tanpa catatan revisi). Bagian bertanda **[opsional]** boleh dilewati jika waktu dibatasi.

### Rekaman voice over

- Satu file per bagian, nama file = kode bagian: `F1` `F2` `F3` (Farras), `M1` `M2` `M3` `M4` (Mumtaz), `K1` `K2` `K3` `K4` `K5` `K6` (Kayla). Total 13 file. Kartu judul tidak perlu suara.
- Format bebas (mp3, m4a, wav, voice note WA). Taruh di `ETS\CapyConquest\VO\`.
- Di bagian panjang (F3, M2, M3, M4, K2, K4, K5), beri **jeda sekitar 2 detik antar paragraf** supaya pergantian tampilan bisa disinkronkan.
- Urutan isi harus sama dengan naskah; kalimat boleh disesuaikan gaya bicara sendiri. Ruangan sepi, diam 1 detik di awal dan akhir file.

Urutan naskah mengikuti komponen penilaian:

| Komponen (bobot) | Bagian naskah |
|---|---|
| Gameplay dan kelengkapan (30%) | F1, M1, K2 (menang), K3 (kalah) |
| Implementasi, integrasi, pengujian AI (40%) | F3 (arsitektur), M2 (perception + memory), M3 (navigation + tactical), M4 (decision making), K1, K2, K4 (AI Test Lab) |
| Visual dan polishing (20%) | Terlihat sepanjang demo; disebut di F2 |
| Video demo dan penjelasan (10%) | Kartu judul, K5 (keterbatasan), K6 (kontribusi + perbaikan setelah demo) |

| Pembicara | Waktu | Isi |
|---|---|---|
| **Farras** | 00:00 - 03:00 | Kartu judul, konsep dan objective, referensi game, arsitektur AI |
| **Mumtaz** | 03:00 - 07:30 | Gameplay loop, perception + memory, navigation + tactical behavior, decision making |
| **Kayla** | 07:30 - 13:00 | Flocking, Guardian + menang, kalah, AI Test Lab, keterbatasan, kontribusi, penutup |

---

## 1. Persiapan

### H-1

- [ ] Main sekali dari awal sampai menang di mode NORMAL tanpa tombol darurat (sekitar 4 sampai 6 menit).
- [ ] Jalankan **AI TEST LAB** dari menu utama sekali sampai muncul `12 / 12 PASSED` (sekitar 1 menit).
- [ ] Coba exe di laptop presentasi: `C:\Users\Mumtaza\GameCerdas_CapyConquest\Build\CapyConquest\CapyConquest.exe` (atau hasil ekstrak `CapyConquest_Windows.zip`). Pastikan suara keluar.
- [ ] Buka project di Unity sekali supaya import selesai.
- [ ] Setiap orang membaca **Peta kode** (bagian 4) untuk bagiannya dan membuka filenya sendiri.

### 5 menit sebelum mulai

- [ ] Jalankan exe, biarkan di menu utama. Pilih **MODE: EASY** jika ingin demo aman.
- [ ] Buka Unity dengan scene `Assets/Scenes/CapyConquest.unity`. Siapkan tab script: `Perception.cs`, `Noise.cs`, `EnemyBase.cs`, `SkeletonAI.cs`, `NavGrid.cs`, `WizardAI.cs`, `BatAI.cs`, `GolemBossAI.cs`, `AITestLab.cs`.
- [ ] Pindah antara game dan Unity dengan `Alt + Tab`. `Alt + Enter` untuk mode jendela.
- [ ] Volume dinyalakan, notifikasi dimatikan.

### Tombol

| Tombol | Fungsi |
|---|---|
| `W A S D` / panah | Bergerak (tanpa suara) |
| Diam | Menyerang otomatis musuh terdekat (tebasan bersuara, radius 7,5 m) |
| `Space` / `Shift` | Dash, kebal sesaat (bersuara, radius 5 m) |
| `1` `2` `3` / klik | Pilih kartu skill |
| `V` / `Tab` | **AI Debug Mode (AI Vision)** |
| `Esc` / `P` | Pause (Resume, Restart, Main Menu, musik/SFX) |
| `F10` | Autopilot |

Tombol darurat (tidak tertulis di layar, berfungsi di exe maupun Unity):

| Tombol | Kapan dipakai |
|---|---|
| `F1` | God mode, supaya demo tidak berhenti di layar kalah. |
| `F2` | Kalahkan semua musuh yang sedang ada (Ruang 2-4 punya 3 gelombang, tekan lagi tiap gelombang). |
| `F3` | Naik level seketika, kartu skill muncul. |
| `F4` | Lompat ke ruangan berikutnya. Tekan beberapa kali untuk ke boss. |

### Rencana cadangan

| Masalah | Solusi |
|---|---|
| Exe tidak mau jalan | Unity: buka `MainMenu.unity`, tekan Play. Klik jendela Game jika tombol tidak merespons. |
| Kalah di tengah demo | **TRY AGAIN**, lalu `F1` dan `F4` ke ruangan yang dibahas. |
| Waktu habis | `F4` ke ruangan berikutnya atau ke boss. |
| Suara tidak keluar | Cek **MUSIC: ON** / **SFX: ON** di Pause dan volume laptop, lalu lanjutkan. |
| AI Test Lab terlalu lama | Bisa dijalankan dari menu editor **Capy Conquest > 4. Run AI Test Lab**, atau tunjukkan file hasil `ai_test_results.txt`. |

---

## 2. Naskah

### Kartu judul (00:00 - 00:08)

**Tampilan layar:** Teks di layar hitam: *Capy Conquest — ETS Game Cerdas — Topik 3: Dungeon Hunter (Intelligent Enemy Dungeon) — Farras 5054241038, Mumtaz 5054241031, Kayla 5054241028*. Lalu menu utama.

**Narasi:** tidak ada (atau Farras membacakan judul).

---

### Bagian Farras (00:08 - 03:00)

#### F1. Konsep dan objective (00:08 - 00:50)

**Tampilan layar:** Menu utama. Kamera bergoyang pelan memperlihatkan Capy berendam di onsen dan musuh-musuh di belakangnya.

**Narasi:**
"Assalamualaikum. Kami Farras, Mumtaz, dan Kayla, dengan project ETS **Capy Conquest**, topik nomor 3, **Dungeon Hunter**. Golem King mencuri artifact kami, **Golden Yuzu**. Pemain mengendalikan Capy, menjelajahi lima ruangan dungeon, melawan musuh, lalu menghadapi **Guardian**, yaitu Golem King. Kondisi menang: mengambil Golden Yuzu setelah Guardian kalah. Kondisi kalah: darah Capy habis. Fokus project ini adalah musuh yang benar-benar berpikir: mereka melihat, mendengar, mengingat, memilih jalur, dan mengambil keputusan taktis."

#### F2. Referensi game dan polishing (00:50 - 01:40)

**Tampilan layar:** Klik **HOW TO PLAY**, lalu kembali.

**Narasi:**
"Referensi utama kami adalah **Archero** dari Habby, game mobile yang sangat laku. Habby juga pembuat Capybara Go!, jadi temanya nyambung. Dari Archero kami ambil tiga hal: ruangan dikunci sampai musuh habis, Capy menyerang otomatis hanya saat diam, dan setiap naik level kita memilih satu dari tiga skill acak. Ada 17 skill. Dash dengan kebal sesaat kami ambil dari Hades, dan kristal XP yang tertarik ke pemain dari Vampire Survivors.

Semua aset kami buat sendiri: model dari bentuk dasar Unity, tekstur, ikon, suara, dan musik dibuat dengan kode, ditambah lighting, post-processing, efek partikel, angka damage, dan tanda bahaya merah di lantai sebelum musuh menyerang."

#### F3. Arsitektur AI (01:40 - 03:00)

**Tampilan layar:** Unity Editor.
1. Panel Project, folder `Assets/Scripts/AI`: `Perception`, `Pathfinding`, `BehaviorTree`, `Steering.cs`.
2. Buka `Scripts/Enemies/EnemyBase.cs`, tunjukkan fungsi `Update()`: `UpdatePerception()` lalu `Think()`.
3. Buka `Scripts/AI/Perception/Perception.cs`, tunjukkan enum `Awareness` dan komentar diagram di atas kelas.

**Narasi:**
"Arsitektur AI kami punya tiga lapis.

Lapis pertama **perception dan memory**, kelas `Perception`. Setiap musuh melihat dengan **vision cone**: jarak pandang, sudut pandang, dan garis pandang yang dicek dengan SphereCast, jadi Capy bisa bersembunyi di balik tembok. Musuh juga **mendengar**: tebasan pedang dan dash Capy mengeluarkan suara dengan radius tertentu. Lalu ada **memori**: posisi terakhir Capy diingat selama beberapa detik. Keadaannya empat: Unaware, Suspicious, Alert, dan Searching.

Lapis kedua **decision making**. Di kelas dasar `EnemyBase`, setiap frame persepsi diperbarui dulu, lalu fungsi `Think()` memutuskan aksi. Isinya berbeda per musuh: skeleton memakai finite state machine, wizard dan boss memakai behavior tree, slime memakai steering, kelelawar memakai flocking, dan Autopilot memakai utility AI.

Lapis ketiga **movement dan navigation**: steering behavior untuk gerak halus, dan A\* di grid ruangan untuk memutari obstacle.

Ditambah `RoomController` yang mengatur gelombang musuh dan membangun grid A\* saat ruangan aktif. Sekarang Mumtaz akan memperlihatkannya di game."

---

### Bagian Mumtaz (03:00 - 07:30)

#### M1. Gameplay loop (03:00 - 03:30)

**Tampilan layar:** Klik **PLAY**. Gerakkan Capy dengan WASD, tekan `Space` untuk dash. Masuk Ruang 1, diam sebentar agar Capy menebas, ambil kristal XP, pilih satu kartu skill.

**Narasi:**
"Kita mulai di Capy Camp yang aman. WASD bergerak, Space dash. Masuk ke ruangan, pintu tertutup dan musuh muncul. Saat diam Capy menebas otomatis, saat bergerak serangannya berhenti. Musuh menjatuhkan kristal XP, dan saat naik level kita memilih satu dari tiga skill. Setelah semua gelombang kalah, pintu utara terbuka. Itu gameplay loop-nya."

#### M2. Perception dan memory (03:30 - 05:00)

**Tampilan layar:** Ruang 2 (pakai `F4` jika perlu). Tekan `V`. Perlihatkan:
1. Kerucut pandang di depan skeleton, label `UNAWARE` dan `PATROL`.
2. Berjalan diam-diam di belakang skeleton tanpa ketahuan.
3. Berhenti agar Capy menebas: lingkaran suara kuning menyebar, skeleton di dekatnya memunculkan **?** dan berlabel `SUSPICIOUS  NOISE`.
4. Skeleton melihat Capy: **!** merah, label `ALERT`, dan garis merah ke teman di dekatnya (shared alert).
5. Bersembunyi di balik pilar: label berubah `SEARCHING ... mem 4.2s`, tanda X oranye di posisi terakhir Capy.

**Narasi:**
"Saya tekan V untuk **AI Debug Mode**. Kerucut di depan skeleton adalah jarak dan sudut pandangnya. Labelnya menulis UNAWARE dan PATROL, karena ia belum tahu ada Capy. Kalau saya berjalan di belakangnya, ia tidak melihat saya. Bergerak itu senyap.

Begitu saya berhenti dan menebas, muncul lingkaran kuning. Itu **suara**. Skeleton yang ada di dalam radiusnya memunculkan tanda tanya dan menjadi SUSPICIOUS. Ia tidak tahu posisi Capy yang sebenarnya, hanya posisi sumber suara, lalu pergi memeriksa ke sana. State FSM-nya INVESTIGATE.

Saat Capy masuk kerucut pandang dan tidak terhalang tembok, muncul tanda seru: ALERT. Perhatikan garis merah ini: skeleton yang melihat Capy memberi tahu teman-temannya dalam radius 9 meter. Itu **shared alert**, jadi temannya ikut tahu posisi Capy walaupun tidak melihatnya.

Sekarang saya bersembunyi di balik pilar. Labelnya menjadi SEARCHING dengan hitungan mundur memori. Tanda X oranye adalah **posisi terakhir** Capy yang diingat. Skeleton berjalan ke sana, melihat sekeliling, memeriksa titik di dekatnya, dan kalau memorinya habis, lima detik, muncul titik-titik dan ia kembali patroli."

#### M3. Navigation dan tactical behavior (05:00 - 06:15)

**Tampilan layar:** Masih di Ruang 2 dengan AI Vision. Berdiri di balik pilar supaya skeleton harus memutar: garis biru muda (jalur A\*) dan tanda X merah (sel terhalang). Lalu tunjukkan archer: garis laser merah saat membidik, dan archer mundur saat didekati. **[opsional]** Unity: `NavGrid.cs` fungsi `FindPath()`.

**Narasi:**
"Untuk navigasi, setiap ruangan dibagi grid sel 0,5 meter. Sel yang bertabrakan dengan obstacle ditandai X merah. Kalau tujuan skeleton tidak terlihat langsung, ia meminta jalur **A\***: 8 arah, heuristik octile, tidak boleh memotong sudut tembok, lalu jalurnya dihaluskan dengan string pulling. Itu garis biru muda ini. Label berubah menjadi A\* path.

Untuk **tactical behavior**, lihat skeleton pemanah. Ia memilih posisi tembak dengan memberi skor pada sel grid: jaraknya mendekati 7,5 meter, ada garis pandang ke Capy, dan tidak terlalu jauh berjalan. Kalau Capy bersembunyi, skornya dihitung dari posisi terakhir yang diingat, jadi ia mencari sudut yang bisa melihat ke sana. Ia hanya membidik kalau benar-benar melihat Capy, dan ada garis laser merah sebagai peringatan. Kalau Capy mendekat di bawah 3,5 meter, ia masuk state RETREAT untuk **menjaga jarak**."

#### M4. Decision making: behavior tree wizard (06:15 - 07:30)

**Tampilan layar:** Ruang 3. Biarkan label wizard berganti: PATROL, CAST SPELL, TELEPORT, SUMMON, SEARCH. Lalu di Unity buka `WizardAI.cs` fungsi `OnSpawned()`, lalu `CooldownGate.cs`.

**Narasi:**
"Wizard memakai **behavior tree** dengan framework dari Praktikum 6. Akarnya Selector yang mencoba cabang dari atas:
1. Sedang merapal? Tunggu.
2. Waspada dan Capy terlalu dekat? TELEPORT ke titik yang jaraknya pas dan bisa melihat Capy.
3. Waspada dan pengikutnya kurang? SUMMON dua slime.
4. Melihat Capy? CAST SPELL, kalau masih cooldown REPOSITION menjaga jarak.
5. Tidak melihat tapi masih ingat? SEARCH ke posisi terakhir.
6. Belum tahu apa-apa? PATROL.

Jadi kondisi di pohon ini langsung memakai hasil perception dan memory.

Ada temuan saat memakai framework modul: `CooldownDecorator` mengembalikan Running selama cooldown, sehingga Selector berhenti di cabang itu dan wizard diam. Kami membuat `CooldownGate` yang mengembalikan Failure supaya Selector lanjut ke cabang berikutnya. Kayla akan melanjutkan."

---

### Bagian Kayla (07:30 - 13:00)

#### K1. Kelelawar: flocking (07:30 - 08:15)

**Tampilan layar:** Ruang 4 dengan AI Vision. Tunjukkan garis ungu antar kelelawar.

**Narasi:**
"Kelelawar mata memakai **flocking** atau boids. Setiap kelelawar hanya melihat tetangga dalam radius 3,6 meter, garis ungu ini. Tiga aturannya: Separation agar tidak bertabrakan, Alignment agar searah, Cohesion agar tetap berkumpul. Kami tambahkan Target yang berputar mengelilingi Capy supaya kawanan mengepung, dan Bounds supaya tidak keluar ruangan. Kelelawar memakai ekolokasi, jadi selalu tahu posisi Capy. Sesekali satu kelelawar bergetar lalu menukik ke posisi Capy yang diprediksi, paling banyak dua sekaligus supaya adil."

#### K2. Guardian: Golem King dan kondisi menang (08:15 - 09:30)

**Tampilan layar:** Ruang 5. Intro sinematik, kartu judul GOLEM KING (Guardian of the Golden Yuzu). Lawan dengan AI Vision. Pancing charge ke tembok sampai `STUNNED!`. Lanjut sampai fase marah (pakai `F1` jika perlu). Kalahkan, ambil Golden Yuzu, tampilkan layar **VICTORY**.

**Narasi:**
"Ini Guardian-nya, Golem King. Ia tertidur menjaga Golden Yuzu dan bangun saat kita masuk. AI-nya **behavior tree** tujuh cabang: kalau sedang menyerang tunggu; kalau HP di bawah 50 persen masuk fase 2; kalau Capy dekat ground slam; di fase 2 hujan batu; kalau Capy jauh dan terlihat charge; kalau agak jauh lempar batu; selain itu mengejar. Setiap serangan ditandai merah di lantai.

Ada perilaku taktis untuk pemain: charge yang menabrak tembok membuatnya pusing 1,8 detik dan menerima damage 1,5 kali. Di fase 2 ia 30 persen lebih cepat dan hantamannya mengeluarkan shockwave yang harus ditembus dengan dash.

Setelah kalah ia menjatuhkan Golden Yuzu. Kita ambil, dan ini **kondisi menang**: layar Victory dengan waktu, rank, dan rekor."

#### K3. Kondisi kalah (09:30 - 09:50)

**Tampilan layar:** Dari layar Victory klik **PLAY AGAIN**. `F4` ke Ruang 2, matikan `F1`, biarkan Capy diam dikeroyok sampai HP habis. Layar **GAME OVER** dengan statistik, lalu **TRY AGAIN**.

**Narasi:**
"Dan ini **kondisi kalah**: kalau darah Capy habis, muncul layar Game Over dengan statistik, lalu kita bisa mencoba lagi."

#### K4. Pengujian AI: AI Test Lab dan Autopilot (09:50 - 11:40)

**Tampilan layar:** Kembali ke menu utama, klik **AI TEST LAB**. Biarkan 12 uji berjalan dan baca beberapa baris hasilnya. Tampilkan layar akhir `12 / 12 PASSED`. **[opsional]** Unity: `AITestLab.cs`, salah satu fungsi uji. Lalu `README.md` bagian hasil uji gameplay.

**Narasi:**
"Untuk **pengujian AI**, kami membuat **AI Test Lab**, yang bisa dibuka dari menu utama. Ini arena khusus yang menjalankan 12 skenario uji otomatis. AI yang diuji sama persis dengan AI di game, dan setiap uji punya kriteria lulus yang terukur.
- T1 vision cone: dari belakang tidak terlihat, dari depan terlihat.
- T2 garis pandang: Capy di balik balok tidak terlihat walaupun ada di dalam kerucut.
- T3 pendengaran: skeleton yang dekat mendengar dan memeriksa, yang 16 meter jauhnya tidak.
- T4 memori: skeleton pergi ke posisi terakhir Capy, mencari, lalu lupa tepat setelah 5 detik dan kembali patroli.
- T5 shared alert: teman yang menghadap ke arah lain ikut tahu posisi Capy.
- T6 A\*: jalur memutari tembok 13,3 meter dibanding garis lurus 5,5 meter, dihitung kurang dari 1 milidetik.
- T7 dan T8 archer: mundur saat didekati, dan pindah ke posisi yang punya garis pandang sebelum membidik.
- T9 wizard: behavior tree memilih teleport saat dikejar.
- T10 Guardian: fase 2 aktif di bawah 50 persen HP.
- T11 Autopilot: menghindari dua orb sihir tanpa terkena.
- T12 flocking: kawanan tetap renggang tapi berkumpul, 100 persen di dalam ruangan.
Hasilnya 12 dari 12 lulus, dan hasilnya juga disimpan ke file log.

Selain itu ada **Autopilot**, tombol F10, yaitu utility AI yang memainkan Capy: 16 arah gerak plus diam diberi skor dari bahaya dan tujuan. Autopilot kami pakai untuk uji keseimbangan seluruh game. Dari hasilnya kami menaikkan HP musuh per ruangan dan HP boss. Versi Autopilot yang dibuat mirip manusia, dengan reaksi 0,3 detik dan tanpa dash, menang dengan sisa HP 20 dari 100, jadi tantangan utamanya ada di boss."

#### K5. Keterbatasan project (11:40 - 12:15)

**Tampilan layar:** Gameplay di ruangan mana pun dengan AI Vision, atau README bagian keterbatasan.

**Narasi:**
"Keterbatasan project ini:
- Grid A\* dibangun sekali saat ruangan aktif, jadi obstacle yang bergerak tidak dihitung. Di game ini semua obstacle memang diam.
- Pendengaran memakai radius lurus, suara tidak teredam tembok.
- Kelelawar dan boss selalu tahu posisi Capy, karena desainnya ekolokasi dan Guardian. Persepsi penuh hanya ada di skeleton, archer, wizard, dan slime.
- Pencarian tetangga flocking O(n kuadrat), cukup untuk belasan kelelawar.
- Uji keseimbangan memakai Autopilot. Uji dengan banyak pemain manusia masih terbatas.
- Konten masih satu dungeon dengan lima ruangan dan satu boss."

#### K6. Kontribusi anggota, perbaikan setelah demo, dan penutup (12:15 - 13:00)

**Tampilan layar:** Menu utama, atau README bagian kontribusi.

**Narasi:**
"Kontribusi anggota. Farras mengerjakan konsep dan game design, level dan environment, player controller dan sistem serangan, 17 skill, UI, serta audio dan musik. Mumtaz mengerjakan AI musuh inti: perception dan memory, FSM dan A\* skeleton, perilaku taktis archer, behavior tree wizard, steering slime, dan AI Debug Mode. Kayla mengerjakan flocking kelelawar, behavior tree Golem King, Autopilot, AI Test Lab dan uji keseimbangan, pengaturan tingkat kesulitan, serta dokumentasi dan video demo.

[Pilih satu kalimat sesuai kenyataan:]
*(A) jika saat demo belum ada perception/memory/AI Test Lab:* "Saat demo Pertemuan 8 tidak ada catatan revisi dari dosen. Setelah demo kami tetap menyempurnakan game dengan menambahkan perception dan memory musuh, AI Test Lab untuk pengujian otomatis, dan memperbarui AI Debug Mode."
*(B) jika fitur-fitur itu sudah ikut didemokan:* "Saat demo Pertemuan 8 tidak ada catatan revisi dari dosen, jadi yang kami tampilkan di video ini adalah versi final yang sama dengan saat demo."

Kesimpulannya, Capy Conquest adalah dungeon hunter yang bisa dimainkan dari awal sampai menang atau kalah. Musuhnya punya perception dan memory, navigasi A\*, decision making dengan FSM dan behavior tree, perilaku taktis, flocking, dan utility AI. Semuanya bisa dilihat lewat AI Debug Mode dan diuji otomatis lewat AI Test Lab. Terima kasih. Wassalamualaikum."

---

## 3. Demo tambahan jika diminta dosen

| Permintaan | Cara |
|---|---|
| "Tunjukkan perception" | Ruang 2, `V`. Jalan di belakang skeleton (tidak ketahuan), lalu diam agar menebas (muncul `?`), lalu masuk kerucut (muncul `!`). |
| "Tunjukkan memory" | Saat skeleton `ALERT`, lari ke balik pilar. Label `SEARCHING ... mem`, tanda X oranye di posisi terakhir. Tunggu 5 detik sampai kembali `PATROL`. |
| "Tunjukkan A\*" | Ruang 2, `V`, berdiri di balik pilar: label `CHASE (A* path)` atau `SEARCH (A* to last seen)` dan garis biru muda. |
| "Ubah parameter" | Unity, tekan Play, pilih skeleton di Hierarchy saat Play Mode, ubah `detectRange`, `viewAngle`, atau `memoryDuration` di Inspector. Untuk slime `separationWeight`, untuk kelelawar `neighborRadius`. Perubahan di Play Mode kembali seperti semula setelah Stop. |
| "Jalankan pengujian" | Menu utama > **AI TEST LAB**, atau di Unity **Capy Conquest > 4. Run AI Test Lab**. |
| "Tunjukkan fase 2 boss" | `F4` sampai Ruang 5, `F1`, serang sampai HP di bawah 50%. |
| "Tunjukkan kalah" | Matikan `F1`, diam di tengah musuh. |

---

## 4. Peta kode

Semua di `Assets/Scripts`.

| Bagian | File | Yang ditunjukkan |
|---|---|---|
| Perception + memory | `AI/Perception/Perception.cs` | `Tick()` (penglihatan + lupa), `Sees()` (jarak, sudut, garis pandang), `Hear()`, `ReceiveAlert()`, `OnDamaged()` |
| Suara | `AI/Perception/Noise.cs` | `Emit()` memberi tahu musuh dalam radius; dipanggil dari `PlayerCombat` (tebasan) dan `PlayerController` (dash) |
| Integrasi | `Enemies/EnemyBase.cs` | `Update()`: `UpdatePerception()` lalu `Think()`; `ShareAlert()`; `DrawPerceptionDebug()` |
| Steering | `AI/Steering.cs` | `Seek`, `Flee`, `Arrive`, `Pursue`, `Wander`, `Separation`, `AvoidWalls` |
| Slime | `Enemies/SlimeAI.cs` | `ComputeSteering()`: Seek ke Capy atau posisi terakhir, Wander jika belum tahu |
| Skeleton FSM | `Enemies/SkeletonAI.cs` | `enum State` (7 state), `Think()`, `SearchBehaviour()`, `MoveTowards()` (lurus atau A\*) |
| A\* | `AI/Pathfinding/NavGrid.cs` | `Build()`, `Heuristic()`, `FindPath()`, `Smooth()`, `MinHeap` |
| Archer FSM | `Enemies/SkeletonArcherAI.cs` | `enum State`, `PickSpot()` (skor sel grid), `PickPatrolSpot()` |
| Behavior tree modul | `AI/BehaviorTree/` | `BTNode`, `SelectorNode`, `SequenceNode`, `ConditionNode`, `ActionNode`, `CooldownDecorator` |
| Node tambahan | `AI/BehaviorTree/CooldownGate.cs` | `CooldownGate`, `InverterNode` |
| Wizard BT | `Enemies/WizardAI.cs` | Susunan pohon di `OnSpawned()`, aksi `Search()`, `Patrol()`, `StartTeleport()` |
| Flocking | `Enemies/BatAI.cs` | `FindNeighbors()`, `Flocking()` |
| Guardian BT | `Enemies/GolemBossAI.cs` | `BuildTree()`, `StunRoutine()`, `EnrageRoutine()` |
| Utility AI | `Player/AutoPilot.cs` | `Update()` (skor 16 arah), `Danger()` |
| AI Debug Mode | `AI/AIDebugDraw.cs`, `UI/WorldUI.cs` | Garis debug di arena; label state, tanda `!` `?` di atas kepala |
| Pengujian AI | `Testing/AITestLab.cs` | 12 fungsi `Test...()`, masing-masing menyiapkan skenario dan memeriksa kriteria lulus |
| Ruangan | `Level/RoomController.cs` | `Activate()` (kunci pintu, bangun grid), `WaveRoutine()` |

---

## 5. Angka penting

| Hal | Nilai |
|---|---|
| Capy | HP 100, kecepatan 6,2, damage 12, serang tiap 0,6 detik, kritikal 5% (2x), cooldown dash 1,1 detik |
| Suara | Tebasan radius 7,5 m, dash radius 5 m, bergerak tanpa suara |
| Skeleton | Pandang 9 m / 120°, selalu sadar dalam 2,2 m, memori 5 detik, shared alert 9 m, jarak serang 1,9 m, damage 15 |
| Archer | Pandang 12 m / 140°, memori 6 detik, jarak ideal 7,5 m, mundur jika < 3,5 m, membidik 0,85 detik |
| Wizard | Pandang 11 m / 160°, memori 6 detik, jarak ideal 7 m, teleport jika < 3,8 m; cooldown cast 2,6 / teleport 4,5 / summon 13 detik |
| Slime | Merasakan 360° dalam 7 m, memori 3 detik; bobot Seek 1, Separation 1,6, Wander 0,35 |
| Kelelawar | Tetangga 3,6 m; bobot Separation 2,2, Alignment 1, Cohesion 0,9, Target 1,4, Bounds 3 |
| Golem | HP 3000; fase 2 di 50% HP; stun 1,8 detik dengan damage 1,5x; fase 2 30% lebih cepat |
| Grid A\* | Sel 0,5 m; ruangan 20 x 16 m = 1280 sel |
| AI Test Lab | 12 uji, 12 lulus; A\* memutari tembok 13,3 m vs 5,5 m, 221 sel diperiksa dalam 0,13 ms |
| Kesulitan | EASY 0,7x HP / 0,6x damage, NORMAL 1x, HARD 1,4x / 1,3x |

---

## 6. Bank pertanyaan dosen

Penjawab utama ditulis di kurung.

### Perception dan memory

| Pertanyaan | Jawaban |
|---|---|
| Bagaimana musuh melihat Capy? (Mumtaz) | Tiga syarat di `Perception.Sees()`: jarak ≤ jarak pandang, sudut antara arah hadap dan arah ke Capy ≤ setengah sudut pandang, dan SphereCast ke Capy tidak mengenai obstacle. Dalam 2,2 m Capy selalu ketahuan dari arah mana pun. |
| Kenapa ada jarak "selalu sadar"? (Mumtaz) | Supaya tidak aneh: musuh yang ditempel dari belakang tetap merasakan kehadiran Capy. Game stealth juga memakai zona dekat seperti ini. |
| Bagaimana pendengaran bekerja? (Mumtaz) | `Noise.Emit(posisi, radius)` dipanggil saat Capy menebas (7,5 m) dan dash (5 m). Musuh dalam radius mencatat posisi sumber suara dan menjadi Suspicious. Bergerak tidak bersuara, jadi pemain bisa mengendap. |
| Apa yang diingat musuh? (Mumtaz) | Posisi terakhir Capy (last known position), waktu rangsangan terakhir, dan jenis rangsangannya (SIGHT, NOISE, ALLY ALERT, HIT). Selama memori belum habis musuh mencari; setelah habis ia kembali Unaware. |
| Apa beda Suspicious dan Searching? (Mumtaz) | Suspicious: hanya mendengar suara, belum pernah melihat, jalan lebih pelan (INVESTIGATE). Searching: tahu Capy pernah di sana karena melihat, diberi tahu teman, atau terkena serangan, jadi mengejar lebih cepat (SEARCH). |
| Bagaimana shared alert bekerja? (Mumtaz) | Saat musuh pertama kali melihat Capy, ia memberi tahu teman dalam 9 m di ruangan yang sama. Teman mendapat posisi Capy dan menjadi Searching tanpa melihat sendiri. Penerima tidak meneruskan lagi, supaya tidak berantai ke seluruh ruangan. |
| Kenapa musuh yang terkena serangan langsung waspada? (Mumtaz) | Terkena serangan adalah rangsangan juga: musuh tahu arah datangnya serangan, jadi posisi Capy saat itu dicatat ke memori. |
| Kenapa kelelawar dan boss tidak memakai perception? (Kayla) | Desain: kelelawar memakai ekolokasi, boss adalah Guardian yang bangun saat pemain masuk. Ini kami tulis sebagai keterbatasan. |

### Navigation (A\*)

| Pertanyaan | Jawaban |
|---|---|
| Kenapa A\* buatan sendiri, bukan NavMesh? (Mumtaz) | Supaya prosesnya terlihat dan bisa dijelaskan: grid, open list, heuristik, dan jalur ditampilkan di AI Debug Mode. NavMesh adalah kotak hitam. |
| Heuristik apa dan kenapa? (Mumtaz) | Octile: dx + dy + (√2 - 2) x min(dx, dy). Cocok untuk 8 arah dengan biaya diagonal √2, dan admissible sehingga jalurnya optimal. |
| Kenapa bukan Manhattan atau Euclidean? (Mumtaz) | Manhattan melebihi biaya sebenarnya jika diagonal diizinkan, jadi tidak admissible. Euclidean admissible tapi lebih kecil dari biaya sebenarnya, jadi lebih banyak node diperiksa. |
| Kenapa diagonal tidak boleh memotong sudut? (Mumtaz) | Kalau salah satu sel samping terhalang, agen akan menembus sudut tembok. |
| Apa itu string pulling? (Mumtaz) | Dari setiap titik, lompat ke titik terjauh yang masih bisa dicapai lurus. Jalur kotak-kotak menjadi beberapa garis lurus. |
| Seberapa cepat A\*-nya? (Mumtaz) | Di uji T6: 221 sel diperiksa dalam 0,13 ms. Open list memakai binary heap, O(log n) per pengambilan. |
| Kenapa jalur dihitung ulang tiap 0,4 detik? (Mumtaz) | Target bergerak. Tiap frame boros, tidak pernah dihitung ulang membuat jalur basi. |

### Decision making dan tactical behavior

| Pertanyaan | Jawaban |
|---|---|
| State FSM skeleton dan syarat transisinya? (Mumtaz) | Patrol → Investigate (dengar suara) atau Chase (lihat Capy). Chase → WindUp jika < 1,9 m. WindUp (ancang-ancang 0,55 s) → Attack (menerjang 0,2 s) → Recover (0,6 s) → Chase jika masih melihat, Search jika tidak. Chase → Search saat Capy hilang dari pandangan. Search/Investigate → Patrol saat memori habis. |
| Beda FSM dan BT? (Mumtaz) | FSM: satu state aktif, transisi ditulis eksplisit. BT: dievaluasi dari akar setiap tick, prioritas dari urutan cabang, menambah perilaku cukup menyisipkan cabang. |
| Beda Selector dan Sequence? (Mumtaz) | Selector seperti OR: berhenti di anak pertama yang Success atau Running. Sequence seperti AND: berhenti jika ada anak yang Failure. |
| Kenapa membuat CooldownGate? (Mumtaz) | `CooldownDecorator` modul mengembalikan Running saat cooldown, sehingga Selector berhenti di cabang itu. `CooldownGate` mengembalikan Failure, jadi cabang lain tetap dicoba. Kelas modul tidak diubah. |
| Apa tactical behavior-nya? (Mumtaz) | Archer memilih posisi tembak dengan skor (jarak ideal + garis pandang + jarak jalan) dan mundur saat didekati. Wizard teleport ke titik yang jaraknya pas dan bisa melihat Capy. Skeleton memberi tahu teman (shared alert) dan mencari di posisi terakhir. Kelelawar mengepung. Golem bisa dipancing ke tembok. |
| Bagaimana fase 2 Guardian dibuat? (Kayla) | Satu cabang Enrage dengan kondisi HP ≤ 50% dan belum marah, prioritas tinggi. Setelah itu `enraged` membuka cabang Rock Rain dan memperkuat serangan lain. Pohonnya tetap satu. |
| Apa itu utility AI di Autopilot? (Kayla) | Setiap pilihan (16 arah + diam) diberi skor: dikurangi bahaya (musuh, proyektil, area merah, shockwave, tembok), ditambah tujuan. Pilihan dengan skor tertinggi dijalankan. |

### Flocking dan steering

| Pertanyaan | Jawaban |
|---|---|
| Tiga aturan boids? (Kayla) | Separation (menjauh dari yang terlalu dekat), Alignment (menyamakan arah), Cohesion (menuju titik tengah tetangga). |
| Kenapa ada radius tetangga? (Kayla) | Boids bersifat lokal; perilaku kawanan muncul dari aturan lokal tanpa pemimpin. |
| Apa itu steering behavior? (Mumtaz) | Gerak dari penjumlahan gaya sederhana: Seek, Flee, Arrive, Wander, Separation. Slime menjumlahkan Seek, Separation, dan Wander dengan bobot. |

### Pengujian

| Pertanyaan | Jawaban |
|---|---|
| Bagaimana AI diuji? (Kayla) | Dua cara. AI Test Lab: 12 skenario otomatis di arena khusus dengan kriteria lulus terukur (hasil 12/12). Autopilot: memainkan seluruh game dan mencatat lama tiap ruangan dan damage untuk keseimbangan. |
| Apakah AI di Test Lab sama dengan di game? (Kayla) | Sama. Lab hanya memunculkan musuh dan Capy di posisi tertentu; kelas AI-nya sama. Satu-satunya bantuan adalah `TestHold` yang menahan musuh diam di awal beberapa uji supaya arah hadapnya terkendali. |
| Pernah ada uji yang gagal? (Kayla) | Pernah. Uji wizard awalnya gagal karena skenarionya: wizard memilih REPOSITION menjauh sebelum cooldown teleport siap. Skenario diperbaiki dengan membuat Capy terus mengejar. Uji kelelawar awalnya gagal karena ambang jarak terdekat terlalu ketat; kriterianya diganti menjadi persentase waktu berdesakan. |
| Bagaimana keseimbangan diuji? (Kayla) | Skrip `CapyAutoTest.cs` menjalankan Autopilot dan mencatat durasi ruangan, damage, level, dan skill. HP dan damage musuh disesuaikan dari hasilnya. Angkanya ada di README. |

### Desain, implementasi, dan lain-lain

| Pertanyaan | Jawaban |
|---|---|
| Kenapa memilih topik Dungeon Hunter? (Farras) | Cocok dengan konsep Archero: ruangan dungeon, artifact (Golden Yuzu), Guardian (Golem King), dan musuh melee, ranged, serta caster. |
| Kenapa memakai Rigidbody? (Farras) | Tabrakan dengan tembok dan knockback ditangani fisika. AI hanya menentukan `desiredVelocity`. |
| Asetnya dari mana? (Farras) | Model dari primitif Unity, tekstur dan ikon digambar dengan kode, suara dan musik disintesis dengan kode. Hanya dua font Google Fonts (lisensi OFL). |
| Apa kelemahan project? (Farras) | Lihat bagian K5. |
| Pengembangan selanjutnya? (Kayla) | Suara teredam tembok, ruangan prosedural, lebih banyak boss, flow field untuk kawanan, build Android. |
| Siapa mengerjakan apa? (semua) | Jawab sesuai pembagian kerja yang sebenarnya. |
| Apakah memakai bantuan AI generatif? (semua) | Jawab jujur sesuai kenyataan dan aturan mata kuliah. Jika memakai, sebutkan untuk bagian apa, lalu buktikan pemahaman dengan menjelaskan kode langsung memakai Peta kode di bagian 4. |

Tiga kode yang paling mungkin diminta dibuka:
1. `Perception.cs` `Sees()`: tiga syarat penglihatan.
2. `NavGrid.cs` `FindPath()`: `heap.Push(n, cost + Heuristic(...))`, yaitu f = g + h.
3. `WizardAI.cs` `OnSpawned()`: susunan `SelectorNode` dan `SequenceNode` dengan kondisi perception.
