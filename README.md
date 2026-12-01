# SELA

SELA adalah gim naratif orang pertama tentang tujuh hari terakhir Raka di kamar kos. Susun portofolio, cek syarat kerja, hadapi wawancara, dan putuskan apakah Raka akan bekerja di kota atau pulang.

## Menjalankan proyek

1. Pasang **Unity 6000.3.27f2** melalui Unity Hub, serta Git dan Git LFS.
2. Dari folder hasil clone, jalankan `git lfs install --local` dan `git lfs pull` untuk mengambil model, tekstur, dan audio.
3. Buka folder proyek di Unity Hub dan tunggu impor paket dan aset selesai.
4. Buka [MainMenu.unity](Assets/_SELA/Scenes/MainMenu/MainMenu.unity), lalu tekan **Play**.

Pakai **WASD** dan mouse untuk bergerak dan melihat, **E** untuk berinteraksi, **P** untuk membuka ponsel saat dipegang, **G** untuk menaruh barang, **Q** untuk bangun dari kursi atau kasur, dan **Tab** untuk membuka Catatan. Di layar laptop, ponsel, dan panel ruangan, pindahkan fokus dengan panah atau **Tab**, pilih dengan **Enter** atau **Spasi**, dan gulir dengan **Page Up** dan **Page Down**. **Esc** kembali satu layar atau membuka Pause saat menjelajah.

## Pengujian dan build Windows

1. Di **Window → General → Test Runner**, pilih **EditMode**, lalu jalankan `SELA.Core.Tests`.
2. Di **File → Build Profiles**, pilih profil **Windows**. Daftar produksi berisi `MainMenu`, `Kos_Main`, `Kos_RetakanSatu`, `Kos_RetakanDua`, dan `Kos_RetakanTiga`.
3. Pilih **Build** dan arahkan hasilnya ke folder kosong di `Builds/`. Distribusikan folder hasil build beserta `SELA.exe`, folder data, dan DLL pendampingnya.
4. Untuk cek rilis, uji jalur Keputusan Akhir dari Map Tawaran, Continue di tengah Retakan, dan Tinjau Keputusan Terakhir dari epilog. Ulangi layar utama di 720p dan 1080p dengan teks 100%, 125%, dan 150%.

Autosave dan checkpoint awal hari disimpan di `Application.persistentDataPath`. Pada Windows, proyek memakai `%USERPROFILE%\AppData\LocalLow\DefaultCompany\sela`.

## Dokumen

- [Desain permainan](Docs/GDD.md)
- [Naskah dan aturan final](Docs/NASKAH.md)
- [Panduan visual dan aset sumber](Docs/DESIGN.MD)
- [Roadmap dan daftar QA](Docs/ROADMAP_PLAYABLE.md)
- [Inventaris sumber audio](Docs/AUDIO_CREDITS.md)
