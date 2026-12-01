# SELA: Master Naskah, Alur Permainan, dan Aturan Main

Dokumen ini menjadi acuan tunggal untuk cerita, alur bermain Hari 1 sampai Epilog, aturan sistem yang seimbang, dan naskah final di dalam game **SELA**. Seluruh isinya diturunkan dari [GDD.md](GDD.md) dan [DESIGN.MD](DESIGN.MD), lalu disesuaikan agar ritme permainannya terasa realistis, jelas, dan utuh sebagai game naratif.

---

## 1. Premis dan Karakter

### Premis
Raka Pratama lulus kuliah delapan bulan lalu. Surat kelulusannya tersimpan di bawah tumpukan salinan CV di kamar kos nomor 07. Masa sewa kos tinggal tujuh hari lagi. Pagi Hari 1, Ibu mengirim kabar bahwa tiket bus pulang untuk pagi Hari 8 sudah dibeli.

Bagi Raka, tiket itu terasa seperti vonis bahwa ia harus pulang tanpa membawa hasil. Di sisi lain, uang cadangannya menipis dan puluhan lamaran sebelumnya berakhir tanpa balasan atau ditolak lewat email otomatis. Dalam seminggu terakhir ini, ada dua lowongan yang masih masuk akal untuk dikejar (`Studio Lajur` dan `Koperasi Pijar`), ditambah satu tawaran gaji besar yang datang tiba-tiba tanpa wawancara (`Akses Prima`). Raka harus menilai apa yang benar-benar sudah ia kerjakan, membaca syarat kerja dengan kepala dingin, dan pulang atau bertahan dengan keputusan yang bisa ia jelaskan sendiri.

### Profil Tokoh dan Suara Bicara
- **Raka Pratama (Pemain)**: Lulusan baru informatika yang sebenarnya telaten merapikan antarmuka dan menguji formulir, tetapi belum siap memegang server sendirian. Cenderung menganggap keterbatasannya sebagai kegagalan total. Cara berpikirnya singkat, konkret, dan sering ragu sebelum mengambil langkah.
- **Ibu (via Ponsel)**: Peduli lewat urusan praktis: sarapan, cucian, jadwal bus, dan biaya makan. Tidak pernah memaksa Raka harus langsung kerja besar, tetapi pertanyaan rutinnya soal jadwal sering dibaca Raka sebagai desakan.
- **Dita (Tetangga Kamar 06)**: Teman kuliah Raka yang sudah bekerja di kota dan tinggal persis di seberang lorong. Hangat, agak ceplas-ceplos, kadang terlalu cepat memberi solusi teknis sebelum sadar bahwa Raka cuma butuh didengar. Ia menawarkan tumpangan tempat tinggal transisi selama satu bulan bila Raka diterima kerja di kota.
- **Nara (Studio Lajur)**: Rekruter sekaligus lead kecil di studio desain-web. Tenang, menghargai kejujuran tentang batasan kemampuan, dan fokus pada hal nyata yang pernah dikerjakan kandidat.
- **Bagas (Koperasi Pijar)**: Koordinator operasional di koperasi digital. Lugas, terbuka soal keterbatasan kontrak 3 bulan dan beban kerja, mencari orang yang teliti menguji fitur harian.
- **Admin Akses Prima (Teks Saja)**: Tidak mau panggilan video, memuji secara umum, mendesak dengan alasan kuota hari ini hampir penuh, dan meminta penyerahan ijazah asli beserta denda bila mengundurkan diri sebelum 12 bulan.

---

## 2. Alur Permainan Semi-Terarah (Hari 1 sampai Epilog)

Pemain selalu bebas berjalan di Kamar 07, kamar mandi dalam, lorong, dan Kamar 06 (Dita). Agar tidak terasa seperti ruang uji coba tanpa arah, game memakai **alur semi-terarah**: setiap fase menampilkan **1 baris tujuan aktif** di HUD kiri-atas dan **pikiran singkat Raka** yang memandu langkah logis berikutnya tanpa mengunci pintu atau memaksa urutan klik.

### Alur Pembuka Hari 1 (08:00, Semi-Terarah)
1. **Bangun di Kamar 07 (`08:00`)**: Suara kipas dan pagi kota terdengar. Ponsel bergetar di meja. HUD menampilkan tujuan: `Cek pesan baru dari Ibu di Ponsel [P]`.
2. **Langkah 1: Baca Pesan Ibu di Ponsel**: Ibu mengabarkan tiket bus pulang untuk pagi Hari 8 sudah dibeli, sekaligus memastikan keluarga tetap siap membantu kebutuhan makan selama bulan pertama kalau Raka jadi kerja di kota. HUD berganti: `Lihat proyek lamamu di Papan Bukti`.
3. **Langkah 2: Periksa Papan Bukti (`E0`)**: Raka melihat kartu `E0` (proyek formulir kampus bersama Arman). Raka sadar ia belum merapikan contoh antarmuka (`E1`) yang bisa ditunjukkan ke perusahaan. HUD berganti: `Duduk di kursi dan buka Laptop`.
4. **Langkah 3: Buka Laptop (`Email` & `KerjaLokal.id`)**: Di `Email`, ada dua penolakan lama sebagai konteks (bukan penalti) dan kabar lowongan `Studio Lajur` yang tutup Hari 3 pukul `22:00`. Di `KerjaLokal.id`, pemain bisa melihat syarat `Studio Lajur` (butuh bukti `E1`).
5. **Langkah 4: Mulai Ritme Bebas Terarah**: Mulai titik ini, HUD menyesuaikan kondisi pemain secara dinamis (mengerjakan `E1`, cek profil perusahaan, mampir ke Kamar 06 menemui Dita, atau mengirim lamaran).

### Ritme Cerita Tiga Babak

| Babak | Hari | Fokus Cerita dan Pilihan Utama | Event Otomatis Pagi (`08:00`) | Potensi Retakan (`Tekanan >= 5`) |
| --- | --- | --- | --- | --- |
| **Babak I: Kalimat yang Sudah Dihafal** | Hari 1 - 2 | Merapikan bukti `E1` (2 tahap), mengecek `Studio Lajur`, mengirim lamaran dengan CV jujur atau berlebihan, dan menghadapi interview pertama (pukul `13:00` esok hari setelah melamar). | **Hari 1**: Pesan Ibu (tiket Hari 8), chat Dita (tawaran kos transisi 1 bulan), email lowongan `Studio Lajur`.<br>**Hari 2**: Pengingat interview (jika melamar Hari 1) atau kabar `E2` mulai bisa dipersiapkan. | **Retakan 1: Meja yang Menjauh** (`Kos_RetakanSatu`, terbuka Hari 1+). |
| **Babak II: Tawaran yang Tidak Banyak Bertanya** | Hari 3 - 5 | Lowongan `Koperasi Pijar` dibuka (tutup Hari 5 `22:00`, butuh `E1` dan `E2`). Hari 4, tawaran mendesak `Akses Prima` masuk tanpa wawancara. Pemain mulai bisa menutup keputusan lebih awal lewat `Kemas barang & putuskan` mulai Hari 4 jika sudah yakin. | **Hari 3**: Lowongan `Koperasi Pijar` dibuka; batas akhir lamaran `Studio Lajur` jam `22:00`.<br>**Hari 4**: Email/pesan `Akses Prima` (gaji besar, tanpa wawancara, ijazah ditahan); `Map Tawaran` muncul di meja.<br>**Hari 5**: Pesan Ibu *"Tiketnya tetap boleh dipakai"*; batas akhir lamaran `Koperasi Pijar` jam `22:00`. | **Retakan 2: Pintu Bernama** (`Kos_RetakanDua`, terbuka Hari 3+). |
| **Babak III: Jawaban yang Bisa Diucapkan** | Hari 6 - 7 | Interview terakhir (`13:00` Hari 6 bila melamar Hari 5), membandingkan syarat di `Map Tawaran`, merapikan pilihan + catatan batas (`decisionNote`), lalu menjalankan sesi akhir `Kemas barang & putuskan` untuk mengunci ending. | **Hari 6**: Pengingat interview terakhir (bila ada) atau ajakan membandingkan tawaran di meja.<br>**Hari 7**: Ibu menanyakan kepastian jadwal bus besok pagi atau rencana tinggal di kota. | **Retakan 3: Kursi Kosong** (`Kos_RetakanTiga`, terbuka Hari 5+). |

---

## 3. Aturan Main Final (Seimbang dan Realistis)

Bagian ini menyelaraskan aturan mekanik agar `Tenaga`, `Tekanan`, waktu, dan `Retakan Ruang 1-3` benar-benar saling memengaruhi saat dimainkan.

### 3.1 Jam Harian dan Suasana
- Rentang aktif harian: **`08:00` sampai `22:00`** (maju hanya saat menjalankan aktivitas, tidak ada hitungan mundur *real-time*).
- Fase lingkungan otomatis mengikuti jam: **Pagi (`08:00-11:59`)**, **Siang (`12:00-17:59`)**, **Malam (`18:00-22:00`)**.
- **Tidur** di `SM_Kasur`:
  - `Tidur sampai Siang (12:00)`: tersedia saat Pagi (`+2 Tenaga`, `-1 Tekanan`).
  - `Tidur sampai Malam (18:00)`: tersedia saat Pagi/Siang (`+3 Tenaga`, `-1 Tekanan`; memicu peringatan bila melewati jadwal interview `13:00`).
  - `Tidur sampai Besok Pagi (08:00)`: tersedia mulai `18:00` (atau kapan saja pada Hari 7 untuk membuka Keputusan Akhir). Memulihkan `+2 Tenaga` dan `-1 Tekanan` **dengan syarat meja rapi (`isDeskTidy == true`)** dan **bukan Hari 4+ tanpa tawaran aman**.
- Pada **`22:00`**, semua aktivitas kerja terkunci sampai pemain tidur (kecuali `Kemas barang & putuskan` pada Hari 4+ / Hari 7).

### 3.2 Stat Tenaga (0-4) dan Tekanan (0-6)
- Nilai awal Hari 1 pukul `08:00`: **`Tenaga = 3`**, **`Tekanan = 1`**.
- `Tenaga = 0` tidak menghentikan gerak pemain, tetapi mengunci aktivitas kerja sampai pemain memulihkan tenaga (istirahat, mandi, temui Dita, duduk tenang, rapikan meja, atau tidur).

#### Tabel Aktivitas Final

| Aktivitas | Lokasi | Durasi | Tenaga | Tekanan | Batasan / Catatan |
| --- | --- | --- | --- | --- | --- |
| **Kerjakan Bukti E1** *(2 tahap: 0/2 → 2/2)* | Papan Bukti | `2 jam` / tahap | `-1` | `+1` | Tersedia Hari 1+. Selesai di tahap 2/2 (`hasE1 = true`). |
| **Kerjakan Bukti E2** *(2 tahap: 0/2 → 2/2)* | Papan Bukti | `2 jam` / tahap | `-1` | `+1` | Terbuka Hari 2+ (dan langsung relevan saat Pijar buka Hari 3). Selesai di tahap 2/2 (`hasE2 = true`). |
| **Cek Profil & Kontrak Perusahaan** | Laptop (`KerjaLokal.id`) | `2 jam` | `-1` | `0` | Membuka rincian 4 aspek (`Tugas`, `Kompensasi`, `Jam kerja`, `Dokumen`) dan tanda risiko. |
| **Kirim Lamaran** | Laptop (`KerjaLokal.id`) | `2 jam` | `-1` | `+1` *(+1 lagi jika CV berlebihan)* | Mengunci *snapshot* CV saat itu dan menjadwalkan interview `13:00` esok hari. |
| **Ikuti Interview** | Laptop (`KerjaLokal.id`) | `2 jam` (`13:00-15:00`) | `-1` | `+2` *(+1 lagi jika ditolak)* | Tersedia pada hari interview bila jam `<= 13:00`. Jika dilewati melewati `13:00`, lamaran gugur (`+1 Tekanan`). |
| **Mandi** | `SM_Shower` (Diegetik) | `1 jam` | `+2` | `-2` | Maks 1x/hari. |
| **Istirahat** | `SM_Kasur` | `2 jam` | `+3` | `-1` | Tersedia Pagi dan Siang. |
| **Temui Dita** | Kamar 06 (`Casual1`) | `2 jam` | `+2` / `+1` | `-2` / `-1` | Kunjungan pertama per hari memberi dialog dinamis + pulih penuh (`+2/-2`); kunjungan ulang di hari sama (`+1/-1`). |
| **Duduk Tenang di Jendela** | `SM_Kursi_Jendela` (`[E]` saat duduk) | `1 jam` | `+1` | `-2` | Aksi diegetik menatap luar jendela. |
| **Rapikan Meja** | `SM_Meja` (Diegetik) | `1 jam` | `+1` | `-1` | Maks 1x/hari. Mengubah kertas berantakan jadi rapi dan memastikan tidur malam mendapat bonus pemulihan Tekanan. |
| **Kemas Barang & Putuskan** (`FinalPrep`) | `SM_Map_Tawaran` / `SM_Tas` | `2 jam` | `0` | `0` | Tersedia mulai Hari 4+ atau kapan saja di Hari 7. Membuka panel **Keputusan Akhir**. |

#### Pemicu Tekanan Tambahan (Agar Retakan 1-3 Terasa Organik)
1. **Memaksakan Kerja / Lembur (`+1 Tekanan` ekstra)**: Menjalankan aktivitas kerja (`E1`, `E2`, `Cek Perusahaan`, `Kirim Lamaran`) saat **`Tenaga == 1`** atau jam **`>= 20:00`**.
2. **Klaim CV Berlebihan (`+1 Tekanan` ekstra)**: Saat mengirim lamaran dengan klaim berlebihan (rasa cemas takut ditanya detail saat wawancara).
3. **Batas Sewa Semakin Dekat (`+1 Tekanan` saat bangun pagi)**: Mulai bangun pagi **Hari 4, 5, 6, dan 7**, jika Raka belum memegang tawaran aman (`Studio Lajur` atau `Koperasi Pijar`), Tekanan saat bangun pagi naik **`+1`** (bukan turun `-1`).
4. **Tidur dengan Meja Berantakan (`0` pengurangan Tekanan)**: Jika pemain tidur sampai pagi dalam kondisi `!isDeskTidy`, bonus `-1 Tekanan` dari tidur tidak aktif.

> **Dampak keseimbangan**: Pemain yang mengebut `E1` dua tahap + langsung melamar di Hari 1 tanpa jeda akan mencapai `Tekanan = 5` dan mengalami **Retakan 1** secara alami. Pemain yang mencicil sambil mandi, merapikan meja, atau mampir ke Dita bisa menjaga `Tekanan <= 4` dan menghindari Retakan.

### 3.3 Aturan Retakan Ruang 1-3 dan Jeda
- **Tekanan `0-2` (Stabil)**: Pencahayaan normal, audio normal.
- **Tekanan `3-4` (Tegang)**: Vignette halus dan geseran warna bayangan sedikit lebih dingin (hanya jika `Low Atmosphere` nonaktif) sebagai tanda bahaya sebelum Retakan.
- **Tekanan `>= 5` (Ambang Retakan)**:
  - Autosave stabil disimpan **sebelum** pindah ke scene Retakan (keluar di tengah Retakan tidak pernah menghapus pekerjaan/interview yang baru selesai).
  - Memicu scene Retakan berikutnya yang belum selesai sesuai babak:
    - **Hari 1+**: `Kos_RetakanSatu` (*Meja yang Menjauh* → pegang meja ujung `[E]`).
    - **Hari 3+**: `Kos_RetakanDua` (*Pintu Bernama* → pilih Pintu Kamar 07 `[E]`).
    - **Hari 5+**: `Kos_RetakanTiga` (*Kursi Kosong* → duduk di kursi dekat jendela `[E]`).
  - Maksimal **1 Retakan per hari**. Setelah selesai (atau lewat bantuan *Lewati adegan ini* di Pause), pemain kembali ke `Kos_Main` dengan **`Tekanan = 3`** dan **`Tenaga >= 1`**.
- **Fallback Jeda (`Tekanan == 6`)**: Jika Tekanan mencapai `6` saat tidak ada Retakan yang bisa dipicu hari itu, muncul panel **Jeda** (tarik napas sejenak, `Tekanan -> 4`, `Tenaga >= 1`, tanpa memajukan jam, maks 1x/hari).

### 3.4 Aturan Evaluasi Interview dan 3 Ending
- **Studio Lajur (Nara)** membutuhkan `E1` terpasang di *snapshot* CV. **Koperasi Pijar (Bagas)** membutuhkan `E1` dan `E2` terpasang di *snapshot* CV.
- Jika *snapshot* memuat klaim berlebihan, wawancara diawali kesempatan **meluruskan CV** secara jujur. Bila tidak diluruskan, lamaran otomatis ditolak dengan alasan ketidaksesuaian klaim.
- **3 Ending Utama** ditentukan murni oleh `offerChoice` + `decisionNote` (bukan oleh stat Tekanan atau jumlah Retakan):
  1. **Mulai dengan Batas (`Studio Lajur` / `Koperasi Pijar`)**: Mengonfirmasi kerja + satu catatan batas (`pendampingan & ruang lingkup tugas` atau `persetujuan tertulis untuk lembur`).
  2. **Pulang, Bukan Selesai (`Pulang`)**: Memakai tiket bus pagi Hari 8 + memilih satu langkah lanjutan (`rapikan bukti proyek` atau `atur jadwal lamaran terbatas`).
  3. **Kontrak yang Mengunci (`Akses Prima`)**: Memerlukan konfirmasi risiko eksplisit (penahanan ijazah asli & denda pengunduran diri).

### 3.5 Matriks Interaksi Umum vs Terbatas (Waktu, Event, dan Scene)

#### A. Interaksi Umum (Selalu Aktif di `Kos_Main`, 0 jam)
- **Navigasi & Ruang**: Buka/tutup semua pintu (`SM_Pintu*`, `SM_Pintu_KM`), saklar lampu kamar & kamar mandi (`SM_Saklar_Ganda`, `SM_Saklar_Tunggal`), lampu meja (`SM_Lampu_Meja`), dan kipas (`SM_Kipas`).
- **Postur & Barang**: Duduk di `SM_Kursi_Jendela`, berbaring di `SM_Kasur`, mengambil/meletakkan HP & Tas (`[E]` / `[G]`).
- **Membaca & Mengecek**: Buka Ponsel `[P]` (baca pesan Ibu & Dita), buka Laptop saat duduk (baca `Email`, `Catatan`, edit `CV Builder`, lihat daftar lowongan), cek `SM_Kalender`, dan buka Catatan `[Tab]`.

#### B. Interaksi yang Dibatasi Waktu, Limit Harian, Tenaga, atau Event (`Kos_Main`)

| Interaksi / Fitur | Syarat Aktif | Perilaku Saat Tidak Tersedia |
| --- | --- | --- |
| **Kerjakan Bukti `E1`** | Hari 1+, `Tenaga >= 1`, jam `< 22:00`, progres `< 2/2` | Tampil alasan jelas (`Tenaga habis` / `Sudah jam 22:00` / `E1 sudah selesai`). |
| **Kerjakan Bukti `E2`** | **Hari 2+**, `Tenaga >= 1`, jam `< 22:00`, progres `< 2/2` | Di Hari 1 terkunci dengan info `Terbuka mulai Hari 2`. |
| **Cek Perusahaan & Lamar** | Lowongan masih buka (`Lajur` Hari 1-3, `Pijar` Hari 3-5, `Akses Prima` Hari 4+), `Tenaga >= 1`, jam `< 22:00` | Tombol aksi nonaktif dengan keterangan tenggat/syarat. |
| **Ikuti Interview** | Hanya pada **hari jadwal interview**, jam `<= 13:00`, `Tenaga >= 1` | Tidak muncul di luar hari jadwal; bila lewat `13:00` lamaran gugur. |
| **Mandi (`SM_Shower`)** | Maks **1x/hari**, jam `< 22:00` | Prompt/thought: `Sudah mandi hari ini.` atau `Sudah jam 22:00. Waktunya tidur.` |
| **Rapikan Meja (`SM_Meja`)** | Maks **1x/hari** saat meja masih berantakan, jam `< 22:00` | Prompt/thought: `Meja sudah rapi hari ini.` |
| **Istirahat (`SM_Kasur`)** | Hanya **Pagi & Siang (`< 18:00`)** | Mulai `18:00` kasur langsung menawarkan opsi **Tidur sampai Besok Pagi**. |
| **Tidur (`SleepMenu`)** | `Siang (12:00)` hanya saat Pagi; `Malam (18:00)` saat Pagi/Siang; `Besok Pagi (08:00)` mulai `18:00` (atau kapan saja di Hari 7) | Opsi di luar rentang waktu dinonaktifkan dengan label waktu yang jelas. |
| **Temui Dita (Kamar 06)** | Hanya sebelum **`21:00`** (`08:00-20:59`) | Lewat `21:00`: `Sudah malam, Dita sepertinya sudah istirahat.` |
| **Duduk di Jendela** | Saat duduk di `SM_Kursi_Jendela` (tidak menyorot laptop), jam `< 22:00` | Lewat `22:00` tidak memicu sesi baru (hanya duduk biasa). |
| **Map Tawaran & `FinalPrep`** | `SM_Map_Tawaran` muncul mulai **Hari 4+** atau saat tawaran resmi pertama tiba; `Kemas barang & putuskan` terbuka mulai **Hari 4+** (dan tidak dibatasi `22:00`) | Sebelum Hari 4 & belum ada tawaran: map belum muncul di meja. |

#### C. Pembatasan Interaksi Berdasarkan Scene / Event Khusus
- **Di Scene Retakan (`Kos_RetakanSatu`, `Kos_RetakanDua`, `Kos_RetakanTiga`)**:
  - **Dinonaktifkan total**: Laptop, Ponsel (`[P]` & ambil HP), Papan Bukti, Kalender, Shower, Rapikan Meja, Kasur/Tidur, Saklar/Kipas, Tas, dan Dita.
  - **Yang tetap aktif**: Gerak & kamera bebas, **objek jangkar Retakan** (meja ujung di Retakan 1; Pintu 07 + pintu pengecoh di Retakan 2; kursi jendela + kursi pengecoh di Retakan 3), serta **Pause Menu (`Esc`)** termasuk *Tampilkan Petunjuk* dan *Lewati adegan ini*.
- **Saat Jam `22:00` (Batas Malam)**: Seluruh aksi berdurasi terkunci kecuali **Tidur** di kasur dan **Kemas barang & putuskan** (Hari 4+/7); interaksi baca ringan (HP, Kalender, Catatan) dan pintu/saklar tetap bisa dipakai.
- **Saat Dialog, Interview, atau Modal Terbuka**: Seluruh raycast interaksi 3D, gerak pemain, dan lompat dikunci sampai layar ditutup.

---

## 4. Naskah Final Siap Implementasi

Semua dialog dan teks di bawah ditulis langsung dalam gaya bicara natural Indonesia dan siap dipindahkan ke `NarrativeContent.cs`.

### 4.1 Pembuka dan Pikiran Pagi Raka (Hari 1 - 7)

| Hari / Momen | Teks Pikiran Raka |
| --- | --- |
| **Hari 1 · Bangun (`08:00`)** | "Kamar tinggal tujuh hari lagi. HP bunyi di meja, sepertinya dari Ibu." |
| **Hari 1 · Setelah baca HP Ibu** | "Ibu sudah beli tiket pulang. Sebelum buka lowongan, cek dulu kartu proyek di papan." |
| **Hari 1 · Setelah cek `E0`** | "Formulir kampus kemarin masih bisa dirapikan jadi contoh. Coba buka laptop dulu, lihat lowongan yang buka minggu ini." |
| **Hari 1 · Setelah buka Laptop** | "Studio Lajur tutup Hari 3 malam. Kalau mau melamar, rapikan E1 dulu. Atau mampir ke Kamar 06, Dita biasanya sudah bangun." |
| **Hari 2 · Pagi** | "Enam hari lagi. Kalau kemarin belum sempat merapikan E1, hari ini masih cukup waktunya." |
| **Hari 2 · Pagi (Ada Interview)** | "Jam satu siang nanti wawancara dengan Nara dari Studio Lajur. Jangan sampai kelewat." |
| **Hari 3 · Pagi** | "Hari ketiga. Malam ini batas lamaran Studio Lajur, dan lowongan Koperasi Pijar baru dibuka." |
| **Hari 4 · Pagi** | "Setengah minggu lewat. Ada email baru masuk dari Akses Prima, katanya tanpa wawancara." |
| **Hari 5 · Pagi** | "Tiga hari tersisa. Ibu kirim pesan lagi soal tiket. Malam ini lowongan Koperasi Pijar ditutup." |
| **Hari 6 · Pagi** | "Besok hari terakhir di kamar ini. Saatnya melihat lagi tawaran yang ada di meja, bukan cuma menebak." |
| **Hari 7 · Pagi** | "Hari ketujuh. Besok pagi bus berangkat. Kapan pun sudah siap, kemas barang dan kirim jawaban ke Ibu." |
| **Saat E1 selesai (2/2)** | "Contoh sebelum dan sesudah formulirnya sudah rapi. Tinggal lampirkan di CV Builder." |
| **Saat E2 selesai (2/2)** | "Catatan uji manualnya sudah masuk semua. Paling tidak sekarang ada yang bisa kutunjukkan ke Koperasi Pijar." |
| **Saat Kembali dari Retakan** | "Napas mulai pelan lagi. Meja, kipas, dan dinding masih di tempatnya." |

---

### 4.2 Pesan Ponsel: Ibu dan Dita (Hari 1 - 7)

#### Pesan Ibu (Ponsel)
- **Hari 1 (`08:00`)**: "Pagi, Ka. Tiket bus pulang pagi tanggal 8 sudah Ibu beli, ya. Kalau kamu dapat kerja di sana, makan bulan pertama masih bisa Ibu bantu dulu. Jangan lupa sarapan."
- **Hari 2 (`08:00`)**: "Di rumah lagi hujan terus, Ka. Pakaian di kos jangan ditumpuk nanti susah kering. Kalau minggu ini sibuk kirim lamaran, kabari Ibu kalau sempat saja."
- **Hari 3 (`08:00`)**: "Tadi Bapak tanya kamu masih di kamar yang sama atau tidak. Ibu bilang sewa kosmu habis minggu ini. Pelan-pelan saja, Ka, yang penting tidur cukup."
- **Hari 4 (`08:00`)**: "Kalau ada panggilan kerja, coba dibaca dulu suratnya baik-baik ya, Ka. Teman adikmu kemarin hampir kena potong gaji karena tidak baca syarat kontrak."
- **Hari 5 (`08:00`)** *(Memunculkan kartu pesan ibu untuk Retakan 3)*: "Tiketnya tetap boleh dipakai, Ka. Pulang bukan berarti kalah, di rumah juga tetap bisa lanjut cari kerja. Kalau butuh ongkos tambahan, bilang ke Ibu."
  - *Sisipan jika sudah punya tawaran aman*: "Ibu ikut lega dengar sudah ada tawaran yang jelas. Cek lagi jam kerjanya ya."
  - *Sisipan jika belum ada tawaran*: "Tidak usah malu kalau belum ada panggilan. Ibu cuma tanya biar bisa jemput di terminal."
  - *Sisipan jika memilih sementara Akses Prima*: "Kalau ada perusahaan minta tahan ijazah asli, mending dipikir ulang dulu, Ka."
- **Hari 6 (`08:00`)**: "Besok sudah hari terakhir sewa kos, ya? Barang-barang besar seperti buku coba disusun dari sekarang biar tidak buru-buru."
- **Hari 7 (`08:00`)**: "Pagi, Ka. Jadi besok naik bus pagi atau tetap tinggal di kota? Apa pun pilihanmu, kabari Ibu hari ini biar di rumah bisa siap-siap."

#### Pesan Dita (Ponsel)
- **Hari 1 (`08:00`)**: "Pagi, Rak. Aku di Kamar 06 ya. Oh iya, tawaran kemarin masih berlaku: kalau kamu keterima kerja di sini, bulan pertama numpang dulu saja di tempat sepupuku sampai gajian."
- **Hari 2 (`08:00`)**: "Semalam lampu kamarmu masih nyala sampai agak malam. Kalau kepala mulai penat lihat layar, ketuk saja pintuku."
- **Hari 3 (`08:00`)**: "Baru lihat lowongan Koperasi Pijar buka lagi. Kontraknya pendek sih, 3 bulan, tapi dulu temanku magang di sana katanya timnya rapi."
- **Hari 4 (`08:00`)**: "Eh, kalau kamu dapat email atau WA dari Akses Prima, hati-hati ya. Kemarin di grup angkatan ada yang bahas mereka suka minta ijazah asli."
- **Hari 5 (`08:00`)**: "Sudah Hari 5, Rak. Mau pilih kerja atau pulang, dua-duanya oke. Kalau mau bahas syarat tawaran bareng, mampir saja."
- **Hari 6 (`08:00`)**: "Jangan lupa makan siang ya hari ini. Kalau masih bingung milih, coba tulis satu hal yang paling bikin kamu ragu."
- **Hari 7 (`08:00`)**: "Hari terakhir di Kamar 07. Apa pun keputusanmu nanti malam, aku di seberang kalau butuh bantuan beres-beres."

---

### 4.3 Dialog Tatap Muka Dita di Kamar 06 (Dinamis Mengikuti State)

Setiap kali pemain menemui Dita di Kamar 06, game memilih skenario yang paling sesuai dengan kondisi Raka saat itu:

#### Skenario 1: Awal Minggu / Belum Melamar (Hari 1 - 2)
- **Dita**: "Eh, Rak. Masuk saja. Dari pagi aku dengar kipas kamarmu muter terus. Lagi beresin CV?"
- **Pilihan Raka**:
  1. `"Iya, tapi rasanya proyek kampus kemarin kurang kuat buat dikirim."`
     - **Dita**: "Yang bagian formulir itu kamu kerjakan sendiri, kan? Yang server memang dibantu Arman. Tulis saja apa adanya. Orangnya beda, hasil kerjamu tetap ada."
  2. `"Jujur kepalaku penuh. Boleh duduk sebentar tanpa bahas lowongan dulu?"`
     - **Dita**: "Boleh banget. Maaf ya, aku tadi langsung nanya CV lagi. Duduk dulu, mau aku bikinin teh?"

#### Skenario 2: Menjelang Interview Hari Ini (`13:00`)
- **Dita**: "Kamu ada panggilan wawancara siang ini, ya? Kelihatan dari mukamu yang tegang banget."
- **Pilihan Raka**:
  1. `"Takut ditanya bagian yang bukan aku yang kerjakan."`
     - **Dita**: "Justru lebih aman kalau kamu bilang dari awal bagian mana yang kamu pegang. Perusahaan yang sehat lebih suka orang yang tahu batasnya daripada nekat bilang bisa semua."
  2. `"Aku cuma takut hasilnya gagal lagi kayak delapan bulan kemarin."`
     - **Dita**: "Wajar takut, Rak. Tapi wawancara hari ini beda sama email penolakan kemarin, sekarang kamu bawa bukti kerjamu sendiri."

#### Skenario 3: Baru Saja Ditolak / Interview Terlewat
- **Dita**: "Dari langkahmu aku nebak hasilnya belum sesuai harapan, ya? Duduk dulu, Rak."
- **Pilihan Raka**:
  1. `"Iya, tidak lanjut. Rasanya percuma kemarin aku rapikan papan bukti."`
     - **Dita**: "Bukti itu tidak ikut hilang cuma karena satu perusahaan bilang tidak. Kamu masih punya pilihan lain, termasuk pulang dulu dan lanjut dari rumah dengan kepala lebih tenang."
  2. `"Aku cuma capek harus mulai ulang dari awal terus."`
     - **Dita**: "Istirahat dulu hari ini. Tidak semua hal harus kamu bereskan sebelum malam."

#### Skenario 4: Tawaran Akses Prima Masuk / Sudah Ada Tawaran Kerja (Hari 4 - 6)
- **Dita**: "Gimana tawaran yang masuk? Sudah kamu bandingkan isinya satu-satu?"
- **Pilihan Raka**:
  1. `"Akses Prima gajinya besar dan tidak perlu wawancara. Agak menggoda."`
     - **Dita**: "Coba kamu baca bagian kontrak yang paling pengin kamu lewati. Kalau mereka minta tahan ijazah asli dan tidak mau jelaskan tugasnya, itu bukan jalan pintas, itu jerat."
  2. `"Sudah ada tawaran resmi, tapi aku takut nanti tidak sanggup pegang bagian yang baru."`
     - **Dita**: "Tulis saja di catatan konfirmasimu sebelum terima. Minta batas tugas yang jelas dan pendampingan di bulan pertama. Biar sama-sama enak dari awal."

#### Skenario 5: Hari 7 / Menjelang Keputusan Akhir
- **Dita**: "Besok pagi sewa kamarmu habis. Sudah kebayang mau balas apa ke Ibu?"
- **Pilihan Raka**:
  1. `"Sepertinya aku bertahan di kota dan ambil tawaran yang paling jelas."`
     - **Dita**: "Sip. Tempat sepupuku sudah aman buat bulan pertama. Pastikan kamu kirim konfirmasi batas kerjanya dulu ya."
  2. `"Aku pikir lebih masuk akal pulang dulu, bawa portofolio yang sudah rapi."`
     - **Dita**: "Keputusan yang matang, Rak. Pulang sambil bawa bahan kerja yang jelas itu jauh lebih sehat daripada memaksakan diri di sini sampai habis."

#### Respons Pengulangan (Jika sudah mengobrol hari yang sama)
- **Dita**: "Masih pengin duduk di sini sebentar, Rak? Santai saja, aku lagi kerjain laporan ringan kok."

---

### 4.4 Dokumen Lowongan, Email, dan Verifikasi 4 Aspek

#### 1. Studio Lajur: Junior UI Assistant *(Buka Hari 1, Tutup Hari 3 `22:00`)*
- **Ringkasan Lowongan**: Membantu merapikan antarmuka formulir klien, label input, dan pesan error untuk proyek web kecil. Jam kerja Senin-Jumat `09:00-17:30`, kontrak 6 bulan, gaji Rp 4.800.000/bulan. Membutuhkan contoh perbaikan antarmuka (`E1`).
- **Hasil Verifikasi (`Cek Profil Perusahaan`)**:
  - **Tugas** *(Jelas)*: Fokus pada layout antarmuka, komponen formulir, dan revisi teks error. Bagian server dikerjakan tim backend terpisah.
  - **Kompensasi** *(Jelas)*: Rp 4.800.000/bulan dibayar setiap tanggal 28, termasuk BPJS setelah bulan pertama.
  - **Jam kerja** *(Perlu ditanyakan)*: Jam kantor `09:00-17:30`, tetapi saat mendekati tenggat klien kadang ada lembur. Mekanisme izin lembur perlu ditegaskan di surat konfirmasi.
  - **Dokumen** *(Jelas)*: Hanya meminta salinan KTP dan ijazah dalam bentuk PDF, tidak menahan dokumen asli.

#### 2. Koperasi Pijar: Staf Web Support & QA *(Buka Hari 3, Tutup Hari 5 `22:00`)*
- **Ringkasan Lowongan**: Mendukung pemeliharaan formulir anggota koperasi dan menyusun catatan uji manual sebelum pembaruan rilis. Jam kerja `08:30-16:30`, kontrak awal 3 bulan, gaji Rp 4.100.000/bulan. Membutuhkan `E1` dan `E2`.
- **Hasil Verifikasi (`Cek Profil Perusahaan`)**:
  - **Tugas** *(Jelas)*: Lingkup tugas terbatas dan didampingi langsung oleh Bagas. Cocok untuk membangun jam terbang QA dan antarmuka.
  - **Kompensasi** *(Jelas)*: Rp 4.100.000/bulan dibayar tanggal 25. Transparan, namun masa kontrak awal hanya 3 bulan dan perpanjangan bergantung evaluasi anggaran koperasi.
  - **Jam kerja** *(Jelas)*: `08:30-16:30`, jarang lembur karena operasional koperasi mengikuti jam layanan anggota.
  - **Dokumen** *(Jelas)*: Hanya fotokopi identitas dan nomor rekening; tidak menahan dokumen pribadi apa pun.

#### 3. Akses Prima: Koordinator Operasional Digital *(Masuk Hari 4 `08:00`, Tanpa Interview)*
- **Ringkasan Tawaran**: "Selamat Raka! Profil Anda terpilih untuk posisi langsung tanpa wawancara. Penghasilan Rp 7.500.000/bulan + bonus target. Konfirmasi sebelum kuota minggu ini ditutup."
- **Hasil Verifikasi (`Cek Profil Perusahaan`)**:
  - **Tugas** *(Berisiko)*: Admin menghindari rincian pekerjaan harian dan menolak panggilan video. Hanya menyebut "penyesuaian operasional lapangan dan akun sesuai arahan".
  - **Kompensasi** *(Berisiko)*: Angka Rp 7.500.000 hanya ditulis sebagai "potensi maksimal jika target tercapai"; gaji pokok tidak dicantumkan secara tertulis.
  - **Jam kerja** *(Berisiko)*: Wajib siap dihubungi di luar jam kerja tanpa ketentuan upah lembur.
  - **Dokumen** *(Berisiko)*: **Mewajibkan penyerahan ijazah asli selama 12 bulan** sebagai "jaminan loyalitas", dengan penalti Rp 15.000.000 jika mengundurkan diri lebih awal.

#### Email Konteks Awal di Kotak Masuk (Hari 1)
1. **PT Sinar Karya Digital (12 hari lalu)**: "Terima kasih atas ketertarikan Anda. Saat ini kami memutuskan untuk melanjutkan proses dengan kandidat lain yang pengalamannya lebih sesuai."
2. **Rekrutmen Nusa Tech (3 minggu lalu)**: "Mohon maaf, lamaran Anda belum dapat kami proses ke tahap berikutnya karena keterbatasan portofolio yang dapat diverifikasi."

---

### 4.5 Kartu Bukti (`E0`, `E1`, `E2`) dan Pilihan Klaim CV

- **E0 (Proyek Formulir Kampus, sudah ada sejak Hari 1)**: Catatan proyek tugas akhir saat Raka memperbaiki formulir pendaftaran kegiatan kampus setelah temannya salah mengisi kolom tanggal. Bagian server dibantu Arman.
- **E1 (Perbandingan Antarmuka Formulir)**:
  - *Tahap 1/2 (Bedah formulir lama)*: Menandai label yang membingungkan dan pesan gagal yang terlalu teknis.
  - *Tahap 2/2 (Susun perbandingan final)*: Merangkum tampilan sebelum dan sesudah lengkap dengan alasan perubahan per kolom.
- **E2 (Catatan Pengujian Manual)**:
  - *Tahap 1/2 (Uji input gagal & kosong)*: Menguji kolom wajib yang dibiarkan kosong dan format tanggal/email yang salah.
  - *Tahap 2/2 (Rekap laporan uji)*: Menyusun tabel hasil uji untuk tiga skenario utama beserta langkah mengulang temuan.
- **Klaim CV**:
  - *Jujur (UI)*: "Membantu perbaikan label, alur formulir, dan pesan kesalahan antarmuka pada proyek web kampus."
  - *Berlebihan (UI)*: "Memimpin perancangan sistem web penuh termasuk arsitektur backend secara mandiri."
  - *Jujur (QA)*: "Menyusun pengujian manual untuk kolom kosong, format salah, dan alur kirim data valid."
  - *Berlebihan (QA)*: "Mengelola pengujian otomatis penuh untuk seluruh layanan aplikasi produksi."

---

### 4.6 Dialog Interview (Nara & Bagas) dan Template Hasil

Dialog interview pada [NarrativeContent.cs](../Assets/_SELA/Scripts/Narrative/NarrativeContent.cs) sudah solid dan terhubung ke aturan skor `ActivitySystem.EvaluateInterview`. Tambahan yang diselaraskan adalah **kalimat hasil email** setelah interview selesai:

- **Tawaran Studio Lajur**: "Halo Raka, terima kasih sudah berbagi contoh E1 tadi. Cara kamu menjelaskan perubahan label dan batas kemampuanmu cukup jelas. Kami kirimkan draf penawaran Junior UI Assistant (6 bulan, mulai Hari 9). Silakan tinjau di Map Tawaran."
- **Tawaran Koperasi Pijar**: "Halo Raka, catatan pengujian manualmu sesuai dengan kebutuhan tim kami saat ini. Kami tawarkan kontrak Staf Web Support 3 bulan mulai Hari 9. Draf lengkapnya sudah bisa kamu baca di Map Tawaran."
- **Penolakan karena Klaim Berlebihan**: "Terima kasih sudah hadir, Raka. Saat diskusi tadi ada beberapa klaim di CV yang tidak cocok dengan bukti yang bisa kamu jelaskan. Untuk saat ini kami belum bisa melanjutkan prosesmu."
- **Penolakan karena Bukti / Jawaban Kurang**: "Terima kasih waktunya, Raka. Kami butuh contoh bukti kerja yang lebih konkret untuk memastikan kamu siap dengan tugas hariannya. Kami belum bisa melanjutkan ke tahap penawaran."
- **Interview Terlewat**: "Halo Raka, jadwal panggilan pukul 13:00 tadi sudah lewat tanpa konfirmasi kehadiran. Sesuai prosedur, proses lamaran kami tutup untuk periode ini."

---

### 4.7 Naskah Lengkap Retakan Ruang 1, 2, dan 3

Setiap Retakan menampilkan **teks pembuka singkat** (2 variasi sesuai kondisi Raka), **respons objek salah**, **petunjuk opsional** (di Pause atau setelah 3 klik salah), dan **teks penenang saat jangkar disentuh**.

#### Retakan 1: Meja yang Menjauh (`Kos_RetakanSatu`)
- **Pembuka (jika E1 belum selesai)**: "Kamar memanjang sendiri. Meja terasa jauh sekali, dan kertas penolakan berceceran di lantai."
- **Pembuka (jika E1 sudah selesai)**: "Padahal contoh kerjaku sudah ada di papan, tapi tetap saja meja itu terasa makin menjauh."
- **Petunjuk**: "Berjalan pelan sampai ke ujung ruangan, lalu pegang meja belajar untuk menenangkan diri."
- **Saat menyentuh `SM_Meja` (`[E] Pegang meja`)**: "Kayunya dingin dan nyata. Kertas-kertas ini tidak menghapus apa yang sudah kukerjakan."

#### Retakan 2: Pintu Bernama (`Kos_RetakanDua`)
- **Pembuka (jika belum punya tawaran)**: "Lorong berubah. Di depan cuma ada pintu bertuliskan DITERIMA dan TERLAMBAT, tapi mana kamarku?"
- **Pembuka (jika sudah punya tawaran)**: "Tawaran sudah masuk, tapi kepala masih ribut takut salah pilih. Lorong ini jadi terasa asing."
- **Saat memilih pintu `DITERIMA`**: "Terkunci. Label 'Diterima' ini kosong di baliknya. Ini bukan kamarku."
- **Saat memilih pintu `TERLAMBAT`**: "Terkunci rapat. Aku cuma melihat tulisan 'Terlambat', bukan nomor kamar."
- **Petunjuk**: "Abaikan label diterima atau terlambat. Cari pintu dengan nomor kamarmu sendiri: Pintu 07."
- **Saat membuka Pintu 07 (`[E] Buka Pintu Kamar`)**: "Pintu 07. Nomor kamar yang nyata, bukan label hasil."

#### Retakan 3: Kursi Kosong (`Kos_RetakanTiga`)
- **Pembuka (jika sudah memilih tawaran kerja sementara)**: "Kursi-kursi ini penuh, seolah semua orang menunggu aku menjelaskan pilihanku. Padahal kamar ini kosong."
- **Pembuka (jika belum memilih / condong pulang)**: "Kursi-kursi kosong ini rasanya seperti ruang tamu di rumah saat semua orang menanyakan kabar kerjaku."
- **Saat menyentuh kursi tambahan (`SM_Kursi_Jendela (1)` / `(2)`)**: "Kursi kosong biasa. Tidak ada yang duduk di sini menunggu jawabanku."
- **Petunjuk**: "Duduk di kursi dekat jendela, tempat biasa kamu menarik napas sambil membaca pesan Ibu."
- **Saat memilih kursi dekat jendela (`[E] Duduk`)**: "Tidak ada yang menghakimi di kamar ini. Ibu cuma menanyakan jadwal, bukan menuntutku sempurna."

---

### 4.8 Observasi Aktivitas Pemulihan (Diegetik)

- **Mandi (`SM_Shower`)**:
  1. "Air dingin mengenai bahu. Suara di kepala pelan-pelan ikut reda."
  2. "Satu jam yang cukup buat mengingatkan kalau badan juga perlu diurus, bukan cuma CV."
- **Duduk Tenang di Jendela (`SM_Kursi_Jendela`)**:
  1. "Angin sore masuk lewat celah jendela. Di luar, orang-orang tetap berjalan pelan tanpa tahu isi kepalaku."
  2. "Sejam tanpa menatap layar laptop. Mata terasa jauh lebih ringan."
  3. "Atap rumah sebelah mulai berganti warna. Waktu tetap berjalan, tapi rasanya tidak lagi mengejar."
- **Rapikan Meja (`SM_Meja`)**:
  1. "Kertas penolakan dilipat dan disingkirkan ke sudut. Permukaan meja kelihatan lagi."
  2. "Pulpen, map, dan catatan kembali sejajar. Paling tidak satu hal di kamar ini bisa kuatur."
- **Istirahat (`SM_Kasur`)**: "Rebahan sebentar tanpa memaksa langsung tidur. Tenaga pelan-pelan kembali."
- **Kemas Barang (`FinalPrep`)**: "Baju dan buku masuk tas satu per satu. Saatnya mengunci keputusan dan membalas Ibu."

---

### 4.9 Naskah 4 Epilog Final dan Layar Refleksi

#### Epilog 1A: Mulai dengan Batas (Studio Lajur)
> Pagi Hari 8 datang lebih tenang dari yang kubayangkan. Tiket bus masih tersimpan rapi di atas rak, tidak jadi terpakai. Semalam aku sudah mengirim surat konfirmasi ke Nara di Studio Lajur: aku menerima kontrak enam bulan mulai Hari 9, sekaligus menuliskan catatan batasku soal *(sisipan `decisionNote`: pendampingan untuk bagian di luar antarmuka / persetujuan tertulis bila ada lembur)*.
>
> Dita sudah membantu mengurus kunci kamar sementara di tempat sepupunya untuk bulan pertama, dan Ibu membalas singkat: *"Alhamdulillah, jaga makan dan tidurmu di sana, Ka."* Aku masih agak gugup menghadapi hari pertama kerja, dan tidak semua masalah keuangan selesai dalam semalam. Tapi kali ini aku mulai dengan syarat yang kubaca sendiri dan batas yang berani kuucapkan sejak awal.

#### Epilog 1B: Mulai dengan Batas (Koperasi Pijar)
> Pagi Hari 8, tas ranselku terisi laptop dan buku catatan uji. Aku membalas email Bagas di Koperasi Pijar untuk mengonfirmasi kontrak tiga bulan mulai Hari 9, lengkap dengan catatan batasku tentang *(sisipan `decisionNote`: ruang lingkup tugas dan pendampingan / kejelasan jam kerja dan persetujuan lembur)*.
>
> Kontrak tiga bulan memang belum menjamin segalanya, dan aku tahu suatu hari nanti aku tetap harus mengevaluasi langkah berikutnya. Tapi untuk pertama kalinya setelah delapan bulan, aku tidak melamar dengan rasa panik. Dita melambai dari depan Kamar 06 saat aku mengangkat kardus kecil ke motor, dan Ibu sudah tenang setelah kuberi tahu jadwal gajiku yang pertama.

#### Epilog 2: Pulang, Bukan Selesai (Pulang)
> Pagi Hari 8, aku mengunci pintu Kamar 07 untuk terakhir kalinya dan menyerahkan kunci ke penjaga kos. Di dalam tas bukan cuma pakaian, tetapi juga map portofolio berisi *(sisipan bukti: kartu proyek E0 yang siap dirapikan jadi E1 / E0 dan perbaikan antarmuka E1 / E0, E1, dan catatan uji E2)*.
>
> Di terminal, Ibu sudah menunggu sambil membawa kantong gorengan hangat. Di perjalanan pulang aku akhirnya bisa bilang tanpa rasa bersalah bahwa aku sedang memilih langkah berikutnya: *(sisipan `decisionNote`: menata ulang bukti proyek di rumah sebelum melamar lagi / menyusun jadwal lamaran yang lebih terbatas biar tidak habis tenaga)*. Pulang hari ini tidak menghapus apa yang sudah kupelajari di kamar kos itu. Aku cuma memberi diriku ruang untuk bernapas dan mulai lagi dengan kepala yang utuh.

#### Epilog 3: Kontrak yang Mengunci (Akses Prima)
> Semalam aku menyetujui tawaran Akses Prima tanpa pernah melihat wajah siapa pun di panggilan video. Pagi Hari 8, admin langsung mengirim alamat penempatan dan instruksi penyerahan ijazah asli sebagai syarat mulai kerja.
>
> Dalam dua minggu pertama, jadwal kerja melebar jauh melewati malam dan tugas harian berubah-ubah tanpa batas tertulis. Ketika aku bertanya soal gaji pokok yang dulu dijanjikan, pesan hanya dibalas dengan pengingat soal denda pengunduran diri. Memilih jalan cepat saat terdesak tidak membuat seseorang pantas diperlakukan seperti ini. Masih ada jalan keluar: mencatat setiap bukti percakapan, bercerita ke orang tepercaya seperti keluarga atau Dita, dan mencari pendampingan lewat kanal ketenagakerjaan resmi.

#### Layar Refleksi dan Informasi Bantuan
- **Ringkasan Perjalanan**: Menampilkan `Hari selesai`, `Bukti disiapkan (E0/E1/E2)`, `Perusahaan yang diverifikasi`, `Pilihan kontrak`, dan `Catatan keputusan`.
- **Catatan Penutup**: "SELA adalah pengalaman naratif tentang tekanan transisi kerja dan hak membaca syarat kerja secara sadar. Game ini bukan alat diagnosis medis maupun nasihat hukum."
- **Dukungan Nyata**: "Jika kamu sedang menghadapi tekanan berat atau syarat kerja yang merugikan, bicaralah dengan orang tepercaya, konselor kampus, tenaga kesehatan setempat, atau layanan resmi ketenagakerjaan di daerahmu."
