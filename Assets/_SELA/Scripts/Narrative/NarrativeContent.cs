using System;
using System.Collections.Generic;
using SELA.Core;

namespace SELA.Narrative
{
    public readonly struct PhoneMessageEntry
    {
        public int Day { get; }
        public string Speaker { get; }
        public string Text { get; }

        public PhoneMessageEntry(int day, string speaker, string text)
        {
            Day = day;
            Speaker = speaker;
            Text = text;
        }
    }

    public readonly struct WorkEmailEntry
    {
        public string Sender { get; }
        public string Subject { get; }
        public string Body { get; }
        public bool IsWarning { get; }
        public CompanyId? ActionCompany { get; }

        public WorkEmailEntry(string sender, string subject, string body, bool isWarning = false, CompanyId? actionCompany = null)
        {
            Sender = sender;
            Subject = subject;
            Body = body;
            IsWarning = isWarning;
            ActionCompany = actionCompany;
        }
    }

    public readonly struct VerificationAspectEntry
    {
        public string Label { get; }
        public string StatusTag { get; }
        public string Detail { get; }
        public bool IsRisky { get; }

        public VerificationAspectEntry(string label, string statusTag, string detail, bool isRisky = false)
        {
            Label = label;
            StatusTag = statusTag;
            Detail = detail;
            IsRisky = isRisky;
        }
    }

    public sealed class InterviewDialogue
    {
        readonly int firstQuestion;
        public DialogueSession Session { get; }

        internal InterviewDialogue(DialogueLine opening, DialogueLine correction, DialogueLine question1, DialogueLine question2)
        {
            firstQuestion = correction == null ? 1 : 2;
            Session = correction == null
                ? new DialogueSession(opening, question1, question2)
                : new DialogueSession(opening, correction, question1, question2);
        }

        public bool TryGetAnswers(out InterviewInput input)
        {
            input = default;
            if (!Session.IsComplete) return false;

            input.CorrectExaggeratedClaims = firstQuestion == 2 && Session.AnswerAt(1) == 0;
            input.Question1ChoiceIndex = Session.AnswerAt(firstQuestion);
            input.Question2ChoiceIndex = Session.AnswerAt(firstQuestion + 1);
            return true;
        }
    }

    public static class NarrativeContent
    {
        public static readonly DialogueLine MorningThought = new DialogueLine("Raka", "Kamar tinggal tujuh hari lagi. HP bunyi di meja, sepertinya dari Ibu.");
        public static readonly DialogueLine EvidenceThought = new DialogueLine("Raka", "Contoh sebelum dan sesudah formulirnya sudah rapi. Tinggal lampirkan di CV Builder.");
        public static readonly DialogueLine MotherGreeting = new DialogueLine("Ibu", "Pagi, Ka. Tiket bus pulang pagi tanggal 8 sudah Ibu beli, ya. Kalau kamu dapat kerja di sana, makan bulan pertama masih bisa Ibu bantu dulu. Jangan lupa sarapan.");
        public static readonly DialogueLine MotherMessage = new DialogueLine("Ibu", "Tiketnya tetap boleh dipakai, Ka. Pulang bukan berarti kalah, di rumah juga tetap bisa lanjut cari kerja. Kalau butuh ongkos tambahan, bilang ke Ibu.");
        public static readonly DialogueLine DitaMessage = new DialogueLine("Dita", "Pagi, Rak. Aku di Kamar 06 ya. Oh iya, tawaran kemarin masih berlaku: kalau kamu keterima kerja di sini, bulan pertama numpang dulu saja di tempat sepupuku sampai gajian.");

        public const string ReflectionDisclaimer = "SELA adalah pengalaman naratif tentang tekanan transisi kerja dan hak membaca syarat kerja secara sadar. Game ini bukan alat diagnosis medis maupun nasihat hukum.";
        public const string ReflectionSupport = "Jika kamu sedang menghadapi tekanan berat atau syarat kerja yang merugikan, bicaralah dengan orang tepercaya, konselor kampus, tenaga kesehatan setempat, atau layanan resmi ketenagakerjaan di daerahmu.";

        // --- Pesan Harian Ibu (Hari 1-7) ---

        static readonly string[] MotherDailyTexts =
        {
            "Pagi, Ka. Tiket bus pulang pagi tanggal 8 sudah Ibu beli, ya. Kalau kamu dapat kerja di sana, makan bulan pertama masih bisa Ibu bantu dulu. Jangan lupa sarapan.",
            "Di rumah lagi hujan terus, Ka. Pakaian di kos jangan ditumpuk nanti susah kering. Kalau minggu ini sibuk kirim lamaran, kabari Ibu kalau sempat saja.",
            "Tadi Bapak tanya kamu masih di kamar yang sama atau tidak. Ibu bilang sewa kosmu habis minggu ini. Pelan-pelan saja, Ka, yang penting tidur cukup.",
            "Kalau ada panggilan kerja, coba dibaca dulu suratnya baik-baik ya, Ka. Teman adikmu kemarin hampir kena potong gaji karena tidak baca syarat kontrak.",
            "Tiketnya tetap boleh dipakai, Ka. Pulang bukan berarti kalah, di rumah juga tetap bisa lanjut cari kerja. Kalau butuh ongkos tambahan, bilang ke Ibu.",
            "Besok sudah hari terakhir sewa kos, ya? Barang-barang besar seperti buku coba disusun dari sekarang biar tidak buru-buru.",
            "Pagi, Ka. Jadi besok naik bus pagi atau tetap tinggal di kota? Apa pun pilihanmu, kabari Ibu hari ini biar di rumah bisa siap-siap."
        };

        // --- Pesan Harian Dita (Hari 1-7) ---

        static readonly string[] DitaDailyTexts =
        {
            "Pagi, Rak. Aku di Kamar 06 ya. Oh iya, tawaran kemarin masih berlaku: kalau kamu keterima kerja di sini, bulan pertama numpang dulu saja di tempat sepupuku sampai gajian.",
            "Semalam lampu kamarmu masih nyala sampai agak malam. Kalau kepala mulai penat lihat layar, ketuk saja pintuku.",
            "Baru lihat lowongan Koperasi Pijar buka lagi. Kontraknya pendek sih, 3 bulan, tapi dulu temanku magang di sana katanya timnya rapi.",
            "Eh, kalau kamu dapat email atau WA dari Akses Prima, hati-hati ya. Kemarin di grup angkatan ada yang bahas mereka suka minta ijazah asli.",
            "Sudah Hari 5, Rak. Mau pilih kerja atau pulang, dua-duanya oke. Kalau mau bahas syarat tawaran bareng, mampir saja.",
            "Jangan lupa makan siang ya hari ini. Kalau masih bingung milih, coba tulis satu hal yang paling bikin kamu ragu.",
            "Hari terakhir di Kamar 07. Apa pun keputusanmu nanti malam, aku di seberang kalau butuh bantuan beres-beres."
        };

        public static List<PhoneMessageEntry> GetMotherMessages(GameState state)
        {
            var list = new List<PhoneMessageEntry>();
            int maxDay = state != null ? Math.Min(Math.Max(1, state.day), MotherDailyTexts.Length) : 1;
            for (int d = 1; d <= maxDay; d++)
            {
                string body = MotherDailyTexts[d - 1];
                if (d == 5 && state != null)
                {
                    if (state.offerChoice == OfferChoice.AksesPrima)
                        body += "\n\nKalau ada perusahaan minta tahan ijazah asli, mending dipikir ulang dulu, Ka.";
                    else if (state.HasSafeOffer)
                        body += "\n\nIbu ikut lega dengar sudah ada tawaran yang jelas. Cek lagi jam kerjanya ya.";
                    else
                        body += "\n\nTidak usah malu kalau belum ada panggilan. Ibu cuma tanya biar bisa jemput di terminal.";
                }
                list.Add(new PhoneMessageEntry(d, "Ibu", body));
            }
            return list;
        }

        public static List<PhoneMessageEntry> GetDitaMessages(GameState state)
        {
            var list = new List<PhoneMessageEntry>();
            int maxDay = state != null ? Math.Min(Math.Max(1, state.day), DitaDailyTexts.Length) : 1;
            for (int d = 1; d <= maxDay; d++)
                list.Add(new PhoneMessageEntry(d, "Dita", DitaDailyTexts[d - 1]));
            return list;
        }

        // --- Email Kotak Masuk Laptop ---

        public static List<WorkEmailEntry> GetWorkEmails(GameState state)
        {
            var emails = new List<WorkEmailEntry>();
            if (state == null) return emails;

            // Live application results first (newest on top)
            AppendApplicationEmail(emails, state.applicationB);
            AppendApplicationEmail(emails, state.applicationA);

            // Day 4 Akses Prima direct offer
            if (state.day >= 4)
            {
                emails.Add(new WorkEmailEntry(
                    "Admin Akses Prima",
                    "Tawaran Langsung: Koordinator Operasional Digital (Tanpa Interview)",
                    "Selamat Raka! Profil Anda terpilih untuk posisi langsung tanpa wawancara dengan potensi Rp 7.500.000/bulan. Konfirmasi sebelum kuota minggu ini ditutup. Mohon siapkan ijazah asli untuk verifikasi ikatan dinas 12 bulan.",
                    isWarning: true,
                    actionCompany: CompanyId.AksesPrima));
            }

            // Day 3 Koperasi Pijar opening
            if (state.day >= 3 && state.applicationB.status == ApplicationStatus.NotSent)
            {
                emails.Add(new WorkEmailEntry(
                    "KerjaLokal.id · Koperasi Pijar",
                    "Lowongan Dibuka: Staf Web Support & QA (Tutup Hari 5, 22:00)",
                    "Koperasi Pijar membuka posisi Staf Web Support & QA untuk kontrak awal 3 bulan (jam kerja 08:30-16:30). Membutuhkan bukti E1 dan catatan uji manual E2.",
                    isWarning: false,
                    actionCompany: CompanyId.KoperasiPijar));
            }

            // Day 1 Studio Lajur opening
            if (state.applicationA.status == ApplicationStatus.NotSent)
            {
                emails.Add(new WorkEmailEntry(
                    "KerjaLokal.id · Studio Lajur",
                    "Lowongan Aktif: Junior UI Assistant (Tutup Hari 3, 22:00)",
                    "Studio Lajur mencari Junior UI Assistant untuk merapikan antarmuka formulir klien dan pesan error (kontrak 6 bulan). Membutuhkan contoh perbaikan antarmuka E1.",
                    isWarning: false,
                    actionCompany: CompanyId.StudioLajur));
            }

            // Pre-game rejection context emails (no stat penalty)
            emails.Add(new WorkEmailEntry(
                "PT Sinar Karya Digital",
                "Pembaruan Status Lamaran (12 hari lalu)",
                "Terima kasih atas ketertarikan Anda. Saat ini kami memutuskan untuk melanjutkan proses dengan kandidat lain yang pengalamannya lebih sesuai."));

            emails.Add(new WorkEmailEntry(
                "Rekrutmen Nusa Tech",
                "Hasil Seleksi Administrasi (3 minggu lalu)",
                "Mohon maaf, lamaran Anda belum dapat kami proses ke tahap berikutnya karena keterbatasan portofolio yang dapat diverifikasi."));

            return emails;
        }

        static void AppendApplicationEmail(List<WorkEmailEntry> emails, ApplicationRecord app)
        {
            if (app == null || app.status == ApplicationStatus.NotSent) return;
            string companyName = ActivitySystem.GetCompanyName(app.company);
            string sender = app.company == CompanyId.StudioLajur ? "Nara · Studio Lajur" : "Bagas · Koperasi Pijar";

            switch (app.status)
            {
                case ApplicationStatus.Scheduled:
                    emails.Add(new WorkEmailEntry(
                        sender,
                        $"Undangan Wawancara · Hari {app.interviewDay}, {app.interviewHour:00}:00",
                        $"Halo Raka, lamaranmu di {companyName} sudah kami terima. Panggilan wawancara dijadwalkan pada Hari {app.interviewDay} pukul {app.interviewHour:00}:00 melalui aplikasi KerjaLokal.id.",
                        isWarning: false,
                        actionCompany: app.company));
                    break;

                case ApplicationStatus.Offered:
                    string offerBody = app.company == CompanyId.StudioLajur
                        ? "Halo Raka, terima kasih sudah berbagi contoh E1 tadi. Cara kamu menjelaskan perubahan label dan batas kemampuanmu cukup jelas. Kami kirimkan draf penawaran Junior UI Assistant (6 bulan, mulai Hari 9). Silakan tinjau di Map Tawaran."
                        : "Halo Raka, catatan pengujian manualmu sesuai dengan kebutuhan tim kami saat ini. Kami tawarkan kontrak Staf Web Support 3 bulan mulai Hari 9. Draf lengkapnya sudah bisa kamu baca di Map Tawaran.";
                    emails.Add(new WorkEmailEntry(
                        sender,
                        $"Draf Penawaran Kerja · {companyName}",
                        offerBody,
                        isWarning: false,
                        actionCompany: app.company));
                    break;

                case ApplicationStatus.Rejected:
                    string rejBody;
                    if (app.missedInterview)
                        rejBody = "Halo Raka, jadwal panggilan pukul 13:00 tadi sudah lewat tanpa konfirmasi kehadiran. Sesuai prosedur, proses lamaran kami tutup untuk periode ini.";
                    else if (app.HasUncorrectedExaggeration)
                        rejBody = "Terima kasih sudah hadir, Raka. Saat diskusi tadi ada beberapa klaim di CV yang tidak cocok dengan bukti yang bisa kamu jelaskan. Untuk saat ini kami belum bisa melanjutkan prosesmu.";
                    else
                        rejBody = "Terima kasih waktunya, Raka. Kami butuh contoh bukti kerja yang lebih konkret untuk memastikan kamu siap dengan tugas hariannya. Kami belum bisa melanjutkan ke tahap penawaran.";
                    emails.Add(new WorkEmailEntry(
                        sender,
                        $"Hasil Seleksi · {companyName}",
                        rejBody,
                        isWarning: true,
                        actionCompany: app.company));
                    break;
            }
        }

        // --- Verifikasi 4 Aspek Perusahaan ---

        public static VerificationAspectEntry[] GetVerificationAspects(CompanyId company)
        {
            switch (company)
            {
                case CompanyId.StudioLajur:
                    return new[]
                    {
                        new VerificationAspectEntry("Tugas", "Jelas", "Fokus pada layout antarmuka, komponen formulir, dan revisi teks error. Bagian server dikerjakan tim backend terpisah."),
                        new VerificationAspectEntry("Kompensasi", "Jelas", "Rp 4.800.000/bulan dibayar tiap tanggal 28, termasuk BPJS setelah bulan pertama. Kontrak 6 bulan."),
                        new VerificationAspectEntry("Jam kerja", "Perlu ditanyakan", "Senin-Jumat 09:00-17:30, kadang ada lembur menjelang tenggat klien. Mekanisme izin lembur perlu ditegaskan di surat konfirmasi."),
                        new VerificationAspectEntry("Dokumen", "Jelas", "Hanya meminta salinan KTP dan ijazah dalam bentuk PDF, tidak menahan dokumen asli.")
                    };

                case CompanyId.KoperasiPijar:
                    return new[]
                    {
                        new VerificationAspectEntry("Tugas", "Jelas", "Lingkup tugas terbatas dan didampingi langsung oleh Bagas. Cocok untuk membangun jam terbang QA dan antarmuka."),
                        new VerificationAspectEntry("Kompensasi", "Jelas", "Rp 4.100.000/bulan dibayar tanggal 25. Transparan, namun kontrak awal 3 bulan bergantung evaluasi anggaran koperasi."),
                        new VerificationAspectEntry("Jam kerja", "Jelas", "Senin-Jumat 08:30-16:30, jarang lembur karena mengikuti jam layanan anggota."),
                        new VerificationAspectEntry("Dokumen", "Jelas", "Hanya fotokopi identitas dan nomor rekening; tidak menahan dokumen pribadi apa pun.")
                    };

                case CompanyId.AksesPrima:
                default:
                    return new[]
                    {
                        new VerificationAspectEntry("Tugas", "Berisiko", "Admin menghindari rincian pekerjaan harian dan menolak panggilan video. Hanya menyebut operasional lapangan sesuai arahan.", isRisky: true),
                        new VerificationAspectEntry("Kompensasi", "Berisiko", "Angka Rp 7.500.000 hanya potensi maksimal jika target tercapai; gaji pokok tidak dicantumkan tertulis.", isRisky: true),
                        new VerificationAspectEntry("Jam kerja", "Berisiko", "Wajib siap dihubungi di luar jam kerja tanpa ketentuan upah lembur.", isRisky: true),
                        new VerificationAspectEntry("Dokumen", "Berisiko", "Mewajibkan penyerahan ijazah asli selama 12 bulan sebagai jaminan loyalitas, dengan penalti Rp 15.000.000 jika mundur.", isRisky: true)
                    };
            }
        }

        // --- Dialog Interview (Nara & Bagas) ---

        static readonly DialogueLine NaraOpening = new DialogueLine("Nara", "Halo, Raka. Saya Nara dari Studio Lajur. Kita bahas contoh formulir dan cara kamu bekerja.");
        static readonly DialogueLine NaraQuestion1 = new DialogueLine("Nara", "Di formulir itu, apa yang kamu ubah dan bagaimana kamu memeriksanya?",
            new DialogueChoice("Saya ubah label dan pesan kesalahan. Di E1 terlihat bedanya sebelum dan sesudah saya coba."),
            new DialogueChoice("Labelnya perlu lebih spesifik. Saya cek lagi apakah orang bisa mengerti maksudnya."),
            new DialogueChoice("Saya berhasil mengirim formulir sekali. Menurut saya itu sudah cukup."));

        static readonly DialogueLine NaraQuestion2 = new DialogueLine("Nara", "Kalau ada bagian pekerjaan yang belum kamu kuasai, apa yang kamu lakukan?",
            new DialogueChoice("Saya jelaskan dulu bagian yang bisa saya kerjakan sendiri, lalu minta pendampingan untuk bagian baru."),
            new DialogueChoice("Boleh lihat satu contoh tugasnya sebelum saya memperkirakan apa yang perlu saya pelajari?"),
            new DialogueChoice("Saya terima semua tugas dulu. Kalau perlu bantuan, saya bahas setelah tenggat."));

        static readonly DialogueLine BagasOpening = new DialogueLine("Bagas", "Siang, Raka. Saya Bagas dari Koperasi Pijar. Kita mulai dari catatan uji formulirmu.");
        static readonly DialogueLine BagasQuestion1 = new DialogueLine("Bagas", "Dari pengujian formulir itu, apa yang bisa kamu simpulkan?",
            new DialogueChoice("Di E2 saya catat kolom kosong, format salah, dan data valid. Kesimpulannya terbatas pada tiga kasus itu."),
            new DialogueChoice("Kalau formulirnya diperbaiki lagi, hasilnya perlu dicek ulang."),
            new DialogueChoice("Data valid berhasil dikirim, jadi formulirnya siap untuk semua kondisi."));

        static readonly DialogueLine BagasQuestion2 = new DialogueLine("Bagas", "Kalau beberapa laporan soal formulir masuk bersamaan, kamu mulai dari mana?",
            new DialogueChoice("Saya pastikan prioritas dan lingkupnya dulu, lalu cek apakah perubahan berdampak pada alur lain."),
            new DialogueChoice("Saya minta satu contoh laporan yang paling mendesak."),
            new DialogueChoice("Saya langsung ubah formulir sesuai urutan laporan masuk."));

        static readonly DialogueLine Correction = new DialogueLine("Raka", "Ada klaim di CV yang melebih-lebihkan pengalamanku. Perlu kuluruskan sekarang?",
            new DialogueChoice("Saya mau meluruskan CV saya. Saya membantu antarmuka dan menguji formulir secara manual, sebatas kasus yang saya catat."),
            new DialogueChoice("Langsung ke pertanyaan saja."));

        public static InterviewDialogue StartInterview(ApplicationRecord application)
        {
            var correction = application.SnapshotHasExaggeration ? Correction : null;
            switch (application.company)
            {
                case CompanyId.StudioLajur:
                    return new InterviewDialogue(NaraOpening, correction, NaraQuestion1, NaraQuestion2);
                case CompanyId.KoperasiPijar:
                    return new InterviewDialogue(BagasOpening, correction, BagasQuestion1, BagasQuestion2);
                default:
                    throw new ArgumentOutOfRangeException(nameof(application));
            }
        }

        // --- Dialog Tatap Muka Dita (Kamar 06) ---

        static readonly DialogueLine DitaAtDoor = new DialogueLine("Dita", "Eh, Rak. Masuk saja. Dari pagi aku dengar kipas kamarmu muter terus. Lagi beresin CV?");
        static readonly DialogueLine DitaReply = new DialogueLine("Dita", "Masih pengin duduk di sini sebentar, Rak? Santai saja, aku lagi kerjain laporan ringan kok.");
        static readonly DialogueLine DitaCheckIn = new DialogueLine("Raka", "Aku mau mulai dari mana?",
            new DialogueChoice("Iya, tapi rasanya proyek kampus kemarin kurang kuat buat dikirim.",
                new DialogueLine("Dita", "Bagian formulir itu kan bagian yang kamu kerjakan sendiri? Yang server memang dibantu Arman. Tulis saja apa adanya. Orangnya beda, hasil kerjamu tetap ada.")),
            new DialogueChoice("Jujur kepalaku penuh. Boleh duduk sebentar tanpa bahas lowongan dulu?",
                new DialogueLine("Dita", "Boleh banget. Maaf ya, aku tadi langsung nanya CV lagi. Cerita aja, Rak, mau aku bikinin teh?")));

        // Legacy overload preserved for existing unit tests
        public static DialogueSession StartDitaConversation(bool alreadyTalkedToday)
        {
            return alreadyTalkedToday
                ? new DialogueSession(DitaReply)
                : new DialogueSession(DitaAtDoor, DitaCheckIn);
        }

        // Context-aware dynamic Dita conversation following Docs/NASKAH.md §4.3
        public static DialogueSession StartDitaConversation(GameState state)
        {
            if (state == null) return StartDitaConversation(false);
            if (state.ditaCalledToday) return new DialogueSession(DitaReply);

            // Skenario 5: Hari 7 / Menjelang Keputusan Akhir
            if (state.day >= GameState.MaxDay)
            {
                return new DialogueSession(
                    new DialogueLine("Dita", "Besok pagi sewa kamarmu habis. Sudah kebayang mau balas apa ke Ibu?"),
                    new DialogueLine("Raka", "Pilih tanggapan:",
                        new DialogueChoice("Sepertinya aku bertahan di kota dan ambil tawaran yang paling jelas.",
                            new DialogueLine("Dita", "Sip. Tempat sepupuku sudah aman buat bulan pertama. Pastikan kamu kirim konfirmasi batas kerjanya dulu ya.")),
                        new DialogueChoice("Aku pikir lebih masuk akal pulang dulu, bawa portofolio yang sudah rapi.",
                            new DialogueLine("Dita", "Keputusan yang matang, Rak. Pulang sambil bawa bahan kerja yang jelas itu jauh lebih sehat daripada memaksakan diri di sini sampai habis."))));
            }

            // Skenario 2: Menjelang Interview Hari Ini (13:00)
            if (state.HasScheduledInterviewOn(state.day, out _) && state.currentHour <= GameState.InterviewHour)
            {
                return new DialogueSession(
                    new DialogueLine("Dita", "Kamu ada panggilan wawancara siang ini, ya? Kelihatan dari mukamu yang tegang banget."),
                    new DialogueLine("Raka", "Pilih tanggapan:",
                        new DialogueChoice("Takut ditanya bagian yang bukan aku yang kerjakan.",
                            new DialogueLine("Dita", "Justru lebih aman kalau kamu bilang dari awal bagian mana yang kamu pegang. Perusahaan yang sehat lebih suka orang yang tahu batasnya daripada nekat bilang bisa semua.")),
                        new DialogueChoice("Aku cuma takut hasilnya gagal lagi kayak delapan bulan kemarin.",
                            new DialogueLine("Dita", "Wajar takut, Rak. Tapi wawancara hari ini beda sama email penolakan kemarin, sekarang kamu bawa bukti kerjamu sendiri."))));
            }

            // Skenario 3: Baru Saja Ditolak / Interview Terlewat
            bool hasRejection = state.applicationA.status == ApplicationStatus.Rejected ||
                                state.applicationB.status == ApplicationStatus.Rejected;
            if (hasRejection && !state.HasSafeOffer)
            {
                return new DialogueSession(
                    new DialogueLine("Dita", "Dari langkahmu aku nebak hasilnya belum sesuai harapan, ya? Duduk dulu, Rak."),
                    new DialogueLine("Raka", "Pilih tanggapan:",
                        new DialogueChoice("Iya, tidak lanjut. Rasanya percuma kemarin aku rapikan papan bukti.",
                            new DialogueLine("Dita", "Bukti itu tidak ikut hilang cuma karena satu perusahaan bilang tidak. Kamu masih punya pilihan lain, termasuk pulang dulu dan lanjut dari rumah dengan kepala lebih tenang.")),
                        new DialogueChoice("Aku cuma capek harus mulai ulang dari awal terus.",
                            new DialogueLine("Dita", "Istirahat dulu hari ini. Tidak semua hal harus kamu bereskan sebelum malam."))));
            }

            // Skenario 4: Hari 4+ (Akses Prima masuk / sudah ada tawaran kerja)
            if (state.day >= 4 || state.HasSafeOffer)
            {
                return new DialogueSession(
                    new DialogueLine("Dita", "Gimana tawaran yang masuk? Sudah kamu bandingkan isinya satu-satu?"),
                    new DialogueLine("Raka", "Pilih tanggapan:",
                        new DialogueChoice("Akses Prima gajinya besar dan tidak perlu wawancara. Agak menggoda.",
                            new DialogueLine("Dita", "Coba kamu baca bagian kontrak yang paling pengin kamu lewati. Kalau mereka minta tahan ijazah asli dan tidak mau jelaskan tugasnya, itu bukan jalan pintas, itu jerat.")),
                        new DialogueChoice("Sudah ada tawaran resmi, tapi aku takut nanti tidak sanggup pegang bagian yang baru.",
                            new DialogueLine("Dita", "Tulis saja di catatan konfirmasimu sebelum terima. Minta batas tugas yang jelas dan pendampingan di bulan pertama. Biar sama-sama enak dari awal."))));
            }

            // Skenario 1: Awal Minggu
            return StartDitaConversation(false);
        }

        // --- Observasi Aktivitas Pemulihan (Diegetik) ---

        static readonly string[] ShowerObs =
        {
            "Mandi · 1 jam\nAir dingin mengenai bahu. Suara di kepala pelan-pelan ikut reda.",
            "Mandi · 1 jam\nSatu jam yang cukup buat mengingatkan kalau badan juga perlu diurus, bukan cuma CV."
        };

        static readonly string[] SitObs =
        {
            "Duduk di jendela · 1 jam\nAngin sore masuk lewat celah jendela. Di luar, orang-orang tetap berjalan pelan.",
            "Duduk di jendela · 1 jam\nSejam tanpa menatap layar laptop. Mata terasa jauh lebih ringan.",
            "Duduk di jendela · 1 jam\nAtap rumah sebelah mulai berganti warna. Waktu tetap berjalan, tapi tidak lagi mengejar."
        };

        static readonly string[] TidyObs =
        {
            "Merapikan meja · 1 jam\nKertas penolakan dilipat dan disingkirkan ke sudut. Permukaan meja kelihatan lagi.",
            "Merapikan meja · 1 jam\nPulpen, map, dan catatan kembali sejajar. Paling tidak satu hal di kamar ini bisa kuatur."
        };

        public static string GetRecoveryObservation(ActivityType type, int seenCount)
        {
            int idx = Math.Max(0, seenCount);
            switch (type)
            {
                case ActivityType.Shower: return ShowerObs[idx % ShowerObs.Length];
                case ActivityType.SitWithoutScreen: return SitObs[idx % SitObs.Length];
                case ActivityType.TidyDesk: return TidyObs[idx % TidyObs.Length];
                case ActivityType.Rest: return "Istirahat · 2 jam\nRebahan sebentar tanpa memaksa langsung tidur. Tenaga pelan-pelan kembali.";
                case ActivityType.FinalPrep: return "Kemas barang · 2 jam\nBaju dan buku masuk tas satu per satu. Saatnya mengunci keputusan dan membalas Ibu.";
                default: return "";
            }
        }

        // --- Naskah Retakan Ruang 1, 2, dan 3 ---

        public static string GetRiftTitle(int riftIndex)
        {
            switch (riftIndex)
            {
                case 1: return "Retakan 1 · Meja yang Menjauh";
                case 2: return "Retakan 2 · Pintu Bernama";
                case 3: return "Retakan 3 · Kursi Kosong";
                default: return $"Retakan {riftIndex}";
            }
        }

        public static string GetRiftOpening(int riftIndex, GameState state)
        {
            switch (riftIndex)
            {
                case 1:
                    return state != null && state.hasE1
                        ? "Padahal contoh kerjaku sudah ada di papan, tapi tetap saja meja itu terasa makin menjauh."
                        : "Kamar memanjang sendiri. Meja terasa jauh sekali, dan kertas penolakan berceceran di lantai.";
                case 2:
                    return state != null && state.HasSafeOffer
                        ? "Tawaran sudah masuk, tapi kepala masih ribut takut salah pilih. Lorong ini jadi terasa asing."
                        : "Lorong berubah. Di depan cuma ada pintu bertuliskan DITERIMA dan TERLAMBAT, tapi mana kamarku?";
                case 3:
                    return state != null && state.offerChoice != OfferChoice.None
                        ? "Kursi-kursi ini penuh, seolah semua orang menunggu aku menjelaskan pilihanku. Padahal kamar ini kosong."
                        : "Kursi-kursi kosong ini rasanya seperti ruang tamu di rumah saat semua orang menanyakan kabar kerjaku.";
                default:
                    return "Ruangan terasa asing. Cari benda jangkar untuk menenangkan diri.";
            }
        }

        public static string GetRiftHint(int riftIndex)
        {
            switch (riftIndex)
            {
                case 1: return "Petunjuk: Berjalan pelan sampai ke ujung ruangan, lalu pegang meja belajar [E].";
                case 2: return "Petunjuk: Abaikan label DITERIMA atau TERLAMBAT. Cari dan buka pintu kamarmu sendiri: Pintu 07.";
                case 3: return "Petunjuk: Duduk di kursi dekat jendela, tempat biasa kamu menarik napas sambil membaca pesan Ibu.";
                default: return "Petunjuk: Cari benda jangkar yang nyata di ruangan ini.";
            }
        }

        public static string GetRiftWrongTargetLine(int riftIndex, int variant)
        {
            if (riftIndex == 2)
            {
                return variant == 0
                    ? "Terkunci. Label 'Diterima' ini kosong di baliknya. Ini bukan kamarku."
                    : "Terkunci rapat. Aku cuma melihat tulisan 'Terlambat', bukan nomor kamar.";
            }
            if (riftIndex == 3)
                return "Kursi kosong biasa. Tidak ada yang duduk di sini menunggu jawabanku.";
            return "Bukan ini. Cari benda yang benar-benar bagian dari kamarmu.";
        }

        public static string GetRiftAnchorCaption(int riftIndex)
        {
            switch (riftIndex)
            {
                case 1: return "Kayunya dingin dan nyata. Kertas-kertas ini tidak menghapus apa yang sudah kukerjakan.";
                case 2: return "Pintu 07. Nomor kamar yang nyata, bukan label hasil.";
                case 3: return "Tidak ada yang menghakimi di kamar ini. Ibu cuma menanyakan jadwal, bukan menuntutku sempurna.";
                default: return "Napas mulai pelan lagi. Kamar kembali seperti biasa.";
            }
        }

        // --- 4 Naskah Epilog Final ---

        public static string GetEpilogueTitle(GameState state)
        {
            if (state == null) return "Epilog";
            switch (state.ending)
            {
                case EndingType.MulaiDenganBatas:
                    return state.offerChoice == OfferChoice.StudioLajur
                        ? "Mulai dengan Batas · Studio Lajur"
                        : "Mulai dengan Batas · Koperasi Pijar";
                case EndingType.KontrakYangMengunci:
                    return "Kontrak yang Mengunci · Akses Prima";
                default:
                    return "Pulang, Bukan Selesai";
            }
        }

        public static string GetEpilogueBody(GameState state)
        {
            if (state == null) return "";

            if (state.ending == EndingType.MulaiDenganBatas && state.offerChoice == OfferChoice.StudioLajur)
            {
                string noteText = state.decisionNote == DecisionNoteType.WorkOvertimeApproval
                    ? "persetujuan tertulis bila ada lembur"
                    : "pendampingan untuk bagian di luar antarmuka";
                return
                    $"Pagi Hari 8 datang lebih tenang dari yang kubayangkan. Tiket bus masih tersimpan rapi di atas rak, tidak jadi terpakai. Semalam aku sudah mengirim surat konfirmasi ke Nara di Studio Lajur: aku menerima kontrak enam bulan mulai Hari 9, sekaligus menuliskan catatan batasku soal {noteText}.\n\n" +
                    "Dita sudah membantu mengurus kunci kamar sementara di tempat sepupunya untuk bulan pertama, dan Ibu membalas singkat: \"Alhamdulillah, jaga makan dan tidurmu di sana, Ka.\" Aku masih agak gugup menghadapi hari pertama kerja, dan tidak semua masalah keuangan selesai dalam semalam. Tapi kali ini aku mulai dengan syarat yang kubaca sendiri dan batas yang berani kuucapkan sejak awal.";
            }

            if (state.ending == EndingType.MulaiDenganBatas && state.offerChoice == OfferChoice.KoperasiPijar)
            {
                string noteText = state.decisionNote == DecisionNoteType.WorkOvertimeApproval
                    ? "kejelasan jam kerja dan persetujuan lembur"
                    : "ruang lingkup tugas dan pendampingan";
                return
                    $"Pagi Hari 8, tas ranselku terisi laptop dan buku catatan uji. Aku membalas email Bagas di Koperasi Pijar untuk mengonfirmasi kontrak tiga bulan mulai Hari 9, lengkap dengan catatan batasku tentang {noteText}.\n\n" +
                    "Kontrak tiga bulan memang belum menjamin segalanya, dan aku tahu suatu hari nanti aku tetap harus mengevaluasi langkah berikutnya. Tapi untuk pertama kalinya setelah delapan bulan, aku tidak melamar dengan rasa panik. Dita melambai dari depan Kamar 06 saat aku mengangkat kardus kecil ke motor, dan Ibu sudah tenang setelah kuberi tahu jadwal gajiku yang pertama.";
            }

            if (state.ending == EndingType.KontrakYangMengunci)
            {
                return
                    "Semalam aku menyetujui tawaran Akses Prima tanpa pernah melihat wajah siapa pun di panggilan video. Pagi Hari 8, admin langsung mengirim alamat penempatan dan instruksi penyerahan ijazah asli sebagai syarat mulai kerja.\n\n" +
                    "Dalam dua minggu pertama, jadwal kerja melebar jauh melewati malam dan tugas harian berubah-ubah tanpa batas tertulis. Ketika aku bertanya soal gaji pokok yang dulu dijanjikan, pesan hanya dibalas dengan pengingat soal denda pengunduran diri. Memilih jalan cepat saat terdesak tidak membuat seseorang pantas diperlakukan seperti ini. Masih ada jalan keluar: mencatat setiap bukti percakapan, bercerita ke orang tepercaya seperti keluarga atau Dita, dan mencari pendampingan lewat kanal ketenagakerjaan resmi.";
            }

            string evidenceInsert;
            if (state.hasE1 && state.hasE2)
                evidenceInsert = "E0, perbaikan antarmuka E1, dan catatan uji E2";
            else if (state.hasE1)
                evidenceInsert = "E0 dan perbaikan antarmuka E1";
            else
                evidenceInsert = "kartu proyek E0 yang siap dirapikan jadi E1";

            string homePlan = state.decisionNote == DecisionNoteType.HomeLimitedSchedule
                ? "menyusun jadwal lamaran yang lebih terbatas biar tidak habis tenaga"
                : "menata ulang bukti proyek di rumah sebelum melamar lagi";

            return
                $"Pagi Hari 8, aku mengunci pintu Kamar 07 untuk terakhir kalinya dan menyerahkan kunci ke penjaga kos. Di dalam tas bukan cuma pakaian, tetapi juga map portofolio berisi {evidenceInsert}.\n\n" +
                $"Di terminal, Ibu sudah menunggu sambil membawa kantong gorengan hangat. Di perjalanan pulang aku akhirnya bisa bilang tanpa rasa bersalah bahwa aku sedang memilih langkah berikutnya: {homePlan}. Pulang hari ini tidak menghapus apa yang sudah kupelajari di kamar kos itu. Aku cuma memberi diriku ruang untuk bernapas dan mulai lagi dengan kepala yang utuh.";
        }
    }
}
