# Panduan Presentasi ETS: Capy Conquest

Durasi sekitar **10 menit**, tanpa slide. Yang ditampilkan hanya game (jalankan `CapyConquest.exe` atau tekan Play di Unity) dan Unity Editor saat membahas kode.

Pembagian: **Farras** membuka (konsep, referensi, tur project), **Mumtaz** demo gameplay dan AI musuh, **Kayla** flocking, boss, Autopilot, dan penutup.

Setiap bagian punya **Narasi** (dibacakan sambil main) dan **Penjelasan teknis** (dibacakan sambil membuka kode di Unity/VS Code). Penjelasan teknis menambah sekitar 20 sampai 40 detik per bagian. Kalau waktu mepet, bacakan dua atau tiga kalimat pertamanya saja. Semua angka di bagian teknis diambil dari nilai default di kode.

## Persiapan sebelum mulai

- [ ] `CapyConquest_Windows.zip` lama dibuat sebelum model baru dan serangan gaya HoloCure. Buat build baru dulu lewat menu **Capy Conquest → 3. Build Windows Player** di Unity, lalu zip ulang.
- [ ] Jalankan Autopilot (`F10`) sampai menang sekali dan catat waktunya. Angka uji di README masih dari versi lama.
- [ ] Ekstrak `CapyConquest_Windows.zip`, jalankan `CapyConquest.exe` sekali untuk memastikan suara keluar. Game terbuka layar penuh; `Alt + Enter` untuk mode jendela.
- [ ] Buka juga project di Unity (untuk bagian kode), scene `Assets/Scenes/CapyConquest.unity`.
- [ ] Hafalkan tombol darurat. Tombol ini tidak tertulis di layar game:

| Tombol | Kapan dipakai |
|---|---|
| `F1` | God mode. Pakai jika pemain kewalahan supaya demo tidak berhenti di layar kalah. |
| `F2` | Kalahkan semua musuh di ruangan, jika waktu presentasi mepet. |
| `F3` | Naik level seketika, untuk memperlihatkan kartu skill kapan saja. |
| `F4` | Lompat ke ruangan berikutnya. Tekan beberapa kali untuk langsung ke boss. |
| `F10` | Autopilot. AI yang memainkan Capy, bisa dipakai saat menjelaskan sambil game tetap berjalan. |

Saran: pilih **MODE: EASY** di menu utama untuk demo, atau nyalakan `F1` sejak awal supaya fokus pada penjelasan AI. Matikan `F1` saat melawan boss jika ingin memperlihatkan layar menang yang "asli".

---

## Bagian 1: Farras (00:00 - 02:30)

### 1.1 Pembukaan (00:00 - 00:40)

**Tampilan layar:** Menu utama game. Kamera bergoyang pelan memperlihatkan Capy berendam di onsen dan semua musuh di belakangnya.

**Narasi:**
"Assalamualaikum. Kami Farras, Mumtaz, dan Kayla, mempresentasikan game ETS kami, **Capy Conquest**. Ceritanya sederhana: Golem King mencuri Golden Yuzu dari pemandian air panas milik Capy. Capy harus menaklukkan lima ruangan dungeon untuk merebutnya kembali. Yang di belakang itu adalah musuh-musuhnya: slime, skeleton, wizard, kelelawar mata, dan Golem King. Desain karakternya kami ambil dari gambar konsep kelompok."

### 1.2 Referensi game komersial (00:40 - 01:30)

**Tampilan layar:** Klik **HOW TO PLAY**.

**Narasi:**
"Kami memakai game mobile **Archero** dari Habby sebagai referensi utama. Archero sangat laku, dan Habby juga pembuat Capybara Go!, game capybara yang sedang populer. Dari Archero kami ambil dua hal. Pertama, ruangan demi ruangan: pintu terkunci sampai semua musuh kalah. Kedua, setiap naik level kita memilih satu dari tiga skill acak, sehingga tiap permainan berbeda. Untuk serangan kami memakai gaya **HoloCure**: Capy menyerang otomatis terus-menerus selama ada musuh dalam jangkauan, juga sambil berlari, dan arah tebasannya dibidik dengan mouse. Jadi pemain bisa menghindar ke satu arah sambil menyerang ke arah lain. Kami juga menambahkan dash yang membuat kebal sesaat seperti di Hades, dan kristal XP yang tertarik ke pemain seperti di Vampire Survivors.

Di kolom kanan terlihat bagian terpenting untuk mata kuliah ini: setiap musuh memakai teknik AI yang berbeda. Slime memakai steering, skeleton memakai finite state machine dan A*, wizard dan boss memakai behavior tree, kelelawar memakai flocking."

### 1.3 Tur project di Unity (01:30 - 02:30)

**Tampilan layar:** Unity Editor. Tunjukkan panel Project: folder `Assets/Scripts` (AI, Enemies, Player, Level, UI). Lalu Hierarchy scene `CapyConquest`: `Level` berisi `Room0_CapyCamp` sampai `Room5`, `Player`, `GameManager`, `Main Camera`. Klik `Room2`, tunjukkan komponen `RoomController` (daftar Waves dan pengali HP).

**Narasi:**
"Ini project-nya di Unity 6 dengan URP. Model karakternya kami buat sendiri di Blender lalu diimpor sebagai FBX, sedangkan tekstur, ikon, suara, dan musiknya dibuat dengan kode, jadi tidak ada aset pihak ketiga. Level terdiri dari kemah dan lima ruangan. Setiap ruangan punya `RoomController` yang mengatur gelombang musuh. Contohnya Ruang 2 punya tiga gelombang, dan HP musuhnya 1,6 kali lipat supaya kesulitan naik bertahap. Semua musuh turunan dari `EnemyBase` yang mengurus darah, knockback, dan efek. Tiap jenis musuh hanya mengisi fungsi `Think()` dengan teknik AI-nya masing-masing. Sekarang Mumtaz akan memperlihatkan gameplay-nya."

**Penjelasan teknis:** Buka `Scripts/Enemies/EnemyBase.cs` bagian `Update()` dan `FixedUpdate()`.

"Alurnya per frame begini. `Update()` di `EnemyBase` memanggil `Think(dt)` milik subclass, lalu memeriksa damage sentuh. `Think()` tidak menggerakkan musuh secara langsung. Ia hanya mengisi `desiredVelocity`. Lalu di `FixedUpdate()`, `desiredVelocity` ditambah knockback dan dipasang ke `Rigidbody`, jadi fisika dan tabrakan tetap ditangani Unity. Setiap musuh juga wajib mengisi `AITechnique` dan `AIState`. Dua properti ini yang tampil sebagai label di atas kepala saat AI Vision aktif, dan `DrawAIDebug()` menggambar garis-garisnya. HP musuh di tiap ruangan dikalikan `healthMultiplier` milik `RoomController` dan pengali tingkat kesulitan dari `GameSettings`. Model FBX karakter diatur oleh `CapyModelImport`, sebuah `AssetPostprocessor`, lalu `CapyArt.ImportedModel()` menyusun bagian tubuhnya dengan nama yang sama seperti versi lama, misalnya `LegL` dan `SwordPivot`, sehingga script animasi tidak perlu diubah."

---

## Bagian 2: Mumtaz (02:30 - 06:00)

### 2.1 Kontrol di Capy Camp (02:30 - 03:00)

**Tampilan layar:** Dari menu klik **PLAY**. Di Capy Camp, gerakkan Capy dengan WASD, tekan `Space` untuk dash.

**Narasi:**
"Kita mulai di Capy Camp yang aman. WASD untuk bergerak, mouse untuk membidik arah serangan, Space untuk dash. Di kiri atas ada darah dan XP, di kanan atas waktu dan jumlah musuh yang dikalahkan. Panah hijau menunjuk ke pintu utara."

**Penjelasan teknis:** Buka `Scripts/Core/CapyInput.cs` fungsi `Aim()`, lalu `Scripts/Player/PlayerCombat.cs` fungsi `Update()`.

"Bidikan mouse dihitung di `CapyInput.Aim()`. Dari kamera kami tembakkan ray melewati posisi kursor, lalu ray itu dipotongkan dengan bidang datar setinggi Capy. Titik potongnya dikurangi posisi Capy, itulah arah serangan. Kalau pemain memakai gamepad, arahnya dari stik kanan. Perangkat yang terakhir digerakkan yang dipakai. Di `PlayerCombat`, setiap frame dicari musuh terdekat dalam radius 20 meter. Kalau ada, Capy menyerang setiap `AttackInterval`, 0,6 detik di awal. Saat berlari intervalnya dibagi 0,7, jadi sekitar 30 persen lebih lambat. Satu serangan menjalankan coroutine `Volley`, yang memanggil `FirePattern` untuk menembakkan gelombang tebasan sebagai `Projectile`."

### 2.2 Slime dan steering (03:00 - 04:00)

**Tampilan layar:** Masuk Ruang 1. Begitu slime muncul, tekan `V` untuk AI Vision. Arahkan mouse ke slime agar tebasan Capy mengenai mereka.

**Narasi:**
"Begitu masuk, pintu di belakang tertutup dan slime muncul dari portal ungu. Saya tekan V untuk AI Vision. Di atas setiap slime tertulis tekniknya, STEERING. Garis hijau adalah gaya **Seek** menuju Capy, garis oranye **Separation** supaya slime tidak bertumpuk, dan garis biru **Wander** agar geraknya tidak kaku. Setiap kali akan melompat, ketiga gaya ini dijumlahkan dengan bobot untuk menentukan arah lompatan. Slime besar membelah jadi dua saat kalah. Perhatikan juga: Capy menebas otomatis sambil saya berlari, dan arah tebasannya mengikuti kursor mouse."

**Penjelasan teknis:** Buka `Scripts/AI/Steering.cs`, lalu `Scripts/Enemies/SlimeAI.cs` fungsi `ComputeSteering()`.

"Fungsi steering-nya ada di `Steering.cs`, mengikuti materi Praktikum 3. Gerak slime sendiri punya empat fase: Idle, Squash, Hop, dan Land. Arah lompatan dihitung sekali, di akhir fase Squash, oleh `ComputeSteering()`. Seek memberi vektor satuan ke Capy dengan bobot 1. Separation menjumlahkan dorongan menjauh dari slime lain dalam radius 1,3 meter. Semakin dekat, semakin kuat, dengan rumus satu dikurangi jarak dibagi radius, dan bobotnya 1,6. Wander mengambil titik pada lingkaran di depan slime yang sudutnya digeser acak sedikit demi sedikit, dengan bobot 0,35. Ketiganya dijumlah, dinormalisasi, lalu dikali kecepatan menjadi kecepatan lompatan. Selama di udara slime tidak melukai, supaya adil. Saat slime besar mati, `OnDeath()` memunculkan dua slime kecil yang langsung melompat ke samping."

### 2.3 Skeleton: FSM dan A* (04:00 - 05:00)

**Tampilan layar:** Ruang 2 dengan AI Vision tetap aktif. Arahkan perhatian ke label skeleton dan garis biru muda di sekitar pilar.

**Narasi:**
"Skeleton memakai **finite state machine**. Lihat labelnya berganti: PATROL, lalu CHASE saat melihat Capy, lalu WINDUP dengan tanda merah di lantai, ATTACK menerjang, dan RECOVER. Saat Capy tidak terlihat langsung karena terhalang pilar, labelnya menjadi CHASE (A* path) dan muncul garis biru muda. Itu jalur **A\*** dari grid ruangan. Tanda X merah adalah sel yang terhalang. Skeleton pemanah juga memakai FSM. Sebelum menembak ia membidik dengan garis laser merah, jadi pemain punya waktu menghindar. Setelah ruangan bersih muncul peti harta yang memberi satu skill gratis."

**Penjelasan teknis:** Buka `Scripts/Enemies/SkeletonAI.cs` fungsi `Think()` dan `MoveTowards()`, lalu `Scripts/AI/Pathfinding/NavGrid.cs` fungsi `FindPath()`.

"State skeleton disimpan sebagai `enum`. `Think()` berisi `switch` per state, dan semua perpindahan lewat `ChangeState()`, yang juga menjalankan aksi masuk state, misalnya memunculkan tanda merah saat WINDUP. Transisinya: dari PATROL ke CHASE kalau Capy dalam 9 meter, kalau skeleton terkena serangan, atau setelah 2,5 detik. Dari CHASE ke WINDUP kalau jarak di bawah 1,9 meter dan Capy terlihat. WINDUP berlangsung 0,55 detik, dan arah terjangan dikunci setelah 60 persen waktunya, jadi pemain masih sempat menghindar. ATTACK menerjang 0,2 detik, lalu RECOVER 0,6 detik, kembali ke CHASE.

Di `MoveTowards()`, kalau garis pandang ke Capy bebas, skeleton cukup Seek lurus. Kalau terhalang, ia meminta jalur ke `NavGrid` setiap 0,4 detik dan mengikuti titiknya satu per satu. `NavGrid` dibangun sekali per ruangan dengan `Physics.CheckBox` di setiap sel terhadap layer Obstacle, dengan ukuran kotak diperbesar sesuai radius agen. A*-nya 8 arah dengan heuristik octile, biaya diagonal akar dua, diagonal tidak boleh memotong sudut tembok, dan open list memakai min-heap. Jalur hasil A* lalu dihaluskan dengan string pulling: dari setiap titik kami lompat ke titik terjauh yang masih bisa dicapai lurus. Skeleton pemanah memakai FSM yang sama polanya. Posisi tembaknya dipilih dengan memberi skor pada sel grid, yaitu jarak ideal 7,5 meter dan garis pandang ke Capy, lalu didatangi lewat A*."

### 2.4 Wizard: Behavior Tree (05:00 - 06:00)

**Tampilan layar:** Ruang 3. Biarkan label wizard terlihat bergantian. Lalu di Unity buka `Scripts/Enemies/WizardAI.cs` bagian `OnSpawned()` yang berisi susunan pohon.

**Narasi:**
"Wizard memakai **behavior tree** dengan framework dari Praktikum 6. Akarnya Selector yang mencoba cabang dari atas. Kalau sedang merapal, ia menunggu. Kalau Capy terlalu dekat, ia TELEPORT menjauh. Kalau pengikutnya kurang, ia SUMMON slime. Kalau Capy terlihat, ia CAST SPELL. Selain itu ia REPOSITION menjaga jarak. Ada satu temuan: `CooldownDecorator` dari modul mengembalikan Running selama cooldown, sehingga Selector berhenti di cabang itu dan cabang lain tidak pernah dicoba. Karena itu kami membuat `CooldownGate` yang mengembalikan Failure, sehingga Selector lanjut ke cabang berikutnya. Kayla akan melanjutkan ke kelelawar dan boss."

**Penjelasan teknis:** Tetap di `WizardAI.cs`, tunjukkan `OnSpawned()`, lalu `Scripts/AI/BehaviorTree/CooldownGate.cs`.

"Pohonnya dibangun sekali di `OnSpawned()` dan di-`Tick()` setiap frame dari `Think()`. Aksi yang butuh waktu, seperti cast dan teleport, dijalankan sebagai coroutine yang menyalakan flag `busy`. Cabang pertama memeriksa flag ini dan mengembalikan Running, jadi selama aksi berjalan pohon tidak memilih aksi lain. Setiap aksi dibungkus `CooldownGate` dengan cooldown sendiri: cast 2,6 detik, teleport 4,5 detik, summon 13 detik dengan maksimal dua slime. Tujuan teleport dipilih dengan `NavGrid.BestPoint()`: 30 sel acak diberi skor berdasarkan seberapa dekat jaraknya ke sekitar 8 meter dari Capy, plus bonus kalau dari sel itu Capy terlihat. Cabang terakhir, Reposition, memakai steering: gaya radial untuk menjaga jarak 7 meter, strafe ke samping yang arahnya diacak setiap 1,5 sampai 3 detik, `AvoidWalls` dengan tiga raycast, dan Separation."

---

## Bagian 3: Kayla (06:00 - 10:00)

### 3.1 Kelelawar: Flocking (06:00 - 07:00)

**Tampilan layar:** Ruang 4 dengan AI Vision. Tunjukkan garis ungu antar kelelawar.

**Narasi:**
"Kelelawar mata memakai **flocking** atau boids. Setiap kelelawar hanya melihat tetangga dalam radius tertentu, ditunjukkan garis ungu ini. Ada tiga aturan: Separation agar tidak bertabrakan, Alignment agar searah dengan kawanan, dan Cohesion agar tetap berkumpul. Kami tambahkan target yang berputar mengelilingi Capy, jadi kawanan seolah mengepung. Sesekali satu kelelawar bergetar lalu menukik. Tukikannya bisa dihindari dengan dash. Setelah ruangan ini muncul onsen yang memulihkan darah penuh."

**Penjelasan teknis:** Buka `Scripts/Enemies/BatAI.cs` fungsi `FindNeighbors()` dan `Flocking()`.

"Semua kelelawar terdaftar di satu list statis. Setiap frame, `FindNeighbors()` mengambil kelelawar lain di ruangan yang sama dalam radius 3,6 meter. Di `Flocking()` setiap aturan dihitung sebagai steering force ala Reynolds, yaitu kecepatan yang diinginkan dikurangi kecepatan sekarang. Separation hanya dari tetangga dalam 1,4 meter, Alignment dari rata-rata kecepatan tetangga, dan Cohesion adalah Seek ke titik tengah tetangga. Gaya Target memakai Arrive ke sebuah titik yang berputar mengelilingi Capy dengan radius 3,8 meter. Gaya Bounds mendorong kembali kelelawar yang keluar batas ruangan. Bobotnya: Separation 2,2, Alignment 1, Cohesion 0,9, Target 1,4, Bounds 3. Totalnya dibatasi `maxForce`, lalu kecepatan dibatasi 5,5. Tukikan memakai FSM kecil: Flock, Telegraph 0,5 detik, Swoop, lalu Recover. Saat Swoop, kelelawar membidik posisi Capy seperempat detik ke depan berdasarkan kecepatannya. Paling banyak dua kelelawar menukik bersamaan, dan kalau dipukul saat Telegraph, tukikannya batal."

### 3.2 Golem King: Behavior Tree dua fase (07:00 - 08:30)

**Tampilan layar:** Masuk Ruang 5. Intro sinematik, kartu judul GOLEM KING. Lawan boss sampai fase marah.

**Narasi:**
"Ini boss-nya, Golem King. Saat kita masuk ada intro sinematik dan musik berganti. Golem juga memakai **behavior tree**, tapi lebih besar. Kalau Capy dekat ia menghantam tanah. Kalau jauh dan terlihat ia charge. Kalau agak jauh ia melempar batu yang titik jatuhnya ditandai lingkaran merah. Charge yang menabrak tembok membuatnya pusing dan menerima damage satu setengah kali, jadi pemain bisa memancingnya ke dinding. Saat HP-nya di bawah 50 persen, cabang Enrage aktif: ia lebih cepat, hantamannya menimbulkan shockwave yang harus ditembus dengan dash, dan muncul hujan batu. Setelah kalah ia menjatuhkan Golden Yuzu. Kita ambil, dan muncul layar kemenangan dengan waktu dan rank."

**Penjelasan teknis:** Buka `Scripts/Enemies/GolemBossAI.cs` fungsi `BuildTree()`, lalu `ChargeRoutine()`.

"Pohon Golem baru dibangun setelah intro selesai, di akhir `WakeUp()`. Selector-nya punya tujuh cabang, dan urutannya adalah prioritasnya. Pertama tunggu kalau sedang sibuk. Lalu Enrage kalau HP di bawah atau sama dengan 50 persen dan belum marah. Lalu Ground Slam kalau Capy dalam 4,2 meter. Lalu Rock Rain, hanya di fase 2. Lalu Charge kalau Capy lebih dari 5,5 meter dan terlihat. Lalu Rock Throw kalau lebih dari 4 meter. Terakhir Chase. Fase 2 tidak memakai pohon baru. Flag `enraged` membuka cabang Rock Rain, mengalikan kecepatan 1,3, menambah batu lemparan dari 3 menjadi 5, dan membuat Ground Slam memunculkan shockwave. Untuk Charge, panjang lintasannya diukur dulu dengan `SphereCast` ke tembok, dan hasilnya ditampilkan sebagai tanda persegi merah. Kalau saat berlari SphereCast mengenai tembok, Golem masuk `StunRoutine`: 1,8 detik pusing dan damage yang diterima dikali 1,5. Batu lemparan pertama dibidik ke posisi Capy yang diprediksi dari kecepatannya."

### 3.3 Autopilot: Utility AI (08:30 - 09:30)

**Tampilan layar:** Tekan `Esc`, pilih **RESTART** (atau pakai game yang masih berjalan di ruangan mana pun). Tekan `F10`, lalu `V`.

**Narasi:**
"Satu fitur tambahan: Autopilot dengan tombol F10. Di sini AI yang memainkan Capy, memakai **utility AI** atau context steering. Setiap frame ada 16 arah gerak plus pilihan diam yang diberi skor. Skornya berkurang oleh bahaya, yaitu musuh dekat, proyektil yang mendekat, area merah, dan shockwave, dan bertambah oleh tujuan seperti pintu, peti, atau Golden Yuzu. Garis hijau adalah arah yang aman, merah yang berbahaya, dan garis paling tebal adalah pilihannya. Fitur ini juga kami pakai untuk menguji keseimbangan game secara otomatis. Dari hasil uji itu kami menaikkan HP musuh per ruangan serta HP boss. Kami juga menghitung bahwa skill serangan yang saling berlipat membuat damage bisa mencapai sekitar 125 kali lipat. Karena itu bonus damage dan kecepatan serang sekarang dijumlah, gelombang tambahan hanya setengah damage, dan serangan lebih lambat saat berlari."

**Penjelasan teknis:** Buka `Scripts/Player/AutoPilot.cs` fungsi `Update()` dan `Danger()`, lalu `Scripts/Upgrades/UpgradeLibrary.cs`.

"Autopilot tidak menyentuh kontrol Capy secara langsung. Ia mengisi `CapyInput.MoveOverride`, seolah-olah menekan WASD. Setiap frame ada 16 arah. Untuk tiap arah kami ambil titik 1,6 meter di depan, lalu skornya dikurangi nilai `Danger()` di titik itu. `Danger()` menjumlahkan beberapa sumber bahaya. Musuh dalam radius aman, 5,5 meter untuk boss dan sekitar 2,5 meter untuk musuh biasa. Proyektil, dimodelkan sebagai segmen garis lintasannya 0,7 detik ke depan. Area telegraph merah. Cincin shockwave yang diprediksi seperempat detik ke depan. Skor juga dikurangi kalau ada tembok, diperiksa dengan `SphereCast`. Lalu ditambah tarikan ke tujuan, atau bonus kecil untuk menjaga jarak serang sekitar 5 meter, 7 meter kalau lawannya boss. Pilihan diam juga diberi skor. Kalau bahaya di posisi sekarang lebih dari 3,5 dan dash siap, Capy dash. Di ruangan yang sudah bersih, jalan ke pintu dicari dengan A* dari `NavGrid` yang sama dengan skeleton. Ada juga mode uji `HumanLike` yang hanya mengambil keputusan setiap 0,3 detik dan tanpa dash, untuk meniru pemain manusia.

Untuk balancing, di `PlayerStats` ada nilai dasar damage 12 dan interval serang 0,6 detik. Sharp Sword sekarang menambah 25 persen dari nilai dasar, bukan dari damage saat ini. Jadi lima level menghasilkan 12 ditambah 5 kali 3, yaitu 27, sekitar 2,25 kali, bukan 3 kali lipat. Chill Vibes menghitung interval dengan 0,6 dibagi satu tambah 0,2 kali level. Di `PlayerCombat`, hanya gelombang tengah pada ayunan pertama yang damage penuh, dan sisanya dikali `extraWaveDamage`, yaitu 0,5."

### 3.4 Penutup (09:30 - 10:00)

**Tampilan layar:** Kembali ke menu utama.

**Narasi:**
"Kesimpulannya, Capy Conquest menerapkan lima teknik AI dari kuliah dalam satu game: steering pada slime, FSM dan A* pada skeleton, behavior tree pada wizard dan boss, flocking pada kelelawar, dan utility AI pada Autopilot. Semuanya bisa dilihat langsung lewat AI Vision. Terima kasih. Wassalamualaikum."

---

## Kemungkinan pertanyaan dosen

| Pertanyaan | Jawaban singkat |
|---|---|
| Kenapa memakai A\* buatan sendiri, bukan NavMesh? | Supaya proses pathfinding terlihat dan bisa dijelaskan: grid dibuat dari collider berlayer Obstacle, A\* 8 arah dengan heuristik octile, lalu jalur dihaluskan dengan string pulling. Kodenya di `NavGrid.cs`. |
| Apa beda FSM skeleton dan BT wizard? | FSM: satu state aktif dan transisi ditulis eksplisit di tiap state. BT: setiap frame pohon dievaluasi dari akar, prioritas ditentukan urutan cabang, jadi mudah menambah perilaku baru tanpa mengubah transisi lain. |
| Bagaimana flocking dibatasi agar tidak keluar ruangan? | Ada gaya Bounds yang mendorong kelelawar kembali ke tengah jika melewati batas, ditambah posisinya di-clamp ke dalam ruangan. |
| Bagaimana keseimbangan kesulitan diuji? | Dengan Autopilot dan skrip uji otomatis yang mencatat durasi tiap ruangan dan damage. HP dan damage musuh dinaikkan per ruangan dari hasil uji itu. Angkanya ada di README. |
| Asetnya dari mana? | Model karakter dibuat tim secara prosedural dengan script Python di Blender, lalu diimpor sebagai FBX (Skeleton Archer dan properti level masih dari primitif Unity). Tekstur dan ikon digambar dengan kode (signed distance function dan noise), suara dan musik disintesis dengan kode. Hanya dua font dari Google Fonts (lisensi OFL). |
| Kenapa serangannya sambil berlari, bukan diam seperti Archero? | Mengikuti HoloCure: pemain menghindar dengan WASD dan membidik dengan mouse secara bersamaan. Supaya tidak terlalu kuat, kecepatan serang turun 30% saat berlari. |
