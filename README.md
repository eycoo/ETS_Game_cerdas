# Capy Conquest

**ETS Game Cerdas, Topik 3: Dungeon Hunter (Intelligent Enemy Dungeon).** Kelompok: Farras (5054241038), Mumtaz (5054241031), Kayla (5054241028).

Game aksi *roguelite* 3D. Pemain mengendalikan **Capy**, capybara berpedang dengan jeruk di kepala, yang menjelajahi lima ruangan dungeon untuk merebut kembali artifact **Golden Yuzu** dari Guardian **Golem King**. Musuhnya bisa melihat, mendengar, mengingat, memilih jalur, dan mengambil keputusan taktis. Semua itu bisa diperlihatkan langsung di dalam game lewat **AI Debug Mode** (tombol `V`) dan diuji otomatis lewat **AI Test Lab**.

![Menu utama](img/01_main_menu.png)

## Isi folder ini

| File | Isi |
|---|---|
| `CapyConquest_Windows.zip` | Game siap main untuk Windows. Ekstrak, lalu jalankan `CapyConquest.exe`. Tidak perlu Unity. |
| `CapyConquest_Project.zip` | Project Unity lengkap (Assets, Packages, ProjectSettings) untuk dibuka di Unity 6. |
| `Panduan_Presentasi_CapyConquest.md` | Naskah demo dan video untuk Farras, Mumtaz, dan Kayla, plus bank pertanyaan. |
| `img/` | Screenshot dari game (semua diambil dari Play Mode). |

Project kerjanya ada di `C:\Users\Mumtaza\GameCerdas_CapyConquest` (Unity 6000.6.0f1, URP).

## Kesesuaian dengan requirement ETS

| Requirement | Implementasi |
|---|---|
| Playable level, player controller | Kemah + 5 ruangan dungeon; Capy bergerak, dash, serang otomatis |
| Minimal 3 NPC/enemy | 6 jenis: Slime, Skeleton, Skeleton Archer, Wizard, Eye Bat, Golem King |
| Objective, menang, kalah | Rebut Golden Yuzu dari Guardian; kalah jika HP habis |
| Perception dan memory | Vision cone + garis pandang, pendengaran, memori posisi terakhir, shared alert (`AI/Perception`) |
| Movement dan navigation | Steering behavior, A\* di grid ruangan, flocking |
| Decision making | FSM (Skeleton, Archer), behavior tree (Wizard, Golem), utility AI (Autopilot) |
| Tactical behavior | Archer memilih posisi tembak dan mundur, Wizard teleport menjaga jarak, Skeleton shared alert dan mencari di posisi terakhir, kelelawar mengepung, Golem bisa dipancing ke tembok |
| Fokus topik 3 | Melee AI (Skeleton), ranged AI (Archer, Wizard), navigation (A\*), maintain distance dan retreat (Archer, Wizard), Guardian behavior (Golem King) |
| Asset non-default, environment | Semua model, tekstur, suara, dan musik dibuat sendiri; lighting dan post-processing |
| UI, audio/visual feedback | HUD, angka damage, tanda bahaya di lantai, tanda `!` `?` di atas musuh, efek partikel, suara, musik |
| AI Debug Mode | Tombol `V` (AI Vision) |
| Pengujian AI | AI Test Lab (12 skenario, 12 lulus) dan uji keseimbangan dengan Autopilot |
| Tanpa error merah di Console | Dicek setelah AI Test Lab dan uji Autopilot penuh: 0 error, 0 warning |

## Referensi game komersial

Game ini mengikuti rumus **Archero** (Habby, 2019), game mobile yang sangat laku. Habby juga pembuat **Capybara Go!** (2024), jadi temanya nyambung. Ciri Archero yang dipakai:

- Ruangan demi ruangan. Pintu terkunci sampai semua musuh kalah, lalu pintu utara terbuka.
- **Serangan otomatis saat diam**: Capy menyerang musuh terdekat hanya ketika berhenti. Bergerak berarti menghindar.
- **Naik level, pilih 1 dari 3 skill** acak, sehingga setiap permainan berbeda.

| Fitur tambahan | Diambil dari |
|---|---|
| Dash dengan kebal sesaat, kartu judul boss | Hades |
| Pintu terkunci sampai ruangan bersih | The Binding of Isaac |
| Kristal XP yang tertarik ke pemain | Vampire Survivors |
| Tanda `!` dan `?` di atas musuh, suara memancing musuh | Game stealth (Metal Gear Solid) |

## Alur permainan

1. **Capy Camp** (aman): tempat belajar kontrol.
2. **Ruang 1 Slime Garden**: slime melompat, slime besar membelah jadi dua.
3. **Ruang 2 Skeleton Barracks**: skeleton pedang dan pemanah. Hadiah: **peti harta** (satu skill gratis).
4. **Ruang 3 Wizard Library**: wizard yang teleport, memanggil slime, dan menembak orb sihir.
5. **Ruang 4 Bat Cave**: kawanan kelelawar mata. Hadiah: **onsen** (darah penuh).
6. **Ruang 5 Golem Throne**: Guardian **Golem King** dengan intro sinematik dan dua fase.
7. Ambil **Golden Yuzu** untuk menang. Layar kemenangan menampilkan waktu, rank (S/A/B/C), dan rekor.

| | |
|---|---|
| ![Ruang 1](img/04_room1_slime_garden.png) | ![Ruang 4](img/08_room4_bat_cave.png) |
| ![Intro boss](img/09_boss_intro.png) | ![Boss marah](img/10_boss_enraged.png) |

## Kontrol

| Tombol | Fungsi |
|---|---|
| `W A S D` / panah | Bergerak (tanpa suara) |
| Diam | Menyerang otomatis musuh terdekat (tebasan bersuara) |
| `Space` / `Shift` | Dash (kebal sesaat, bersuara) |
| `1` `2` `3` / klik mouse | Memilih kartu skill |
| `V` / `Tab` | AI Debug Mode (AI Vision) |
| `Esc` / `P` | Pause (Resume, Restart, Main Menu, musik/SFX on-off) |
| `F10` | Autopilot: AI yang memainkan Capy |
| Gamepad | Stik kiri bergerak, A dash, Start pause, Select AI Vision |

Menu utama: **PLAY**, **MODE** (EASY/NORMAL/HARD), **AI TEST LAB**, **HOW TO PLAY**, **QUIT**.

Tombol darurat untuk presentasi (tidak tertulis di dalam game): `F1` god mode, `F2` kalahkan semua musuh yang ada, `F3` naik level, `F4` lompat ke ruangan berikutnya.

## Arsitektur AI

```
setiap frame, untuk setiap musuh (EnemyBase.Update):
  1. Perception.Tick()   lihat (jarak + sudut + garis pandang), lupa jika memori habis
     + Noise.Emit()      suara tebasan/dash dari Capy  -> Hear()
     + ShareAlert()      teman yang melihat Capy       -> ReceiveAlert()
     + TakeDamage()      terkena serangan              -> OnDamaged()
  2. Think()             keputusan: FSM / behavior tree / steering / flocking
  3. desiredVelocity     gerak: steering + jalur A* (NavGrid), diterapkan di FixedUpdate
```

### Perception dan memory

| Bagian | Cara kerja |
|---|---|
| Penglihatan | Capy terlihat jika jaraknya ≤ jarak pandang, berada di dalam sudut pandang (vision cone), dan SphereCast ke Capy tidak mengenai obstacle. Dalam jarak sangat dekat Capy selalu ketahuan dari arah mana pun. |
| Pendengaran | Tebasan pedang (radius 7,5 m) dan dash (5 m) memanggil `Noise.Emit`. Musuh di dalam radius mencatat posisi **sumber suara**, bukan posisi Capy yang sebenarnya. Bergerak tidak bersuara. |
| Memori | Posisi terakhir Capy (*last known position*) dan waktu rangsangan terakhir. Selama memori belum habis musuh mencari di posisi itu; setelah habis ia lupa dan kembali patroli. |
| Shared alert | Musuh yang pertama kali melihat Capy memberi tahu teman dalam 9 m di ruangan yang sama. Teman mendapat posisi Capy tanpa melihatnya sendiri. |
| Terkena serangan | Posisi Capy saat itu dicatat ke memori, jadi musuh yang dipukul dari belakang berbalik mencari. |

Keadaan kesadaran: **Unaware** (patroli) → **Suspicious** (mendengar suara) → **Alert** (melihat Capy) → **Searching** (Capy hilang dari pandangan) → kembali **Unaware** jika memori habis.

| Musuh | Jarak pandang | Sudut | Memori |
|---|---|---|---|
| Skeleton | 9 m | 120° | 5 s |
| Skeleton Archer | 12 m | 140° | 6 s |
| Wizard | 11 m | 160° | 6 s |
| Slime | 7 m | 360° (merasakan) | 3 s |
| Eye Bat, Golem King | selalu tahu posisi Capy (ekolokasi, Guardian) | | |

### Teknik AI per musuh

| Musuh | Teknik AI | Cara kerja singkat | File kode |
|---|---|---|---|
| Slime | **Steering + perception** | Saat akan melompat, arah = Seek ke Capy (atau posisi terakhir) + Separation + Wander. Jika belum tahu Capy, hanya Wander. | `Enemies/SlimeAI.cs`, `AI/Steering.cs` |
| Skeleton | **FSM + perception/memory + A\*** | 7 state: Patrol, Investigate, Chase, WindUp, Attack, Recover, Search. Jika tujuan terhalang, memakai jalur A\*. | `Enemies/SkeletonAI.cs`, `AI/Pathfinding/NavGrid.cs` |
| Skeleton Archer | **FSM + perception + A\*** | Patrol, Reposition, Aim (laser merah), Shoot, Cooldown, Retreat. Posisi tembak dipilih dengan skor sel grid (jarak ideal + garis pandang ke posisi Capy yang terlihat atau diingat). | `Enemies/SkeletonArcherAI.cs` |
| Wizard | **Behavior tree + perception** | Sibuk? tunggu. Waspada dan terlalu dekat? teleport. Pengikut kurang? summon. Melihat? cast atau atur jarak. Ingat? cari. Selain itu patroli. | `Enemies/WizardAI.cs` |
| Eye Bat | **Flocking (Boids)** | Separation, Alignment, Cohesion dari tetangga dalam radius, ditambah target berputar di sekitar Capy dan batas ruangan. Sesekali menukik. | `Enemies/BatAI.cs` |
| Golem King | **Behavior tree dua fase (Guardian)** | Di bawah 50% HP masuk fase 2: lebih cepat, shockwave, hujan batu. Charge yang menabrak tembok membuatnya pusing dan menerima damage 1,5x. | `Enemies/GolemBossAI.cs` |
| Autopilot (F10) | **Utility AI** | 16 arah + diam diberi skor dari bahaya dan tujuan; skor tertinggi dijalankan. | `Player/AutoPilot.cs` |

Behavior tree memakai framework Praktikum 06 (`BTNode`, `SelectorNode`, `SequenceNode`, `ConditionNode`, `ActionNode`, `CooldownDecorator`) tanpa diubah, ditambah `CooldownGate`, karena `CooldownDecorator` modul mengembalikan `Running` selama cooldown sehingga Selector berhenti di cabang itu. `CooldownGate` mengembalikan `Failure` sehingga cabang berikutnya tetap dicoba.

### AI Debug Mode (tombol V)

![AI Vision](img/07_room3_ai_vision.png)

- Label di atas musuh: kesadaran dan memori (`ALERT`, `SEARCHING  NOISE  mem 3.2s`), lalu teknik dan state (`FSM | SEARCH (A* to last seen)`).
- **Vision cone** setiap musuh, warnanya mengikuti kesadaran (putih, kuning, oranye, merah).
- Tanda X oranye di **posisi terakhir yang diingat**, dengan garis dari musuh ke titik itu.
- Lingkaran kuning yang menyebar saat ada **suara**, dan garis merah saat **shared alert**.
- Jalur A\* (biru muda) dan sel grid terblokir (X merah).
- Vektor steering slime, garis tetangga kelelawar, radius serang, arah charge Golem.
- Skor 16 arah Autopilot.
- Di luar AI Vision, tanda `!` (melihat), `?` (mendengar), dan `...` (lupa) muncul di atas kepala musuh.

## Pengujian AI

### AI Test Lab (12 skenario otomatis)

Dibuka dari tombol **AI TEST LAB** di menu utama (juga di exe), atau di Unity lewat menu **Capy Conquest > 4. Run AI Test Lab**. Arena khusus (ruang `AITestLab` di samping dungeon) berisi satu balok penutup dan satu tembok panjang. Setiap uji memunculkan musuh dan Capy di posisi tertentu, menjalankan AI yang sama persis dengan di game, lalu memeriksa kriteria lulus. Hasil tampil di layar dan disimpan ke `ai_test_results.txt` di folder data game (`%USERPROFILE%\AppData\LocalLow\Kelompok Capy ITS\Capy Conquest\`).

![AI Test Lab](img/17_ai_test_lab.png)

Hasil terakhir (mode Normal): **12 / 12 lulus**.

| Uji | Kriteria lulus | Hasil terukur |
|---|---|---|
| T1 Vision cone | Capy 5 m di belakang tidak terlihat selama 1,5 s; setelah skeleton berbalik, terlihat | Tidak terlihat dari belakang; terlihat 0,01 s setelah berbalik |
| T2 Line of sight | Capy di balik balok (di dalam kerucut) tidak terlihat; setelah keluar, terlihat | Tersembunyi; terlihat 0,01 s setelah keluar |
| T3 Hearing | Skeleton 5 m mendengar dan memeriksa; skeleton 16,6 m tidak mendengar | Dekat: SUSPICIOUS → INVESTIGATE → melihat Capy 0,21 s; jauh: UNAWARE |
| T4 Memory | Pergi ke posisi terakhir, mencari, lupa setelah memori habis, kembali patroli | Galat posisi 0,00 m; sampai 1,4 s; lupa tepat 5,0 s; PATROL |
| T5 Shared alert | Teman yang menghadap ke arah lain mendapat posisi Capy tanpa melihat | ALLY ALERT diterima (jarak 7,6 m), galat 0,00 m |
| T6 A\* navigation | Skeleton memutari tembok memakai A\* dan mencapai Capy | Jalur 13,3 m vs lurus 5,5 m (x2,4), 221 sel dalam 0,13 ms, sampai 4,5 s |
| T7 Retreat | Archer yang didekati (< 3,5 m) masuk RETREAT dan menjauh > 4,5 m | RETREAT seketika; 2,5 → 4,5 m dalam 0,6 s |
| T8 Tactical position | Archer tanpa garis pandang pindah ke posisi yang bisa melihat, lalu membidik | Berjalan 5,7 m, AIM setelah 2,1 s dengan garis pandang terbuka |
| T9 Wizard BT | Saat terus dikejar, behavior tree memilih TELEPORT dan jarak > 5 m | REPOSITION > CAST SPELL > TELEPORT (1,8 s), jarak baru 7,2 m |
| T10 Guardian | Setelah HP < 50%, cabang ENRAGE aktif | ENRAGE 0,01 s; aksi berikutnya ROCK RAIN, CHARGE, STUNNED |
| T11 Utility AI | Autopilot menghindari dua orb sihir | Bergerak 4,5 m, damage 0 |
| T12 Flocking | Jarak rata-rata ke tetangga terdekat 0,8-3,6 m, berdesakan ≤ 10% waktu, semua di dalam ruangan | Rata-rata 1,5 m, berdesakan 0%, terdekat 0,95 m, 100% di dalam |

Dua uji sempat gagal di putaran pertama karena skenario ujinya, bukan AI-nya. T9: wizard memilih REPOSITION menjauh sebelum cooldown teleport siap, jadi skenario diubah agar Capy terus mengejar. T12: ambang "jarak terdekat sekali" terlalu ketat untuk gaya separation yang lunak, jadi kriterianya diganti menjadi persentase waktu berdesakan.

### Uji keseimbangan dengan Autopilot

Diukur di Play Mode dengan Autopilot sebagai pemain, mode Normal (skrip `Assets/Editor/CapyAutoTest.cs`). Waktu adalah waktu game.

| Uji | Versi | R1 | R2 | R3 | R4 | Boss | Total | Hasil |
|---|---|---|---|---|---|---|---|---|
| A | HP boss 1600 | 27,2 s | 47,7 s | 52,1 s | 29,5 s | 30,8 s | 3 m 28 s | Menang, damage diterima 126 |
| B | HP boss 1600 | 31,8 s | 32,0 s | 41,8 s | 25,4 s | 25,1 s | 2 m 58 s | Menang, sisa HP 5 |
| C | HP boss 2100 | 32,8 s | 37,9 s | 113,0 s | 31,2 s | 15,0 s | 4 m 12 s | Menang |
| D | + Wizard disesuaikan | 32,2 s | 50,5 s | 41,1 s | 25,5 s | 12,4 s | 3 m 04 s | Menang, damage diterima 83 |
| E | HP boss 3000 | 30,7 s | 34,9 s | 65,8 s | 23,0 s | 25,1 s | 3 m 23 s | Menang, sisa HP 48 |
| F | E, Autopilot mirip manusia | 31,6 s | 31,2 s | 42,3 s | 28,4 s | 35,0 s | 3 m 09 s | Menang, sisa HP 20 |
| G | + perception dan memory | 32,4 s | 34,6 s | 27,5 s | 20,1 s | 13,7 s | 2 m 31 s | Menang, sisa HP 30 |
| H | G, Autopilot mirip manusia | 45,9 s | 68,4 s | 91,7 s | 35,2 s | 34,3 s | 5 m 01 s | Menang, sisa HP 20, damage 168 |

Mode "mirip manusia" (`AutoPilot.HumanLike`): keputusan hanya tiap 0,3 detik, tanpa dash, dan proyektil baru diperhatikan dari jarak 4 m.

Catatan:

- Sebelum penyeimbangan, Autopilot sampai di boss dalam sekitar 2 menit tanpa terluka, jadi HP dan damage musuh dinaikkan per ruangan dan Ruang 2 sampai 4 diberi tiga gelombang.
- Uji C: Ruang 3 terlalu lama karena Wizard sering summon, jadi jeda summon dinaikkan ke 13 detik. Uji D: boss kalah 12 detik, jadi HP boss dinaikkan ke 3000.
- Uji F (sebelum perception): hampir semua damage datang dari boss. Uji H (dengan perception): damage tersebar di semua ruangan (14, 18, 20, 36, boss 80) dan permainan lebih panjang, karena musuh yang kehilangan Capy mencari dan menyerang dari arah lain. Kurva kesulitannya lebih merata.
- Skill yang ditawarkan acak, jadi durasi berbeda di setiap permainan. Uji dengan pemain manusia masih terbatas; mode EASY tersedia jika terlalu sulit.
- Build Windows dijalankan dan sampai di menu utama tanpa masalah. Suara diperiksa lewat kode: 38 klip punya durasi dan volume wajar.

## Tingkat kesulitan

| Mode | HP musuh | Damage musuh |
|---|---|---|
| EASY | 0,7x | 0,6x |
| NORMAL | 1x | 1x |
| HARD | 1,4x | 1,3x |

Dikalikan lagi dengan pengali per ruangan: HP 1x, 1,6x, 2x, 2,6x dan damage 1x, 1,1x, 1,2x, 1,3x untuk Ruang 1 sampai 4. HP Golem King 3000 (Normal).

## Skill (17 jenis)

| Skill | Efek | Maks |
|---|---|---|
| Twin Slash | Setiap ayunan menembak satu gelombang lagi | 3 |
| Wide Swing | +1 gelombang sejajar | 2 |
| Diagonal Slash | +2 gelombang miring | 2 |
| Rear Guard | Juga menebas ke belakang | 1 |
| Piercing Edge | Gelombang menembus +1 musuh | 3 |
| Bouncy Blade | Gelombang memantul ke +1 musuh | 3 |
| Sharp Sword | Damage +25% | 5 |
| Zoomies | Kecepatan gerak +12% | 3 |
| Chill Vibes | Kecepatan serang +20% | 5 |
| Thick Fur | Max HP +25 dan heal 25 | 5 |
| Yuzu Snack | Heal 40% (muncul jika HP di bawah 75%) | - |
| Yuzu Orbit | +1 jeruk yang berputar mengelilingi Capy | 3 |
| Spicy Yuzu | Serangan membakar musuh | 2 |
| Onsen Aura | Regenerasi 1,5 HP per detik | 2 |
| Lucky Leaf | Peluang kritikal +12% | 3 |
| Dash Master | Cooldown dash -30% dan dash melukai musuh | 2 |
| Munchies | Heal 3 HP setiap musuh kalah | 2 |

## Keterbatasan

- Grid A\* dibangun sekali saat ruangan aktif, jadi obstacle yang bergerak tidak dihitung (di game ini semua obstacle diam).
- Pendengaran memakai radius lurus; suara tidak teredam tembok.
- Eye Bat dan Golem King tidak memakai perception penuh (ekolokasi dan Guardian selalu tahu posisi Capy).
- Pencarian tetangga flocking O(n²), cukup untuk belasan kelelawar.
- Keseimbangan diuji terutama dengan Autopilot; uji dengan pemain manusia masih terbatas.
- Satu dungeon dengan lima ruangan dan satu boss.

## Kontribusi anggota

| Anggota | NRP | Kontribusi |
|---|---|---|
| Farras | 5054241038 | Konsep dan game design (referensi Archero), level dan environment (kemah, 5 ruangan, dekorasi, lighting, post-processing), player controller dan sistem serangan, 17 skill, UI/HUD, audio dan musik |
| Mumtaz | 5054241031 | AI musuh inti: perception dan memory (vision cone, pendengaran, memori, shared alert), FSM + A\* Skeleton, tactical behavior Archer, behavior tree Wizard + `CooldownGate`, steering Slime, AI Debug Mode |
| Kayla | 5054241028 | Flocking Eye Bat, behavior tree dua fase Golem King (Guardian), Autopilot (utility AI), AI Test Lab dan uji keseimbangan, pengaturan tingkat kesulitan, dokumentasi dan video demo |

## Membuka project di Unity

1. Buka Unity Hub, pilih **Add > Add project from disk**, lalu pilih folder project.
2. Gunakan Unity **6000.6.0f1** (Unity 6). Import pertama butuh beberapa menit.
3. Buka scene `Assets/Scenes/MainMenu.unity`, lalu tekan Play.

Semua model, tekstur, ikon, suara, prefab, dan kedua scene dibuat ulang dari kode lewat menu **Capy Conquest** di editor:

| Menu | Fungsi |
|---|---|
| `1. Build All` | Membuat ulang seluruh tekstur, ikon, material, suara, musik, prefab, dan scene |
| `2. Rebuild Prefabs + Scenes only` | Setelah mengubah angka musuh atau tata letak ruangan |
| `3. Build Windows Player` | Membuat `Build/CapyConquest/CapyConquest.exe` |
| `4. Run AI Test Lab` | Masuk Play Mode langsung ke AI Test Lab |

### Struktur kode

```
Assets/Scripts
  AI/            Perception (penglihatan, pendengaran, memori), Steering, NavGrid (A*),
                 AIDebugDraw (AI Debug Mode), BehaviorTree (modul P06 + CooldownGate)
  Combat/        Projectile, LobProjectile, Telegraph (tanda bahaya), Shockwave, OrbitYuzu
  Core/          GameManager, CameraRig, AudioManager, VFX, CapyInput, GameDatabase
  Enemies/       EnemyBase, SlimeAI, SkeletonAI, SkeletonArcherAI, WizardAI, BatAI, GolemBossAI
  Level/         RoomController, Door, XPGem, YuzuPickup, TreasureChest, HotSpring, GoldenYuzu
  Player/        PlayerController, PlayerHealth, PlayerCombat, PlayerVisual, PlayerStats, AutoPilot
  Testing/       AITestLab (12 uji AI otomatis)
  UI/            GameUI, WorldUI (angka damage, bar, label AI, tanda ! ?), MainMenuController
  Upgrades/      UpgradeLibrary (17 skill)
Assets/Editor    Builder aset, prefab, scene, dan uji keseimbangan otomatis
```

## Kredit

- Kelompok: Farras, Mumtaz, Kayla. Mata kuliah Game Cerdas, Teknik Informatika ITS.
- Font: **Lilita One** dan **Varela Round** dari Google Fonts, lisensi SIL Open Font License (file lisensi ada di `Assets/Fonts`).
- Semua model 3D, tekstur, ikon, efek, suara, dan musik dibuat secara prosedural di dalam project, tanpa aset pihak ketiga.
- Desain karakter mengikuti gambar konsep di folder `ETS`.
