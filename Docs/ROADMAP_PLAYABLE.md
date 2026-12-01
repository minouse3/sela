# SELA: Rencana Implementasi per Task Menuju Build Playable

Dokumen ini adalah rencana kerja bertahap (*task-by-task*) untuk mengubah proyek **SELA** dari kondisi saat ini (mekanik dan aset sudah berjalan, tetapi narasi/alur masih tipis dan sebagian UI masih campuran IMGUI/uGUI) menjadi **game naratif yang utuh, nyaman dimainkan dari Menu sampai Epilog, bertema UI konsisten *Cat Poster Kos*, serta bebas glitch UI dan teks**.

Acuan cerita, alur semi-terarah, dan aturan angka merujuk ke [NASKAH.md](NASKAH.md). Acuan palet dan arah visual merujuk ke [DESIGN.MD](DESIGN.MD).

---

## Standar UI Konsisten (Wajib Dipakai di Semua Task UI)

Sebelum masuk ke daftar task, seluruh layar UI SELA (Main Menu, HUD, Pause, Sleep, Laptop, Ponsel, Papan Bukti, Kalender, Map Tawaran, Dialog, Keputusan Akhir, Epilog) wajib mematuhi satu sistem visual yang seragam:

- **Palet Warna Resmi (*Cat Poster Kos*)**:
  - Kertas utama: `#EFE4CC` / `#E9DDC4`
  - Kartu/tombol kertas: `#FAF3E3` (normal), `#E6D5B4` (hover), `#D5BE95` (tekan)
  - Tinta & garis tepi (`2px`): `#303E38` (teks utama & border), `#5A6660` (teks sekunder)
  - Bayangan kertas offset keras: `#303E38` @ `28%` alpha, offset `(5, -5)`
  - Aksen: `#718579` (hijau meja/status aman), `#AE7462` (tanah liat/Tenaga), `#596C80` (biru tinta/layar laptop & informasi aktif), `#C2A262` (kuning kusam/sorotan pilihan), `#C45C3E` (merah bata/Tekanan & peringatan `Berisiko`)
  - Detail khas: lipatan sudut kanan-atas (*dog-ear*) pada kartu kertas utama.
- **Aturan Anti-Glitch UI & Teks**:
  1. **Satu sistem layout adaptif**: Semua panel uGUI memakai `CanvasScaler` (`ScaleWithScreenSize`, `1280x720`, `match = 0.5`) dengan `VerticalLayoutGroup` / `HorizontalLayoutGroup` + `ContentSizeFitter` + `ScrollRect` untuk area teks panjang, bukan tinggi kotak *hardcoded* yang memotong teks.
  2. **Teks tidak pernah terpotong atau meluber**: Selalu aktifkan *word wrap*, sediakan *padding* aman, dan uji setiap layar pada `1280x720` maupun `1920x1080` di skala teks **`100%`, `125%`, dan `150%`**.
  3. **Bebas bug hover putih / kontras buruk**: Setiap style tombol dan label mengunci warna teks secara eksplisit di semua state (`normal`, `hover`, `pressed`, `selected`, `disabled`).
  4. **Satu lapisan input aktif**: Saat satu modal/layar terbuka, `PlayerInteractor.Blocked = true`, kursor bebas, dan tombol `Esc` selalu menutup lapisan teratas saja (tidak pernah membuka Pause bersamaan dengan menutup Laptop/Ponsel).
  5. **Font & grain konsisten**: Memakai 1 keluarga font utama yang bersih untuk judul/isi (bukan campuran font sistem default IMGUI vs TMP) dengan tekstur *paper grain* tipis pada bidang kertas.

---

## Standar Transisi Terpadu (`ScreenFader` & `Reduce Motion`)

Seluruh perpindahan layar, waktu, dan scene memakai satu alur transisi yang seragam (menghormati `GameSettings.ReduceMotion` dengan memendekkan durasi ke cut halus `0.08s`):

| Momen | Transisi Visual & Teks | Audio |
| --- | --- | --- |
| **Main Menu → `Kos_Main`** | *Fade-out* gelap (`0.3s`) → muat scene → *fade-in* dari gelap (`0.5s`) + kartu singkat `Hari X · 08:00 · Kamar 07`. | BGM Menu *fade-out*, BGM/Ambience Kos masuk halus. |
| **Tidur & Ganti Hari** | *Fade* gelap (`0.4s`) + caption `Hari X · Jam · Sesi` (`1.0s`) → *fade-in* dengan pencahayaan jam baru. | SFX kasur + transisi ambience sesuai jam. |
| **Aktivitas Berdurasi (`E1/E2`, `Mandi`, `Meja`, `Jendela`, `Istirahat`, `FinalPrep`)** | *Fade* gelap singkat (`0.3s`) + 1 baris observasi dari [NASKAH.md §4.8](NASKAH.md) (`1.1s`) → *fade-in* dengan jam & prop kamar terbarui. | SFX aksi terkait (air shower, kertas, kasur). |
| **`Kos_Main` → Retakan 1-3** | *Fade* ke gelap (`0.45s`) + judul singkat (`Retakan 1 · Meja yang Menjauh`) → muat scene Retakan → *fade-in* (`0.5s`). | SFX *whoosh* + BGM Kos berhenti → BGM Retakan masuk. |
| **Retakan 1-3 → `Kos_Main`** | Aksi jangkar → *fade* gelap + *fade-out* BGM Retakan (`0.8s`) → muat `Kos_Main` → *fade-in* (`0.5s`) + pikiran penenang. | SFX jangkar + *whoosh* keluar → BGM/Ambience Kos kembali. |
| **Panel UI & Kamera Fokus** | *Fade* alpha panel UI (`0.15s`), *lerp* kamera duduk/laptop/Dita (`0.25s`, instan bila `Reduce Motion` aktif). | SFX klik kertas / keyboard / pintu. |
| **Keputusan Akhir → Epilog → Refleksi → Menu** | *Fade* lembut antar-halaman (`0.45s`) tanpa *jump cut*. | BGM melambat/menutup halus. |

---

## Ringkasan Peta Fase

```mermaid
flowchart LR
    F1["Fase 1<br/>Balancing & Alur<br/>(Task 1-2)"] --> F2["Fase 2<br/>Naskah & Retakan<br/>(Task 3-4)"]
    F2 --> F3["Fase 3<br/>UI Terpadu Anti-Glitch<br/>(Task 5-8)"]
    F3 --> F4["Fase 4<br/>Atmosfer & Game Feel<br/>(Task 9-10)"]
    F4 --> F5["Fase 5<br/>QA & Build Playable<br/>(Task 11-12)"]
```

---

## Fase 1: Fondasi Aturan Main & Alur Semi-Terarah

### Task 1: Balancing Tekanan, Pemulihan, dan Progres Bukti 2 Tahap (`E1` & `E2`) *(Selesai)*
- **Tujuan**: Membuat manajemen waktu dan `Tekanan` benar-benar terasa sehingga **Retakan 1-3** muncul secara organik bila pemain memaksakan diri, tetapi tetap bisa dihindari bila ritme dijaga.
- **File Target**:
  - `Assets/_SELA/Scripts/Gameplay/Core/GameState.cs`
  - `Assets/_SELA/Scripts/Gameplay/Core/ActivitySystem.cs`
  - `Assets/_SELA/Scripts/Gameplay/Core/GameLoopEngine.cs`
  - `Assets/_SELA/Scripts/Gameplay/RoomStateVisualizer.cs`
  - `Assets/_SELA/Scripts/Tests/Editor/CoreLoopTests.cs`
- **Rincian Pekerjaan**:
  - [x] Tambah progres bertahap di `GameState`: `e1Progress` (`0..2`, `hasE1` aktif saat `2`) dan `e2Progress` (`0..2`, `hasE2` aktif saat `2`), plus kompatibilitas aman untuk save lama.
  - [x] Terapkan durasi & delta baru dari [NASKAH.md §3.2](NASKAH.md): `E1`/`E2` `2 jam` per tahap (`-1 Tenaga, +1 Tekanan`), `Mandi` (`+2 Tenaga, -2 Tekanan`), `Istirahat` (`+3 Tenaga, -1 Tekanan`), `Duduk di jendela` (`+1 Tenaga, -2 Tekanan`), `Temui Dita` (`+2/-2` pertama per hari, `+1/-1` berikutnya).
  - [x] Tambah pemicu Tekanan alami: `+1` lembur saat kerja dengan `Tenaga == 1` atau jam `>= 20:00`, `+1` saat melamar dengan klaim CV berlebihan, `+1` bangun pagi Hari 4-7 tanpa tawaran aman, dan tanpa bonus `-1 Tekanan` saat tidur dengan meja berantakan.
  - [x] Tampilkan peringatan pemicu tambahan secara transparan di `ActivityPreview` (konfirmasi aktivitas & Sleep Menu) agar pemain paham sebab-akibatnya.
  - [x] Perbarui dan tambah unit test di `CoreLoopTests.cs` untuk progres `E1`/`E2` 2 tahap, lembur, meja berantakan, dan pemicu Retakan.
- **Kriteria Selesai**: Semua unit test `CoreLoopTests` hijau; ngebut `E1 (2x) + melamar` di Hari 1 memicu `Tekanan >= 5` → `Kos_RetakanSatu`; main santai diselingi `Mandi`/`Dita` menjaga `Tekanan <= 4`.

### Task 2: Sistem Alur Semi-Terarah (Onboarding Hari 1 & Tujuan HUD Dinamis) *(Selesai)*
- **Tujuan**: Menghilangkan kesan "ruang uji coba kosong" sejak detik pertama dengan panduan naratif lembut tanpa mengunci gerak pemain.
- **File Target**:
  - `Assets/_SELA/Scripts/Gameplay/Core/GameState.cs`
  - `Assets/_SELA/Scripts/Gameplay/Core/ActivitySystem.cs`
  - `Assets/_SELA/Scripts/Gameplay/GameLoopController.cs`
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.cs`
  - `Assets/_SELA/Scripts/UI/GameplayHudController.cs`
- **Rincian Pekerjaan**:
  - [x] Tambah flag langkah pembuka Hari 1 di `GameState`: `readOpeningMotherMessage`, `inspectedEvidenceBoard`, `openedLaptopOnce`.
  - [x] Perbarui `ActivitySystem.GetHudObjectiveHint(state)` agar memandu berurutan di awal Hari 1 (`Cek pesan Ibu di Ponsel [P]` → `Lihat proyek E0 di Papan Bukti` → `Duduk dan buka Laptop`), lalu beralih otomatis ke tujuan kontekstual Hari 1-7 (tenggat lowongan, jadwal interview `13:00`, `Map Tawaran`, atau `Kemas barang & putuskan`).
  - [x] Picu pikiran pagi Raka otomatis sekali setiap hari baru (`Hari 1-7`) dan pikiran transisi saat langkah onboarding/bukti `E1`/`E2` selesai (mengambil teks dari [NASKAH.md §4.1](NASKAH.md)).
- **Kriteria Selesai**: Pemain baru yang klik `New Game` langsung tahu apa yang terjadi, membaca pesan Ibu, menemukan `E0`, dan membuka lowongan `Studio Lajur` secara alami tanpa bingung.

---

## Fase 2: Integrasi Naskah Final & Dialog Retakan 1-3

### Task 3: Penulisan Penuh Data Narasi di `NarrativeContent.cs` *(Selesai)*
- **Tujuan**: Mengisi seluruh naskah final dari [NASKAH.md §4](NASKAH.md) sehingga setiap hari, pesan, obrolan, verifikasi perusahaan, dan epilog terasa hidup dan saling terkait.
- **File Target**:
  - `Assets/_SELA/Scripts/Narrative/NarrativeContent.cs`
  - `Assets/_SELA/Scripts/Gameplay/Core/ActivitySystem.cs`
  - `Assets/_SELA/Scripts/Gameplay/DiegeticActivityController.cs`
- **Rincian Pekerjaan**:
  - [x] Masukkan **7 pesan harian Ibu** (+ 3 sisipan konteks Hari 5-7) dan **7 pesan harian Dita** ke Ponsel.
  - [x] Ubah `StartDitaConversation(GameState state, bool alreadyTalkedToday)` agar memilih salah satu dari **5 skenario dialog dinamis Dita** sesuai kondisi Raka (awal minggu, mau interview, habis ditolak, ada tawaran / Akses Prima masuk, atau Hari 7).
  - [x] Masukkan **email konteks awal**, **deskripsi lowongan realistis**, **hasil verifikasi 4 aspek** (`Tugas`, `Kompensasi`, `Jam kerja`, `Dokumen` + label `Jelas` / `Perlu ditanyakan` / `Berisiko`), serta **template email hasil interview** untuk 3 perusahaan.
  - [x] Masukkan **teks kartu bukti `E0/E1/E2`**, **observasi aktivitas pemulihan** (`Mandi`, `Duduk di jendela`, `Rapikan meja`, `Istirahat`, `Kemas barang`), dan **4 naskah Epilog final + Refleksi**.
- **Kriteria Selesai**: Tidak ada lagi teks placeholder atau pengulangan dialog Dita yang sama terus dari Hari 1 sampai Hari 7; seluruh teks di [NASKAH.md](NASKAH.md) tersedia melalui API terstruktur di `NarrativeContent.cs`.

### Task 4: Dialog, Monolog, dan Petunjuk Lengkap di Scene Retakan 1, 2, dan 3 *(Selesai)*
- **Tujuan**: Membuat tiga scene Retakan (`Kos_RetakanSatu`, `Kos_RetakanDua`, `Kos_RetakanTiga`) punya konteks emosional, respons objek salah, dan petunjuk jelas tanpa harus menebak.
- **File Target**:
  - `Assets/_SELA/Scripts/Retakan/RiftSceneGuard.cs`
  - `Assets/_SELA/Scripts/Retakan/AdeganRetakan1Scene.cs`
  - `Assets/_SELA/Scripts/Retakan/AdeganRetakan2Scene.cs`
  - `Assets/_SELA/Scripts/Retakan/AdeganRetakan3Scene.cs`
  - `Assets/_SELA/Scripts/UI/PauseMenuController.cs`
  - `Assets/_SELA/Scenes/Gameplay/Kos_RetakanSatu.unity`
  - `Assets/_SELA/Scenes/Gameplay/Kos_RetakanDua.unity`
  - `Assets/_SELA/Scenes/Gameplay/Kos_RetakanTiga.unity`
- **Rincian Pekerjaan**:
  - [x] Saat masuk masing-masing scene Retakan, tampilkan monolog pembuka kontekstual (2 variasi sesuai `GameState`, dari [NASKAH.md §4.7](NASKAH.md)) dan baris tujuan HUD khusus Retakan.
  - [x] Di **Retakan 2**, bedakan respons saat klik `Pintu DITERIMA` vs `Pintu TERLAMBAT`, hitung percobaan salah, dan tampilkan petunjuk otomatis setelah 3 percobaan salah (serta tombol `Tampilkan petunjuk` di Pause Menu).
  - [x] Di **Retakan 3**, pasang respons teks pada dua kursi tambahan (`SM_Kursi_Jendela (1)` & `(2)`) saat disentuh agar pemain paham kursi mana yang menjadi jangkar, dan tampilkan teks penenang saat duduk di kursi jendela.
  - [x] Di **Retakan 1**, tampilkan kalimat penenang singkat saat memegang `SM_Meja` sebelum layar memudar kembali ke `Kos_Main`.
  - [x] Terapkan **Pembatasan Interaksi Scene Retakan** ([NASKAH.md §3.5C](NASKAH.md)): nonaktifkan Laptop, Ponsel (`[P]` & ambil HP), Papan Bukti, Kalender, Shower, Rapikan Meja, Kasur/Tidur, Saklar/Kipas, Tas, dan Dita selama pemain berada di `Kos_RetakanSatu/Dua/Tiga` agar hanya objek jangkar Retakan & Pause yang aktif.
  - [x] Tambahkan transisi *fade* + judul Retakan saat masuk dari `Kos_Main` dan *fade-in* halus saat tiba di scene Retakan maupun saat kembali ke `Kos_Main`.
- **Kriteria Selesai**: Ketiga Retakan punya pembuka, petunjuk, umpan balik salah/benar, pembatasan interaksi bersih, transisi *fade* mulus, dan dapat ditamatkan dengan audio dimatikan.

---

## Fase 3: Sistem UI Kustom Konsisten (*Cat Poster Kos*, Anti-Glitch)

### Task 5: Buat UI Theme Kit & Polish Font/Kertas untuk uGUI (`MainMenu`, `HUD`, `Pause`, `Sleep`) *(Selesai)*
- **Tujuan**: Menyamakan kualitas visual dan kestabilan seluruh layar uGUI agar tidak ada teks buram/kepotong, tidak terasa seperti kotak polos, dan tampil bersih di 720p maupun 1080p.
- **File Target**:
  - `Assets/_SELA/Scripts/UI/SelaUiTheme.cs` *(baru: palet warna, helper pembuatan kartu kertas, lipatan sudut, tombol, dan tekstur grain prosedural ringan)*
  - `Assets/_SELA/Scripts/UI/GameSettings.cs`
  - `Assets/_SELA/Scripts/UI/MainMenuController.cs`
  - `Assets/_SELA/Scripts/UI/GameplayHudController.cs`
  - `Assets/_SELA/Scripts/UI/PauseMenuController.cs`
  - `Assets/_SELA/Scripts/UI/SleepMenuController.cs`
  - `Assets/_SELA/Scenes/MainMenu/MainMenu.unity` & `Assets/_SELA/Scenes/Gameplay/Kos_Main.unity`
- **Rincian Pekerjaan**:
  - [x] Impor/siapkan 1 pasangan font bersih TMP (mis. sans-serif hangat yang mendukung tanda baca Indonesia rapi) atau setel tipografi hierarki seragam + tekstur grain kertas tipis (`128x128` tileable) di semua kartu kertas.
  - [x] Pastikan `TextScaleIndex` (`100% / 125% / 150%`) benar-benar memengaruhi ukuran teks uGUI (HUD, Pause, Sleep, Main Menu) secara *live* tanpa membuat teks keluar dari batas tombol/kartu.
  - [x] Tambah **Layar Informasi Konten & Pengaturan Awal** singkat saat pertama kali klik `Mulai Baru` (sesuai GDD §3.14).
  - [x] Pastikan indikator `TENAGA` & `TEKANAN` di `GameplayHudCanvas` punya animasi transisi warna halus + badge notifikasi kecil bila ada pesan baru di Ponsel/Email.
- **Kriteria Selesai**: Uji `Canvas.ForceUpdateCanvases()` di `1280x720` dan `1920x1080` pada `100%/125%/150%`: nol teks terpotong, nol tombol tumpang-tindih, dan semua layar tampak satu keluarga visual.

### Task 6: Migrasi & Polish UI Laptop (`KerjaLokal.id`, `CV Builder`, `Email`, `Catatan`) dan Ponsel *(Selesai)*
- **Tujuan**: Menghilangkan sisa kelemahan IMGUI (font default kasar, potensi teks kepotong saat skala berubah, navigasi keyboard terbatas) dan membuat pengalaman memakai Laptop & Ponsel terasa mulus, konsisten dengan palet *Cat Poster Kos*.
- **File Target**:
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.Devices.cs`
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.JobPortal.cs`
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.CvBuilder.cs`
- **Rincian Pekerjaan**:
  - [x] Terapkan font, warna, dan rasio ruang seragam di layar Laptop penuh (`KerjaLokal.id`, `CV Builder`, `Email`, `Catatan`) serta Ponsel (`Inbox`, `Ibu`, `Dita`).
  - [x] Tambahkan panel **Hasil Verifikasi 4 Aspek** (`Tugas`, `Kompensasi`, `Jam kerja`, `Dokumen`) dengan badge teks (`Jelas` / `Perlu ditanyakan` / `Berisiko`) langsung di halaman detail lowongan `KerjaLokal.id` setelah pemain menjalankan `Cek Profil Perusahaan`.
  - [x] Tampilkan daftar pesan harian Ibu dan Dita yang terurut per hari di Ponsel dengan tanda pesan belum dibaca (`Baru`).
  - [x] Tampilkan email penolakan lama, undangan interview, tawaran, dan peringatan `Akses Prima` secara lengkap dan bisa digulir di aplikasi `Email`.
  - [x] Kunci seluruh style teks agar tidak pernah berubah warna aneh saat hover/klik, dan pastikan semua scroll view + tombol nyaman di 720p dan 1080p.
- **Kriteria Selesai**: Seluruh 4 aplikasi Laptop dan layar Ponsel nyaman dibaca pada `100%/125%/150%`, tidak ada teks bertabrakan/kepotong, dan data dari `NarrativeContent.cs` tampil lengkap.

### Task 7: Polish UI Station Kamar (`Papan Bukti`, `Kalender`, `Map Tawaran`, & Dialog Dita/Interview) *(Selesai)*
- **Tujuan**: Membuat seluruh stasiun 3D di kamar bebas dari kesan "tab debug", sekaligus memisahkan shortcut debug `F1` agar tidak mengganggu pemain biasa.
- **File Target**:
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.EvidenceBoard.cs`
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.OfferFolder.cs`
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.cs`
- **Rincian Pekerjaan**:
  - [x] Perbarui tampilan **Papan Bukti** agar menampilkan progres tahap (`0/2`, `1/2`, `2/2`) untuk `E1` dan `E2`, keterangan proyek `E0`, dan status lampiran CV.
  - [x] Buat tampilan khusus **Map Tawaran (`SM_Map_Tawaran` / `SM_Tas`)** bergaya map dokumen kertas yang membandingkan tawaran resmi & `Akses Prima` berdampingan, memilih `offerChoice` + `decisionNote`, serta tombol menjalankan `Kemas barang & putuskan` mulai Hari 4+.
  - [x] Poles kotak dialog **Dita** dan **Interview (Nara/Bagas)** agar opsi `[1]/[2]/[3]` punya jarak lega, teks tidak kepotong, dan respons langsung terasa mulus lewat mouse maupun keyboard (`Panah + Enter` / `1-3`).
  - [x] Ubah `Tab` agar khusus membuka **Catatan** bersih (tujuan saat ini, jadwal, bukti, ringkasan verifikasi), dan sembunyikan tab debug `F1` di balik `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- **Kriteria Selesai**: Pemain dapat menyelesaikan seluruh game Hari 1-7 murni dari interaksi objek 3D (`[E]`/`[P]`/`[Tab]`) tanpa pernah menyentuh menu debug.

### Task 8: Layar Keputusan Akhir, 4 Epilog Naratif, dan Halaman Refleksi (uGUI Penuh) *(Selesai)*
- **Tujuan**: Mengubah klimaks 7 hari dari kotak teks IMGUI polos menjadi penutup cerita yang utuh dan emosional.
- **File Target**:
  - `Assets/_SELA/Scripts/UI/EndingFlowController.cs` *(baru, uGUI)*
  - `Assets/_SELA/Scripts/Gameplay/CoreLoopDebugUI.cs`
  - `Assets/_SELA/Scenes/Gameplay/Kos_Main.unity`
- **Rincian Pekerjaan**:
  - [x] Bangun layar uGUI **Keputusan Akhir** bergaya surat kertas: memilih tawaran (`Studio Lajur`, `Koperasi Pijar`, `Pulang`, atau `Akses Prima`), memilih 1 `decisionNote` yang relevan, modal konfirmasi risiko khusus untuk `Akses Prima`, tombol `Tinjau Lagi`, dan tombol `Kunci Keputusan`.
  - [x] Bangun layar uGUI **Epilog** dengan transisi *fade* lembut yang menampilkan naskah penuh sesuai jalur ending dari [NASKAH.md §4.9](NASKAH.md) (lengkap dengan sisipan `decisionNote` & progres bukti `E0/E1/E2`).
  - [x] Bangun layar **Refleksi & Bantuan** di halaman berikutnya (ringkasan perjalanan non-menghakimi, catatan penutup, tombol `Tinjau Keputusan Terakhir`, `Mulai Baru`, dan `Kembali ke Menu`).
- **Kriteria Selesai**: Keempat variasi ending (`Studio Lajur`, `Koperasi Pijar`, `Pulang`, `Akses Prima`) tampil utuh dengan tata letak bersih, bisa dibaca nyaman di 720p-1080p, dan `Lanjutkan` dari Main Menu kembali dengan benar ke titik sebelum finalisasi.

---

## Fase 4: Atmosfer Tekanan, Audio Polish, dan Kenyamanan Bermain

### Task 9: Efek Atmosfer Tekanan (`Tekanan 3-4` & `5-6`) + Caption Audio Aksesibel *(Selesai)*
- **Tujuan**: Membuat perubahan kondisi mental Raka terasa secara visual dan auditori di ruang 3D tanpa *jumpscare* atau efek melelahkan.
- **File Target**:
  - `Assets/_SELA/Scripts/Gameplay/PressureAtmosphereController.cs` *(baru)*
  - `Assets/_SELA/Settings/SELA_PostProcessProfile.asset`
  - `Assets/_SELA/Scripts/Gameplay/RoomApplianceToggle.cs`
  - `Assets/_SELA/Scripts/Interaction/PhoneNotificationAudio.cs`
- **Rincian Pekerjaan**:
  - [x] Tambah transisi halus `Post-Processing` saat `Tekanan >= 3` (vignette sedikit menyempit, saturasi/temperature bergeser sedikit lebih dingin; otomatis nonaktif bila `GameSettings.LowAtmosphere == true`).
  - [x] Pastikan seluruh isyarat audio penting (ponsel bergetar, pintu terkunci di Retakan 2, suara kipas/shower) memiliki caption teks singkat yang jelas agar game tetap 100% bisa ditamatkan dengan audio dimatikan.
  - [x] Cek volume relatif seluruh klip audio di `Master.mixer` (`BGM`, `Ambience`, `SFX`) di 5 scene agar tidak ada suara yang terlalu keras atau tenggelam (termasuk perbaikan `BGM_Game` di `Kos_RetakanTiga` & duplikat `AudioSource` di `Kos_RetakanDua`).
- **Kriteria Selesai**: Perbedaan suasana `Tekanan 1` vs `Tekanan 4` terasa nyata namun tetap nyaman dilihat; slider `Low Atmosphere` dan mute audio berfungsi penuh.

### Task 10: Polish Kontrol, Navigasi Keyboard/Mouse, dan Transisi Halus *(Selesai)*
- **Tujuan**: Memastikan rasa kontrol di ruang 3D dan UI terasa responsif, bebas macet, dan menghormati pengaturan `Reduce Motion`.
- **File Target**:
  - `Assets/_SELA/Scripts/Interaction/PlayerInteractor.cs`
  - `Assets/_SELA/Scripts/Interaction/SeatInteraction.cs`
  - `Assets/_SELA/Scripts/Interaction/LaptopInteraction.cs`
  - `Assets/_SELA/Scripts/Player/FirstPersonController.cs`
  - `Assets/_SELA/Scripts/UI/PauseMenuController.cs`
- **Rincian Pekerjaan**:
  - [x] Pastikan setiap layar UI utama mendukung tombol `Esc` yang konsisten, fokus tombol terlihat jelas, dan tidak pernah meninggalkan kursor terkunci saat modal terbuka atau kursor lepas saat Free Roam.
  - [x] Verifikasi semua pintu (`SM_Pintu`, `SM_Pintu (1)`, `SM_Pintu (2)`, `SM_Pintu_KM` kamar utama & Dita) dan collider kamar (`CharacterController` radius `0.24`, height `1.80`) agar pemain tidak pernah tersangkut saat keluar-masuk ruangan.
  - [x] Pastikan `Reduce Motion` mematikan transisi kamera dan fade panjang di seluruh sistem (`MainMenu`, `SleepMenu`, `DiegeticActivityController`, `SeatInteraction`, `LaptopInteraction`, `FirstPersonController`, `Retakan 1-3`).
  - [x] Pastikan seluruh pembatasan interaksi berbasis waktu/event di `Kos_Main` ([NASKAH.md §3.5](NASKAH.md)) aktif dengan pesan umpan balik jelas (mis. Dita istirahat lewat `21:00`, `E2` mulai Hari 2, batas jam `22:00`, dan *fade-in* pembuka `Kos_Main`).
- **Kriteria Selesai**: Berjalan, duduk, buka laptop, bangun, mandi, keluar-masuk kamar Dita, pause, dan pindah Retakan terasa mulus tanpa freeze, input nyangkut, atau interaksi yang tidak masuk akal di waktu/scene tertentu.

---

## Fase 5: QA End-to-End, Kebersihan Proyek, dan Build Rilis

### Task 11: Audit QA UI/Teks & Playtest 4 Jalur Ending + Save/Load *(Selesai)*
- **Tujuan**: Memastikan tidak ada bug tersembunyi, teks terpotong, atau state buntu di seluruh jalur permainan.
- **Rincian Uji Wajib**:
  - [x] **Matrix Resolusi & Skala Teks**: Cek seluruh layar (Main Menu, HUD, Pause, Sleep, Laptop 4 tab, Ponsel, Papan Bukti, Kalender, Map Tawaran, Dialog, Keputusan Akhir, Epilog) pada `1280x720` dan `1920x1080` di skala `100%`, `125%`, dan `150%`.
  - [x] **Uji 4 Jalur Penuh**:
    1. Jalur `Studio Lajur` (selesai cepat Hari 4/5).
    2. Jalur `Koperasi Pijar` (sampai Hari 6/7, selesaikan `E1` & `E2`).
    3. Jalur `Pulang, Bukan Selesai` (tanpa tawaran / hanya pemulihan sampai Hari 7).
    4. Jalur `Akses Prima` (cek konfirmasi risiko ekstra & epilog).
  - [x] **Uji Retakan 1, 2, dan 3**: Picu masing-masing lewat `Tekanan >= 5`, selesaikan lewat interaksi 3D maupun lewat Pause *Lewati adegan ini*, dan uji keluar paksa di tengah Retakan lalu klik `Lanjutkan`.
  - [x] **Uji Unit Test & Console**: Jalankan seluruh EditMode test (`CoreLoopTests.cs` — `30 / 30` lulus setelah perbaikan save dan ponsel) dan periksa Console serta missing script di seluruh 5 scene produksi.

### Task 12: Pembersihan Build, Export Windows `.exe`, dan Sinkronisasi Presentasi *(Selesai)*
- **Tujuan**: Menyiapkan paket build final yang ringan, bersih, dan siap didemokan/dikumpulkan.
- **Rincian Pekerjaan**:
  - [x] Rapikan `ProjectSettings/EditorBuildSettings.asset`: aktifkan hanya 5 scene produksi (`MainMenu`, `Kos_Main`, `Kos_RetakanSatu`, `Kos_RetakanDua`, `Kos_RetakanTiga`); nonaktifkan `KosV2_PlayerTest` dan `progress`.
  - [x] Hapus aset pihak ketiga tak terpakai (`Underwear1.prefab`, `Casual1/Demo.unity`, `Ren Demo Scene.unity`) dan cantumkan inventaris audio di panel **Credits & Sumber** pada `MainMenu`.
  - [ ] Konfirmasi pembuat, sumber, dan lisensi tiap berkas pada [inventaris audio](AUDIO_CREDITS.md).
  - [x] Build Windows standalone (`Builds/SELA_Windows/SELA.exe`, `205.47 MB`, `0` error), uji jalankan di luar Unity Editor (`1280x720` Direct3D 12, `0` runtime exception).
  - [ ] *(Opsional tim)* Perbarui `Docs/Kelompok SELA.pptx` bila dibutuhkan untuk presentasi akhir agar sesuai GDD & implementasi terbaru.
- **Kriteria Selesai**: File `.exe` berjalan mandiri dari `MainMenu` sampai `Epilog` dan kembali ke `MainMenu` tanpa error, tanpa teks terpotong, dengan audio & Retakan 1-3 aktif penuh.

---

## Urutan Eksekusi yang Disarankan

Jika dikerjakan bertahap per sesi, urutan paling nyaman agar progres langsung terasa di Play Mode:
1. **Sesi 1**: **Task 1 + Task 2** *(Aturan Tekanan/progres `E1-E2` 2 tahap + Alur semi-terarah Hari 1)*
2. **Sesi 2**: **Task 3 + Task 4** *(Seluruh naskah `NASKAH.md` masuk ke game + dialog/monolog Retakan 1-3)*
3. **Sesi 3**: **Task 5 + Task 6** *(UI Theme Kit *Cat Poster Kos* + polish/migrasi Laptop & Ponsel anti-glitch)*
4. **Sesi 4**: **Task 7 + Task 8** *(Papan Bukti, Map Tawaran, Dialog, serta layar Keputusan Akhir & 4 Epilog uGUI)*
5. **Sesi 5**: **Task 9 + Task 10** *(Atmosfer Tekanan, caption audio, kontrol & kenyamanan)*
6. **Sesi 6**: **Task 11 + Task 12** *(QA 720p/1080p, playtest 4 ending, & build final `.exe`)*
