# Capy Conquest

Game aksi *roguelite* 3D untuk ETS dan final project (EAS) Game Cerdas. Pemain mengendalikan **Capy**, capybara berpedang dengan jeruk di kepala, yang menaklukkan enam ruangan dungeon untuk merebut kembali **Golden Yuzu** dari **Golem King**. Setiap jenis musuh memakai teknik AI yang berbeda dari materi kuliah, sedangkan **AI Director** membaca performa pemain lalu mengatur tingkat kesulitan, layout ruangan dan gelombang musuh (PCG), serta taktik musuh. Semuanya bisa diperlihatkan langsung di dalam game lewat mode **AI Vision** (tombol `V`).

Dokumentasi final project (peta requirement, arsitektur AI, skenario uji, hasil evaluasi, dan alur presentasi UAS) ada di [`Panduan_EAS_CapyConquest.md`](Panduan_EAS_CapyConquest.md).

![Menu utama](img/01_main_menu.png)

## Isi repo

| File | Isi |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | Project Unity lengkap (Unity 6000.6.3f1, URP). |
| `Panduan_EAS_CapyConquest.md` | Dokumentasi final project dan alur presentasi UAS. |
| `Panduan_Presentasi_CapyConquest.md` | Naskah demo ETS untuk Farras, Mumtaz, dan Kayla. |
| `Naskah_*.md`, `Panduan_Tugas14_MLAgents.md` | Naskah video progress EAS dan tugas ML-Agents. |
| `Docs/eas_report/` | Laporan eksperimen DDA ON vs OFF beserta grafiknya. |
| `Tools/` | Script Python untuk melatih model ML, membuat laporan, dan training ML-Agents. |
| `img/` | Screenshot dari game (semua diambil dari Play Mode). |

Build Windows (`CapyConquest.exe`) dan file zip tidak disimpan di repo (diabaikan lewat `.gitignore`). Buat sendiri dengan menu **Capy Conquest → 3. Build Windows Player**.

> **Catatan versi:** semua screenshot di `img/` dibuat **sebelum** perubahan berikut: model karakter baru dari `CapyQuest_Assets`, serangan gaya HoloCure (bidik mouse, menyerang sambil berlari), dan penyeimbangan skill. Buat ulang build dengan menu **Capy Conquest → 3. Build Windows Player** sebelum dibagikan.

## Referensi game komersial

Game ini mengikuti rumus **Archero** (Habby, 2019), game mobile yang sangat laku. Habby juga pembuat **Capybara Go!** (2024), game bertema capybara yang sedang populer, jadi temanya nyambung. Ciri Archero yang dipakai:

- Ruangan demi ruangan. Pintu terkunci sampai semua musuh kalah, lalu pintu utara terbuka.
- **Naik level, pilih 1 dari 3 skill** yang muncul acak, sehingga setiap permainan berbeda.

Ditambah beberapa ciri dari game populer lain:

| Fitur | Diambil dari |
|---|---|
| **Serangan otomatis sambil berlari, arah dibidik dengan mouse**: selama ada musuh dalam jangkauan, Capy terus menebas sesuai kecepatan serang (30% lebih lambat saat berlari, penuh saat diam). Arah tebasan mengikuti kursor mouse (atau stik kanan gamepad), sehingga pemain bisa lari menghindar sambil menyerang ke arah lain. | HoloCure – Save the Fans! |
| Dash dengan kebal sesaat (i-frame), kartu judul boss | Hades |
| Pintu terkunci sampai ruangan bersih | The Binding of Isaac |
| Kristal XP yang tertarik ke pemain (magnet) | Vampire Survivors |
| Tanda bahaya merah di lantai sebelum serangan musuh | Hampir semua action game modern |

## Alur permainan

1. **Capy Camp** (aman): tempat belajar kontrol. Ada papan petunjuk ke utara.
2. **Ruang 1 Slime Garden**: slime melompat, slime besar membelah jadi dua.
3. **Ruang 2 Skeleton Barracks**: skeleton pedang dan pemanah. Hadiah: **peti harta** (satu skill gratis).
4. **Ruang 3 Wizard Library**: wizard yang teleport, memanggil slime, dan menembak orb sihir.
5. **Ruang 4 Bat Cave**: kawanan kelelawar mata. Hadiah: **onsen** (pemandian air panas, darah penuh).
6. **Ruang 5 Goblin Mines**: Goblin Raider, Goblin Bomber, dan mini-boss **Goblin Chief**.
7. **Ruang 6 Golem Throne**: boss **Golem King** dengan intro sinematik dan dua fase.
8. Ambil **Golden Yuzu** yang jatuh dari boss untuk menang. Layar kemenangan menampilkan waktu, rank (S/A/B/C), dan rekor waktu terbaik. Jika HP Capy habis, permainan kalah dan bisa diulang dari menu.

Layout cover di Ruang 1 sampai 5 dan isi setiap gelombang musuh disusun ulang oleh PCG setiap permainan (seed baru), mengikuti nilai difficulty dari AI Director.

| | |
|---|---|
| ![Ruang 1](img/04_room1_slime_garden.png) | ![Ruang 4](img/08_room4_bat_cave.png) |
| ![Intro boss](img/09_boss_intro.png) | ![Boss marah](img/10_boss_enraged.png) |

## Kontrol

| Tombol | Fungsi |
|---|---|
| `W A S D` / panah | Bergerak |
| Mouse / stik kanan | Membidik arah serangan otomatis (tanpa bidikan: ke musuh terdekat) |
| `Space` / `Shift` | Dash (kebal sesaat, bisa menembus shockwave dan panah) |
| `1` `2` `3` / klik mouse | Memilih kartu skill |
| `V` / `Tab` | AI Vision (melihat "isi kepala" AI) |
| `Esc` / `P` | Pause (Resume, Restart, Main Menu, musik/SFX on-off) |
| `F10` | Autopilot: AI yang memainkan Capy |
| Gamepad | Stik kiri bergerak, A dash, Start pause, Select AI Vision |

**Tombol darurat untuk presentasi** (tidak ditulis di dalam game):

| Tombol | Fungsi |
|---|---|
| `F1` | God mode (Capy tidak bisa terluka) |
| `F2` | Kalahkan semua musuh di ruangan |
| `F3` | Langsung naik level |
| `F4` | Lompat ke ruangan berikutnya |
| `F5` / `F6` | Turunkan / naikkan difficulty D sebesar 0,15 |
| `F7` | DDA on/off (OFF = D terkunci 1,00) |
| `F8` | Model ML on/off (rule DDA tetap berjalan) |

## Teknik AI per musuh

| Musuh | Teknik AI | Cara kerja singkat | File kode |
|---|---|---|---|
| Slime | **Steering behavior** | Saat akan melompat, arah lompatan = Seek ke Capy + Separation dari slime lain + sedikit Wander (dijumlah dengan bobot). | `Scripts/Enemies/SlimeAI.cs`, `Scripts/AI/Steering.cs` |
| Skeleton | **Finite State Machine + Perception + A\*** | State Patrol, Investigate, Chase, WindUp, Attack, Recover, Search, Hold, Flee. Jika Capy terlihat ia jalan lurus; jika terhalang ia meminta jalur A\* dari grid ruangan. Hold (menunggu *attack token*) dan Flee dipakai sesuai stance dari AI Director. | `Scripts/Enemies/SkeletonAI.cs`, `Scripts/AI/Pathfinding/NavGrid.cs` |
| Skeleton Archer | **FSM + A\*** | Reposition, Aim (garis laser merah), Shoot, Cooldown, Retreat. Posisi tembak dipilih dengan memberi skor pada sel grid (jarak ideal + garis pandang). | `Scripts/Enemies/SkeletonArcherAI.cs` |
| Wizard | **Behavior Tree** | Selector berisi Sequence: sibuk? tunggu. Terlalu dekat? teleport. Pengikut kurang? summon slime. Capy terlihat? cast orb. Selain itu atur jarak. | `Scripts/Enemies/WizardAI.cs` |
| Eye Bat | **Flocking (Boids)** | Separation, Alignment, Cohesion dari tetangga dalam radius, ditambah target berputar di sekitar Capy dan batas ruangan. Sesekali satu kelelawar menukik. | `Scripts/Enemies/BatAI.cs` |
| Goblin Raider | **FSM + Perception + A\* + flanking** | Patrol, Chase, Hold, WindUp, Lunge, Recover, Flee. Meminta *attack token* sebelum menerjang, mengepung dari samping saat stance Aggressive, dan kabur saat HP rendah di stance Defensive atau Balanced. | `Scripts/Enemies/GoblinRaiderAI.cs` |
| Goblin Bomber | **FSM + jarak taktis** | Reposition, WindUp, Cooldown, Retreat. Menjaga jarak menengah, mundur jika Capy terlalu dekat, lalu melempar bom melengkung dengan tanda bahaya merah di posisi Capy. | `Scripts/Enemies/GoblinBomberAI.cs` |
| Goblin Chief | **Behavior Tree** (mini-boss) | Selector: Capy dekat → hammer slam, pengikut kurang → panggil Goblin Raider, jarak menengah → charge, selain itu kejar. | `Scripts/Enemies/GoblinChiefAI.cs` |
| Golem King | **Behavior Tree dua fase** | Di bawah 50% HP ia marah (fase 2): lebih cepat, hantaman menimbulkan shockwave, muncul hujan batu. Charge yang menabrak tembok membuatnya pusing dan menerima damage 1,5x. | `Scripts/Enemies/GolemBossAI.cs` |
| Autopilot (F10) | **Utility AI / context steering** | 16 arah gerak + pilihan "diam" diberi skor dari bahaya (musuh, proyektil, area merah, shockwave) dan tujuan (pintu, peti, onsen, Golden Yuzu). Pilihan dengan skor tertinggi dijalankan. | `Scripts/Player/AutoPilot.cs` |

Behavior Tree memakai framework dari Praktikum 06 (`BTNode`, `SelectorNode`, `SequenceNode`, `ConditionNode`, `ActionNode`, `CooldownDecorator`) tanpa diubah. Ditambah satu node baru, `CooldownGate`, karena `CooldownDecorator` milik modul mengembalikan `Running` selama cooldown. Akibatnya Selector berhenti di cabang itu dan cabang lain tidak pernah dicoba. `CooldownGate` mengembalikan `Failure` sehingga Selector lanjut ke cabang berikutnya.

### AI Vision (tombol V)

![AI Vision](img/07_room3_ai_vision.png)

Saat aktif, game menampilkan:

- Label di atas setiap musuh: teknik AI dan state/aksi saat ini, misalnya `FSM | CHASE (A* path)` atau `BEHAVIOR TREE | TELEPORT`.
- Jalur A\* skeleton (garis biru muda) dan sel grid yang terblokir (tanda X merah).
- Vektor steering slime: hijau = Seek, oranye = Separation, biru = Wander.
- Garis tetangga kelelawar (flocking) dan arah tukikannya.
- Radius deteksi dan jarak serang, arah charge Golem.
- Skor 16 arah Autopilot (hijau = aman, merah = bahaya).
- Debug PCG: jalur pintu (kuning), cover hasil PCG (hijau), titik spawn (biru), dan jarak spawn minimum (merah).
- Panel **AI Director**: performa pemain, P(struggle) dari model ML, difficulty D, stance taktik, seed PCG, grafik D, log keputusan Director, dan **STATE LOG** berisi perubahan state musuh terbaru (misalnya `Skeleton #4  PATROL -> CHASE`). Selama AI Vision menyala, setiap perubahan state juga dicatat ke Console dengan awalan `[AI]`.

## AI Director, PCG, dan DDA

AI Director mengevaluasi setiap gelombang (maksimal 25 detik) dari HP, kecepatan membunuh, damage yang diterima, dan akurasi pemain, lalu menaikkan atau menurunkan difficulty D (0,75 sampai 1,50). Nilai D diterjemahkan oleh `DifficultyParams` menjadi stat musuh, budget dan jeda gelombang PCG, jumlah cover, jarak spawn, cooldown dan jarak pandang musuh, serta peluang drop yuzu, sedangkan `TacticsDirector` mengubah perilaku musuh lewat stance Defensive, Balanced, atau Aggressive. Model ML kecil (MLP) memprediksi kemungkinan pemain akan kesulitan sehingga Director bisa menurunkan D lebih awal. Rinciannya, beserta hasil eksperimen DDA ON vs OFF, ada di [`Panduan_EAS_CapyConquest.md`](Panduan_EAS_CapyConquest.md).

## Skill (17 jenis)

| Skill | Efek | Maks |
|---|---|---|
| Twin Slash | Setiap ayunan menembak satu gelombang lagi (50% damage) | 3 |
| Wide Swing | +1 gelombang sejajar (50% damage) | 2 |
| Diagonal Slash | +2 gelombang miring (50% damage) | 2 |
| Rear Guard | Juga menebas ke belakang (50% damage) | 1 |
| Piercing Edge | Gelombang menembus +1 musuh | 3 |
| Bouncy Blade | Gelombang memantul ke +1 musuh | 3 |
| Sharp Sword | Damage +25% dari damage dasar (dijumlah, maks +125%) | 5 |
| Zoomies | Kecepatan gerak +12% | 3 |
| Chill Vibes | Kecepatan serang +20% dari kecepatan dasar (dijumlah, maks +100%) | 5 |
| Thick Fur | Max HP +25 dan heal 25 | 5 |
| Yuzu Snack | Heal 40% (muncul jika HP di bawah 75%) | - |
| Yuzu Orbit | +1 jeruk yang berputar mengelilingi Capy | 3 |
| Spicy Yuzu | Serangan membakar musuh | 2 |
| Onsen Aura | Regenerasi 1,5 HP per detik | 2 |
| Lucky Leaf | Peluang kritikal +12% | 3 |
| Dash Master | Cooldown dash -30% dan dash melukai musuh | 2 |
| Munchies | Heal 3 HP setiap musuh kalah | 2 |

Penyeimbangan: dulu Sharp Sword dan Chill Vibes berlipat (1,25⁵ = 3,05x damage; 1,2⁵ = 2,49x kecepatan serang) dan semua gelombang tambahan damage penuh, sehingga damage ke satu musuh bisa mencapai sekitar 125x. Sekarang bonus keduanya dijumlah dari nilai dasar, gelombang tambahan hanya 50% damage, dan kecepatan serang turun 30% saat berlari. Perkiraan di atas kertas: maksimal sekitar 31x saat diam dan 22x saat berlari. Angka ini belum diuji di Play Mode. Pengalinya bisa diatur di komponen `PlayerCombat` (`movingAttackSpeed`, `extraWaveDamage`).

## Tingkat kesulitan

Tombol **MODE** di menu utama berganti antara EASY, NORMAL, dan HARD (tersimpan otomatis). Mode ini adalah pengali dasar, lalu AI Director menyesuaikannya lagi selama permainan.

| Mode | HP musuh | Damage musuh |
|---|---|---|
| EASY | 0,7x | 0,6x |
| NORMAL | 1x | 1x |
| HARD | 1,4x | 1,3x |

Pengali ini dikalikan lagi dengan pengali per ruangan: HP 1x, 1,6x, 2x, 2,6x dan damage 1x, 1,1x, 1,2x, 1,3x untuk Ruang 1 sampai 4. HP Golem King 3000 (Normal).

## Hasil pengujian

Bagian ini berisi uji keseimbangan versi ETS. Hasil uji versi final (AI Test Lab dan eksperimen DDA ON vs OFF) ada di [`Panduan_EAS_CapyConquest.md`](Panduan_EAS_CapyConquest.md) dan `Docs/eas_report/report.md`.

Semua angka di bawah diukur di Play Mode dengan Autopilot sebagai pemain dan mode Normal (skrip `Assets/Editor/CapyAutoTest.cs`). Waktu adalah waktu game, jadi tidak terpengaruh pengali kecepatan uji.

> **Perlu diuji ulang:** uji A sampai F dilakukan pada versi lama, saat Capy hanya menyerang ketika diam dan skill masih berlipat. Sistem serangan dan skill sudah berubah (lihat bagian Skill), jadi durasi dan sisa HP di tabel ini tidak lagi mewakili versi sekarang.

| Uji | Versi | R1 | R2 | R3 | R4 | Boss | Total | Hasil |
|---|---|---|---|---|---|---|---|---|
| A | HP boss 1600 | 27,2 s | 47,7 s | 52,1 s | 29,5 s | 30,8 s | 3 m 28 s | Menang, damage diterima 126 |
| B | HP boss 1600 | 31,8 s | 32,0 s | 41,8 s | 25,4 s | 25,1 s | 2 m 58 s | Menang dengan sisa HP 5 |
| C | HP boss 2100 | 32,8 s | 37,9 s | 113,0 s | 31,2 s | 15,0 s | 4 m 12 s | Menang |
| D | + Wizard disesuaikan | 32,2 s | 50,5 s | 41,1 s | 25,5 s | 12,4 s | 3 m 04 s | Menang, damage diterima 83 |
| E | HP boss 3000 (versi akhir) | 30,7 s | 34,9 s | 65,8 s | 23,0 s | 25,1 s | 3 m 23 s | Menang, sisa HP 48 dari 100 |
| F | Versi akhir, Autopilot "mirip manusia" | 31,6 s | 31,2 s | 42,3 s | 28,4 s | 35,0 s | 3 m 09 s | Menang, sisa HP 20 dari 100 |

Uji F memakai mode `AutoPilot.HumanLike`: keputusan hanya setiap 0,3 detik (waktu reaksi), tanpa dash, dan proyektil baru diperhatikan dari jarak 4 unit. Hasilnya Ruang 1 sampai 3 tetap tanpa damage, Ruang 4 sedikit, dan hampir semua damage datang dari boss (80). Artinya kesulitan naik di akhir: ruangan awal berfungsi sebagai pemanasan dan boss menjadi tantangan utama.

Catatan:

- Sebelum penyeimbangan, Autopilot sampai di boss dalam sekitar 2 menit tanpa terluka. Karena itu HP dan damage musuh dinaikkan per ruangan, dan Ruang 2 sampai 4 diberi tiga gelombang.
- Uji C memperlihatkan Ruang 3 terlalu lama (113 detik) karena Wizard sering memanggil slime. Jeda summon dinaikkan dari 10 ke 13 detik dan HP Ruang 3 diturunkan dari 2,2x ke 2x. Pada uji D dan E Ruang 3 selesai dalam 41 dan 66 detik.
- Uji D memperlihatkan boss kalah dalam 12 detik saat build skill kuat, jadi HP boss dinaikkan ke 3000 (uji E: 25 detik).
- Skill yang ditawarkan acak, jadi durasi berbeda di setiap permainan.
- Autopilot jauh lebih jago menghindar daripada manusia (tidak pernah terluka di Ruang 1 dan 2 pada semua uji), jadi pemain manusia kemungkinan butuh waktu lebih lama dan lebih sering terluka. Ini belum diuji dengan pemain manusia; mode EASY tersedia jika terlalu sulit.
- Input keyboard diuji dengan event Input System: menekan `W` + `D` selama 1,5 detik menggerakkan Capy sejauh sekitar 6,8 unit, tombol `2` memilih kartu kedua, dan `Esc` membuka pause.
- Build Windows (`CapyConquest.exe`) dijalankan dan sampai di menu utama tanpa masalah (lihat `img/16_windows_build.png`).
- Suara diperiksa lewat kode: 38 klip punya durasi dan volume wajar (puncak 0,34 sampai 0,93). Di Play Mode, musik menu diputar looping dengan volume 0,42, berganti ke musik dungeon saat masuk game, dan efek suara langsung diputar saat dipicu. Yang belum bisa dipastikan hanya terdengar atau tidaknya di speaker, jadi coba sekali sebelum presentasi.

## Membuka project di Unity

1. Clone repo ini (`git clone https://github.com/eycoo/ETS_Game_cerdas.git`), lalu di Unity Hub pilih **Add > Add project from disk** dan pilih folder hasil clone.
2. Gunakan Unity **6000.6.3f1** (Unity 6). Import pertama butuh beberapa menit.
3. Buka scene `Assets/Scenes/MainMenu.unity`, lalu tekan Play.

Menu utama juga punya tombol **AI TEST LAB** (uji AI otomatis) dan **ML-AGENTS RL** (scene `MLAgentArena`).

Tekstur, ikon, suara, prefab, dan kedua scene dibuat ulang dari kode lewat menu **Capy Conquest** di editor. Model karakter diambil dari file FBX di `Assets/Art/Models` (lihat bagian Model karakter):

| Menu | Fungsi |
|---|---|
| `1. Build All` | Membuat ulang seluruh tekstur, ikon, material, suara, musik, prefab, dan scene (sekitar 1 menit) |
| `2. Rebuild Prefabs + Scenes only` | Setelah mengubah angka musuh, tata letak ruangan, atau model karakter |
| `3. Build Windows Player` | Membuat `Build/CapyConquest/CapyConquest.exe` |
| `4. Build PCG Props` | Membuat ulang prop cover yang dipakai PCG (`Resources/PCGLibrary.asset`) |
| `5. Run AI Test Lab` | Menjalankan 12 uji AI otomatis |
| `6. Run DDA Experiment (ON vs OFF)` | Menjalankan Autopilot dengan DDA ON dan OFF untuk laporan |
| `7. Collect ML Dataset (extra runs)` | Menambah data latih model ML |
| `8. Build ML-Agents Scene` dan `9. Assign Latest Trained .onnx` | Menyiapkan scene `MLAgentArena` dan memasang model hasil training |

Perubahan di `Assets/Editor` (misalnya `CapyArt.cs`) baru terlihat setelah menu 2 dijalankan. Script game di `Assets/Scripts` langsung aktif tanpa rebuild. Jalankan menu saat tidak sedang Play Mode.

### Model karakter

Model karakter berasal dari asset pack tim `CapyQuest_Assets` (dibuat prosedural dengan Blender, lihat README di folder itu). File FBX-nya disalin ke `Assets/Art/Models` dan dimuat oleh `CapyArt.cs`:

| Di game | Model |
|---|---|
| Capy (player) | `Kapi.fbx` |
| Slime dan Slimelet | `Goo.fbx` (ukuran Slimelet 0,55x) |
| Skeleton | `BoneKnight.fbx` |
| Wizard | `HexMage.fbx` |
| Eye Bat | `Peeper.fbx` |
| Golem King | `CrystalGolem.fbx` |
| Goblin Raider, Goblin Bomber, Goblin Chief | `Goblin.obj`, `GoblinBomber.obj`, `GoblinChief.obj` |
| Ruangan dan prop Goblin Mines | `Room_GoblinMines.obj` dan `Prop_*.obj` |
| Skeleton Archer | Masih dari primitif Unity (tidak ada model pemanah) |

Cara pemuatan:

- Setting import FBX (skala 1, Bake Axis Conversion, material dari MaterialDescription) diterapkan otomatis oleh `Assets/Editor/CapyModelImport.cs`.
- Bagian model diberi nama yang dicari script animasi (misalnya `Leg_L` menjadi `LegL`, pedang Kapi menjadi `SwordPivot`) dan dijadikan anak langsung `Body`.
- Setiap bagian dibungkus pivot tanpa rotasi, dan mesh di dalamnya diputar 180°. Ada dua alasan. Pertama, FBX dari Blender menghadap -Z di Unity, sedangkan game menganggap depan = +Z. Kedua, script animasi menimpa rotasi kaki, lengan, dan sayap secara absolut, sehingga rotasi bawaan FBX harus disimpan di mesh, bukan di pivot.
- Model diskalakan ke tinggi model primitif lama (Capy 1,95 m, Skeleton 2,1 m, Wizard 2,4 m, Golem 5 m), supaya collider dan health bar tetap pas.
- Material `Glow_*` diganti material glow project agar terkena Bloom. Kristal Golem berganti warna per fase lewat `EnemyBase.ReplaceMaterial`, yang hanya mengganti slot kristal.

### Struktur kode

```
Assets/Scripts
  AI/            Steering, NavGrid (A*), Perception + Noise, AIDebugDraw (AI Vision), AILog (log state),
                 BehaviorTree (modul P06 + CooldownGate)
  Combat/        Projectile, LobProjectile (batu), Telegraph (tanda bahaya), Shockwave, OrbitYuzu
  Core/          GameManager, CameraRig, AudioManager, VFX, CapyInput, GameDatabase
  Director/      AIDirector (DDA), DifficultyParams, TacticsDirector (stance), DirectorHUD (panel)
  Enemies/       EnemyBase, Slime, Skeleton, SkeletonArcher, Wizard, Bat, GoblinRaider, GoblinBomber,
                 GoblinChief, GolemBoss
  Level/         RoomController, Door, XPGem, YuzuPickup, TreasureChest, HotSpring, GoldenYuzu, dekorasi
  ML/            SkillModel (inferensi MLP), DDADataset (pengumpul data latih)
  MLAgents/      CapyMLAgent (PPO), MLAgentHUD, MLArenaHazard
  PCG/           RoomGenerator (layout + validasi BFS), WaveComposer, LootGenerator, PCGLibrary
  Player/        PlayerController, PlayerHealth, PlayerCombat, PlayerVisual, PlayerStats, AutoPilot
  Testing/       AITestLab (12 uji AI otomatis)
  UI/            GameUI (HUD dan panel), WorldUI (angka damage, bar, label AI), MainMenuController
  Upgrades/      UpgradeLibrary (17 skill)
Assets/Editor    Builder aset, prefab, scene, uji otomatis, eksperimen DDA, setting import FBX
Assets/Art/Models  Model karakter (FBX dari CapyQuest_Assets, OBJ untuk Goblin dan prop Goblin Mines)
Assets/MLModels    CapyCollector.onnx hasil training ML-Agents
```

## Kredit

- Kelompok: Farras, Mumtaz, Kayla. Mata kuliah Game Cerdas, Teknik Informatika ITS.
- Font: **Lilita One** dan **Varela Round** dari Google Fonts, lisensi SIL Open Font License (file lisensi ada di `Assets/Fonts`).
- Model karakter dari asset pack tim `CapyQuest_Assets`. Menurut README asset pack itu, modelnya dibuat prosedural dengan Blender oleh tim, dibantu AI.
- Model properti level, tekstur, ikon, efek, suara, dan musik dibuat secara prosedural di dalam project, tanpa aset pihak ketiga.
- Desain karakter mengikuti gambar konsep di folder `ETS`.
