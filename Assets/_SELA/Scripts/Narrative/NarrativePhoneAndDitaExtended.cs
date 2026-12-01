using System;
using System.Collections.Generic;
using SELA.Core;

namespace SELA.Narrative
{
    public readonly struct PhoneChatBubble
    {
        public int Day { get; }
        public string Speaker { get; }
        public string Text { get; }
        public string TimeLabel { get; }
        public bool IsRaka { get; }

        public PhoneChatBubble(int day, string speaker, string text, string timeLabel, bool isRaka)
        {
            Day = day;
            Speaker = speaker;
            Text = text;
            TimeLabel = timeLabel;
            IsRaka = isRaka;
        }
    }

    public readonly struct PhoneQuickReplyOption
    {
        public string ReplyKey { get; }
        public string RakaText { get; }
        public string ContactReply { get; }
        public string ThoughtAfter { get; }

        public PhoneQuickReplyOption(string replyKey, string rakaText, string contactReply, string thoughtAfter = null)
        {
            ReplyKey = replyKey;
            RakaText = rakaText;
            ContactReply = contactReply;
            ThoughtAfter = thoughtAfter;
        }
    }

    /// <summary>
    /// Expanded 4-contact interactive phone chat system (Ibu, Dita, Arman, Pak Hendi)
    /// with day-by-day + event-driven messages, contextual quick replies, and persistent 2-way history.
    /// </summary>
    public static class PhoneChatContent
    {
        public static string GetContactDisplayName(PhoneContact contact) => contact switch
        {
            PhoneContact.Mother => "Ibu",
            PhoneContact.Dita => "Dita · Kamar 06",
            PhoneContact.Arman => "Arman",
            PhoneContact.Landlord => "Pak Hendi (Kos)",
            _ => "Kontak"
        };

        public static string GetContactShortName(PhoneContact contact) => contact switch
        {
            PhoneContact.Mother => "Ibu",
            PhoneContact.Dita => "Dita",
            PhoneContact.Arman => "Arman",
            PhoneContact.Landlord => "Pak Hendi",
            _ => "Kontak"
        };

        public static string GetContactStatusText(GameState state, PhoneContact contact, bool isTyping = false)
        {
            if (isTyping) return "sedang mengetik...";
            int hour = state != null ? state.currentHour : 8;
            return contact switch
            {
                PhoneContact.Mother => hour < 12 ? "Aktif pagi ini" : hour < 18 ? "Aktif siang ini" : "Aktif malam ini",
                PhoneContact.Dita => hour >= GameState.DitaCutoffHour ? "Terakhir dilihat 20:45" : "Online · Kamar 06",
                PhoneContact.Arman => hour < 18 ? "Aktif · Kantor" : "Online",
                PhoneContact.Landlord => "Pengurus Kos",
                _ => "Aktif"
            };
        }

        public static int GetLatestDayForContact(GameState state, PhoneContact contact)
        {
            int d = state != null ? Math.Clamp(state.day, 1, GameState.MaxDay) : 1;
            switch (contact)
            {
                case PhoneContact.Mother:
                case PhoneContact.Dita:
                    return d;
                case PhoneContact.Arman:
                    if (d >= 6) return 6;
                    if (d >= 4) return 4;
                    if (d >= 2) return 2;
                    return 1;
                case PhoneContact.Landlord:
                    if (d >= 7) return 7;
                    if (d >= 5) return 5;
                    if (d >= 3) return 3;
                    return 1;
                default:
                    return 1;
            }
        }

        public static bool HasUnread(GameState state, PhoneContact contact)
        {
            if (state == null) return false;
            int latestDay = GetLatestDayForContact(state, contact);
            return !state.IsPhoneMessageRead(contact, latestDay);
        }

        public static int GetUnreadCount(GameState state)
        {
            if (state == null) return 0;
            int count = 0;
            if (HasUnread(state, PhoneContact.Mother)) count++;
            if (HasUnread(state, PhoneContact.Dita)) count++;
            if (HasUnread(state, PhoneContact.Arman)) count++;
            if (HasUnread(state, PhoneContact.Landlord)) count++;
            return count;
        }

        public static List<PhoneMessageEntry> GetArmanMessages(GameState state)
        {
            var list = new List<PhoneMessageEntry>();
            int d = state != null ? Math.Clamp(state.day, 1, GameState.MaxDay) : 1;

            list.Add(new PhoneMessageEntry(1, "Arman",
                "Ka, tadi aku cek repo tugas akhir kita. Bagian antarmuka formulir sama pesan errornya memang kamu yang rapihin dari awal, aku cuma bantu endpoint server. Pakai saja buat portofolio E0."));

            if (d >= 2)
            {
                string d2 = state != null && state.hasE1
                    ? "Mantap, E1 sudah rapi tuh. Kalau mau bikin catatan uji manual (E2), tulis 3 kasus jelas aja: kolom kosong, format salah, sama input valid. QA suka yang rapi begitu."
                    : "Kalau lagi rapihin contoh UI buat lamaran, bikin perbandingan sebelum-sesudah aja, Ka. Biasanya recruiter lebih gampang lihat cara mikirmu daripada cuma screenshot jadi.";
                list.Add(new PhoneMessageEntry(2, "Arman", d2));
            }

            if (d >= 4)
            {
                list.Add(new PhoneMessageEntry(4, "Arman",
                    "Eh Ka, kemarin di grup alumni ada yang share soal Akses Prima. Katanya nawarin gaji gede tanpa interview, tapi ujungnya minta tahan ijazah asli 12 bulan. Hati-hati ya kalau masuk emailmu."));
            }

            if (d >= 6)
            {
                string d6 = state != null && state.HasSafeOffer
                    ? "Keren Ka sudah ada tawaran masuk! Jangan lupa cek jam kerja sama aturan lembur tertulis sebelum tanda tangan ya. Semangat minggu terakhir kos!"
                    : "Gimana progres minggu ini, Ka? Mau lanjut di kota atau pulang dulu buat ambil napas, kabarin aja. Kalau butuh referensi proyek kampus, nomorku selalu aktif.";
                list.Add(new PhoneMessageEntry(6, "Arman", d6));
            }

            return list;
        }

        public static List<PhoneMessageEntry> GetLandlordMessages(GameState state)
        {
            var list = new List<PhoneMessageEntry>();
            int d = state != null ? Math.Clamp(state.day, 1, GameState.MaxDay) : 1;

            list.Add(new PhoneMessageEntry(1, "Pak Hendi",
                "Selamat pagi Mas Raka. Sekadar mengingatkan sewa Kamar 07 berakhir Hari 7 ya. Kalau ada rencana perpanjang atau mau keluar tanggal 8, kabari Bapak paling lambat Hari 7 malam."));

            if (d >= 3)
            {
                list.Add(new PhoneMessageEntry(3, "Pak Hendi",
                    "Siang Mas, pompa air belakang sudah beres diperbaiki. Kalau keran kamar mandi sempat pelan, sekarang sudah normal lagi."));
            }

            if (d >= 5)
            {
                string d5 = state != null && state.HasSafeOffer
                    ? "Sore Mas Raka. Tinggal 2 hari lagi masa sewa kamar. Kalau jadi kerja di sini dan mau pindah tempat, nanti kunci bisa dititip di meja depan ya."
                    : "Sore Mas Raka, sewa kamar tinggal 2 hari lagi. Tidak perlu buru-buru hari ini, cukup kabari Bapak sebelum tanggal 8 pagi biar jadwal bersih-bersih kamar bisa diatur.";
                list.Add(new PhoneMessageEntry(5, "Pak Hendi", d5));
            }

            if (d >= 7)
            {
                list.Add(new PhoneMessageEntry(7, "Pak Hendi",
                    "Pagi Mas Raka. Hari ini hari terakhir sewa Kamar 07. Besok pagi kunci bisa ditaruh di kotak pos depan sebelum pukul 10:00. Semoga lancar langkah selanjutnya ya, Mas."));
            }

            return list;
        }

        public static List<PhoneChatBubble> GetTimeline(GameState state, PhoneContact contact)
        {
            var result = new List<PhoneChatBubble>();
            if (state == null) return result;

            List<PhoneMessageEntry> incoming = contact switch
            {
                PhoneContact.Mother => NarrativeContent.GetMotherMessages(state),
                PhoneContact.Dita => NarrativeContent.GetDitaMessages(state),
                PhoneContact.Arman => GetArmanMessages(state),
                PhoneContact.Landlord => GetLandlordMessages(state),
                _ => new List<PhoneMessageEntry>()
            };

            string contactLabel = GetContactShortName(contact);

            // Group incoming messages + persistent player replies by day chronologically
            for (int i = 0; i < incoming.Count; i++)
            {
                var m = incoming[i];
                string stamp = contact switch
                {
                    PhoneContact.Mother => $"H{m.Day} · 08:15",
                    PhoneContact.Dita => $"H{m.Day} · 08:40",
                    PhoneContact.Arman => $"H{m.Day} · 09:20",
                    PhoneContact.Landlord => $"H{m.Day} · 08:05",
                    _ => $"Hari {m.Day}"
                };
                result.Add(new PhoneChatBubble(m.Day, contactLabel, m.Text, stamp, isRaka: false));

                // Inject reactive event message from Ibu/Dita on current day if applicable
                if (m.Day == state.day)
                    AppendReactiveEventBubble(result, state, contact);

                // Append any Raka replies & contact follow-ups recorded on that day
                if (state.phoneChatReplies != null)
                {
                    for (int r = 0; r < state.phoneChatReplies.Count; r++)
                    {
                        var rec = state.phoneChatReplies[r];
                        if (rec.contact != contact || rec.day != m.Day) continue;
                        string rStamp = string.IsNullOrEmpty(rec.sentTime) ? $"H{rec.day}" : $"H{rec.day} · {rec.sentTime} ✓✓";
                        result.Add(new PhoneChatBubble(rec.day, "Raka", rec.rakaText, rStamp, isRaka: true));
                        if (!string.IsNullOrWhiteSpace(rec.contactReply))
                            result.Add(new PhoneChatBubble(rec.day, contactLabel, rec.contactReply, $"H{rec.day} · {rec.sentTime}", isRaka: false));
                    }
                }
            }

            // Include any replies made on a day that did not have a new incoming message (e.g., Arman on Day 3 or 5)
            if (state.phoneChatReplies != null)
            {
                for (int r = 0; r < state.phoneChatReplies.Count; r++)
                {
                    var rec = state.phoneChatReplies[r];
                    if (rec.contact != contact) continue;
                    bool alreadyIncluded = false;
                    for (int i = 0; i < incoming.Count; i++)
                        if (incoming[i].Day == rec.day) { alreadyIncluded = true; break; }
                    if (alreadyIncluded) continue;

                    string rStamp = string.IsNullOrEmpty(rec.sentTime) ? $"H{rec.day}" : $"H{rec.day} · {rec.sentTime} ✓✓";
                    result.Add(new PhoneChatBubble(rec.day, "Raka", rec.rakaText, rStamp, isRaka: true));
                    if (!string.IsNullOrWhiteSpace(rec.contactReply))
                        result.Add(new PhoneChatBubble(rec.day, contactLabel, rec.contactReply, $"H{rec.day} · {rec.sentTime}", isRaka: false));
                }
            }

            return result;
        }

        static void AppendReactiveEventBubble(List<PhoneChatBubble> list, GameState state, PhoneContact contact)
        {
            if (contact == PhoneContact.Mother)
            {
                if (state.HasScheduledInterviewOn(state.day, out CompanyId ivCo))
                {
                    list.Add(new PhoneChatBubble(state.day, "Ibu",
                        $"Jangan lupa makan siang sebelum wawancara {ActivitySystem.GetCompanyName(ivCo)} jam 1 nanti ya, Ka. Ibu doakan dari rumah.",
                        $"H{state.day} · 10:30", isRaka: false));
                }
                else if (state.HasSafeOffer && state.day < 5)
                {
                    list.Add(new PhoneChatBubble(state.day, "Ibu",
                        "Alhamdulillah sudah ada kabar baik ya, Ka! Jangan buru-buru tanda tangan, baca dulu surat kerjanya pelan-pelan.",
                        $"H{state.day} · 15:10", isRaka: false));
                }
            }
            else if (contact == PhoneContact.Dita)
            {
                if (state.HasScheduledInterviewOn(state.day, out CompanyId ivCo))
                {
                    list.Add(new PhoneChatBubble(state.day, "Dita",
                        $"Semangat wawancara {ActivitySystem.GetCompanyName(ivCo)} jam 13:00 nanti! Kalau mau latihan bentar sebelum mulai, ketuk aja pintuku.",
                        $"H{state.day} · 10:15", isRaka: false));
                }
                else if (state.hasE1 && state.day == 1)
                {
                    list.Add(new PhoneChatBubble(state.day, "Dita",
                        "Keren, E1 sudah kelar Hari 1. Jangan lupa istirahat sebentar biar kepalamu gak langsung panas.",
                        $"H{state.day} · 14:20", isRaka: false));
                }
            }
        }

        public static List<PhoneQuickReplyOption> GetQuickReplies(GameState state, PhoneContact contact)
        {
            var options = new List<PhoneQuickReplyOption>();
            if (state == null) return options;

            int latestDay = GetLatestDayForContact(state, contact);
            string baseKey = $"reply.{contact}.d{latestDay}";

            // Once replied for this day's message, offer no duplicate spam
            if (state.HasRepliedToContactOnDay(contact, state.day) || state.HasRepliedToPhoneKey(baseKey + ".a") ||
                state.HasRepliedToPhoneKey(baseKey + ".b") || state.HasRepliedToPhoneKey(baseKey + ".c"))
                return options;

            switch (contact)
            {
                case PhoneContact.Mother:
                    BuildMotherReplies(options, state, baseKey);
                    break;
                case PhoneContact.Dita:
                    BuildDitaReplies(options, state, baseKey);
                    break;
                case PhoneContact.Arman:
                    BuildArmanReplies(options, state, baseKey);
                    break;
                case PhoneContact.Landlord:
                    BuildLandlordReplies(options, state, baseKey);
                    break;
            }
            return options;
        }

        static void BuildMotherReplies(List<PhoneQuickReplyOption> list, GameState state, string key)
        {
            switch (state.day)
            {
                case 1:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih ya Bu soal tiketnya. Minggu ini aku rapikan portofolio dulu.",
                        "Iya Ka, pelan-pelan saja. Yang penting kamu jaga makan sama jam tidur.",
                        "Ibu selalu bikin napasku sedikit lebih lega."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Maaf ya Bu bikin repot terus. Doakan minggu ini ada yang nyangkut.",
                        "Nggak repot sama sekali, Ka. Kamu itu lagi berusaha, bukan main-main. Ibu doakan selalu."));
                    break;
                case 2:
                case 3:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Di sini lagi sibuk rapikan bukti kerja sama cek lowongan, Bu.",
                        "Bagus Ka. Kalau mata sudah capek lihat layar, istirahat dulu sebentar ya."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Iya Bu, nanti malam aku kabari lagi perkembangannya.",
                        "Siap, Ibu tunggu kabarnya. Jangan lupa minum air putih yang cukup."));
                    break;
                case 4:
                case 5:
                    if (state.HasSafeOffer)
                    {
                        list.Add(new PhoneQuickReplyOption(key + ".a",
                            "Bu, sudah ada satu tawaran kerja yang cukup jelas. Lagi kubaca kontraknya.",
                            "Alhamdulillah, Ka! Baca baik-baik jam kerja dan haknya ya. Ibu ikut senang dengarnya.",
                            "Senang akhirnya bisa kasih kabar baik ke Ibu."));
                    }
                    else
                    {
                        list.Add(new PhoneQuickReplyOption(key + ".a",
                            "Ada beberapa tawaran masuk, Bu, tapi aku lagi saring mana yang kontraknya aman.",
                            "Betul begitu, Ka. Jangan sampai karena buru-buru malah masuk tempat yang merugikan."));
                    }
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Makasih Bu sudah kasih ruang buat pulang kalau memang perlu.",
                        "Rumah selalu terbuka buat kamu, Ka. Tidak usah sungkan."));
                    break;
                default: // Day 6-7
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Hari ini aku bereskan barang sambil mantapkan keputusan akhir, Bu.",
                        "Iya Ka, apa pun pilihanmu nanti malam, Ibu sama Bapak dukung penuh."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Nanti begitu keputusannya sudah kukunci, langsung kukabari Ibu.",
                        "Baik, Ka. Hati-hati beres-beresnya, jangan sampai ada dokumen yang ketinggalan."));
                    break;
            }
        }

        static void BuildDitaReplies(List<PhoneQuickReplyOption> list, GameState state, string key)
        {
            if (state.HasScheduledInterviewOn(state.day, out CompanyId ivCo))
            {
                list.Add(new PhoneQuickReplyOption(key + ".a",
                    $"Iya Dit, agak deg-degan buat interview {ActivitySystem.GetCompanyName(ivCo)} jam 1 nanti.",
                    "Wajar banget! Tarik napas dulu, yang penting jawab jujur sesuai bukti yang kamu bikin sendiri."));
                list.Add(new PhoneQuickReplyOption(key + ".b",
                    "Siap, nanti aku coba mampir ke kamarmu kalau sempat sebelum jam 1.",
                    "Ditunggu ya, pintu Kamar 06 nggak dikunci kok."));
                return;
            }

            switch (state.day)
            {
                case 1:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih banyak Dit soal info tempat sepupumu. Nanti aku mampir ngobrol.",
                        "Santai aja, Rak! Kapan pun kepalamu penuh, ketuk aja pintu Kamar 06."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Pagi Dit, aku lagi cek lowongan di laptop sama beresin papan bukti dulu.",
                        "Semangat! Jangan lupa mandi atau istirahat kalau kipasnya udah ikutan panas haha."));
                    break;
                case 2:
                case 3:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Koperasi Pijar lumayan menarik sih, nanti aku cek syaratnya di KerjaLokal.",
                        "Sip, pastiin aja jam kerja sama lingkup tugasnya cocok sama yang kamu pegang."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Iya semalam ketiduran kemalaman. Nanti sore aku mampir koridor ya.",
                        "Oke, nanti aku seduhin teh hangat di kamar."));
                    break;
                case 4:
                case 5:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih infonya soal Akses Prima, Dit. Aku bakal cek dulu detail kontraknya.",
                        "Iya, jangan tergiur nominal besarnya dulu. Cek soal ijazah sama penalti resign-nya."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Nanti aku mampir ya buat bandingin pilihan yang ada.",
                        "Boleh banget, bawa catatannya sekalian biar enak kita bedah bareng."));
                    break;
                default: // Day 6-7
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih sudah nemenin minggu terakhir ini, Dit. Sangat ngebantu.",
                        "Sama-sama, Rak. Kamu sudah sejauh ini, apa pun pilihannya nanti aku dukung.",
                        "Beruntung punya tetangga kamar kayak Dita."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Nanti malam kalau aku butuh bantuan beres-beres, aku ketuk ya.",
                        "Siap, aku standby di Kamar 06 sampai malam."));
                    break;
            }
        }

        static void BuildArmanReplies(List<PhoneQuickReplyOption> list, GameState state, string key)
        {
            int latestDay = GetLatestDayForContact(state, PhoneContact.Arman);
            switch (latestDay)
            {
                case 1:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih Man! Jadi lebih tenang nulis bagianku di CV secara jujur.",
                        "Sama-sama Ka. Emang itu bagianmu kok, nggak perlu minder apalagi dilebih-lebihkan."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Oke, aku tulis jelas di CV kalau backendnya bareng kamu.",
                        "Sip, kalau recruiter nanya atau butuh konfirmasi, kasih aja kontakku."));
                    break;
                case 2:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Noted Man, tips 3 kasus uji manualnya ngebantu banget buat E2.",
                        "Mantap! Bikin tabel simpel aja: input, ekspektasi, hasil aktual. Pasti langsung kebaca rapi."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Lagi nyicil rapihin bukti E1 dulu nih, doakan keburu sebelum tutup.",
                        "Pasti keburu, Ka. Fokus satu-satu aja dulu."));
                    break;
                case 4:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Untung kamu kasih tahu, Man. Email Akses Prima barusan masuk juga.",
                        "Waduh, pas banget! Mending cek 4 aspeknya dulu sebelum balas apa-apa. Jangan serahin ijazah asli."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Serem juga penaltinya. Makasih sudah ingetin, Man.",
                        "Sama-sama, Ka. Di masa kepepet gitu yang paling sering bikin orang lengah."));
                    break;
                default: // Day 6
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Makasih banget buat semua bantuannya minggu ini, Man!",
                        "Santai, Ka. Kabari ya nanti jadinya lanjut di kota atau pulang dulu. Sukses selalu!"));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Siap, nanti kalau sudah beres pindahan aku kabari lagi.",
                        "Ditunggu kabar baiknya, Ka!"));
                    break;
            }
        }

        static void BuildLandlordReplies(List<PhoneQuickReplyOption> list, GameState state, string key)
        {
            int latestDay = GetLatestDayForContact(state, PhoneContact.Landlord);
            switch (latestDay)
            {
                case 1:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Baik Pak Hendi, terima kasih pengingatnya. Nanti saya kabari sebelum Hari 7.",
                        "Siap Mas Raka. Semoga urusan lamarannya dilancarkan minggu ini ya."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Siap Pak, saya masih tunggu hasil wawancara minggu ini dulu.",
                        "Iya Mas, tidak masalah. Kabari Bapak saja kalau sudah pasti."));
                    break;
                case 3:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Terima kasih infonya Pak, air di Kamar 07 sudah lancar lagi.",
                        "Alhamdulillah, kalau ada lampu atau keran bermasalah lagi langsung WA Bapak ya Mas."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Siap Pak, makasih sudah cepat dibenerin.",
                        "Sama-sama Mas Raka."));
                    break;
                case 5:
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Siap Pak, paling lambat Hari 7 malam saya konfirmasi pasti.",
                        "Baik Mas Raka, terima kasih ya."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Baik Pak, saya mulai rapikan barang pelan-pelan dari sekarang.",
                        "Bagus Mas biar nanti tidak terlalu capek."));
                    break;
                default: // Day 7
                    list.Add(new PhoneQuickReplyOption(key + ".a",
                        "Siap Pak Hendi, besok pagi kunci saya titipkan di kotak pos depan.",
                        "Terima kasih banyak Mas Raka sudah menjaga Kamar 07 dengan rapi selama ini. Hati-hati di jalan ya."));
                    list.Add(new PhoneQuickReplyOption(key + ".b",
                        "Terima kasih banyak Pak atas bantuannya selama saya ngekos di sini.",
                        "Sama-sama Mas, semoga sukses di langkah barunya!"));
                    break;
            }
        }
    }

    /// <summary>
    /// Expanded multi-turn, 3-choice Dita corridor dialogues across 8 reactive gameplay scenarios,
    /// plus a free 0-hour corridor quick-chat when Raka visits Dita again on the same day.
    /// </summary>
    public static class DitaExtendedDialogue
    {
        public static DialogueSession StartConversation(GameState state)
        {
            if (state == null) return BuildDay1Opening();

            // 1. Hari 7 — Hari terakhir sewa Kamar 07
            if (state.day >= GameState.MaxDay)
                return BuildDay7Final(state);

            // 2. Pasca Retakan Ruang hari ini atau Tekanan tinggi (>= 4)
            if (state.riftTriggeredToday || state.pressure >= 4)
                return BuildHighPressureTalk(state);

            // 3. Menjelang Wawancara Hari Ini (sebelum/pas jam 13:00)
            if (state.HasScheduledInterviewOn(state.day, out CompanyId ivCo) && state.currentHour <= GameState.InterviewHour)
                return BuildPreInterviewTalk(state, ivCo);

            // 4. Baru ditolak / wawancara terlewat (belum punya tawaran aman)
            bool hasRejection = state.applicationA.status == ApplicationStatus.Rejected ||
                                state.applicationB.status == ApplicationStatus.Rejected;
            if (hasRejection && !state.HasSafeOffer)
                return BuildAfterRejectionTalk(state);

            // 5. Sudah mendapat tawaran aman (Studio Lajur / Koperasi Pijar)
            if (state.HasSafeOffer)
                return BuildSafeOfferTalk(state);

            // 6. Hari 4+ — Akses Prima masuk, belum punya tawaran aman
            if (state.day >= 4)
                return BuildAksesPrimaTalk(state);

            // 7. Pertengahan minggu (Hari 2–3)
            if (state.day >= 2)
                return BuildMidWeekTalk(state);

            // 8. Hari 1 — Awal minggu
            return BuildDay1Opening();
        }

        public static DialogueSession StartQuickChat(GameState state)
        {
            string greeting = state != null && state.currentHour >= 18
                ? "Eh Rak, masih belum tidur? Santai aja kalau cuma mau berdiri di koridor cari angin."
                : "Eh, balik lagi Rak? Aku lagi nyicil beresin catatan kerjaan, tapi santai kok kalau mau ngobrol bentar.";

            string statusHint = state != null && state.HasScheduledInterviewOn(state.day, out CompanyId ivCo)
                ? $"Jangan lupa jadwal {ActivitySystem.GetCompanyName(ivCo)} jam 13:00 ya. Minum air putih dulu biar suaramu tenang."
                : state != null && state.HasSafeOffer
                    ? "Tawaranmu sudah aman di Map Tawaran. Kalau sudah siap, tinggal kemas barang dan kunci keputusan."
                    : state != null && !state.hasE1
                        ? "Kalau masih bingung mulai dari mana, beresin kartu E1 di papan bukti dulu — itu modal utama buat melamar."
                        : "Jangan terlalu dipaksa kalau tenaga tinggal sedikit. Mandi atau duduk sebentar di jendela kadang lebih membantu.";

            return new DialogueSession(
                new DialogueLine("Dita", greeting),
                new DialogueLine("Raka", "Obrolan singkat dengan Dita:",
                    new DialogueChoice("Menurutmu hari ini aku mending fokus ke apa dulu?",
                        new DialogueLine("Dita", statusHint)),
                    new DialogueChoice("Kamu nanti malam makan apa, Dit? Kosan sepi banget.",
                        new DialogueLine("Dita", "Paling beli nasi goreng depan gang. Kalau kamu belum makan, titip sekalian aja nanti aku panggil dari pintu.")),
                    new DialogueChoice("Cuma mampir nyapa sebentar biar nggak kebanyakan menatap layar.",
                        new DialogueLine("Dita", "Bagus tuh. Kadang keluar pintu dua menit aja udah cukup buat ngingetin dunia nggak cuma selebar layar laptop."))));
        }

        static DialogueSession BuildDay1Opening()
        {
            return new DialogueSession(
                new DialogueLine("Dita", "Eh, Rak. Masuk saja. Dari pagi aku dengar kipas kamarmu muter terus. Lagi beresin CV ya?"),
                new DialogueLine("Raka", "Bagaimana aku menjawab Dita?",
                    new DialogueChoice("Iya, tapi rasanya proyek kampus kemarin kurang kuat buat dikirim.",
                        new DialogueLine("Dita", "Bagian formulir itu kan kamu yang kerjakan sendiri? Yang server memang dibantu Arman. Tulis saja apa adanya — orangnya beda, hasil kerjamu tetap nyata.")),
                    new DialogueChoice("Jujur kepalaku penuh. Boleh duduk sebentar tanpa bahas lowongan dulu?",
                        new DialogueLine("Dita", "Boleh banget. Maaf ya, aku tadi langsung nanya CV lagi. Duduk dulu, aku seduhin teh hangat biar nggak tegang.")),
                    new DialogueChoice("Baru dapat pesan dari Ibu soal tiket bus tanggal 8. Rasanya waktu mepet banget.",
                        new DialogueLine("Dita", "Tujuh hari memang kedengaran sempit, tapi bukan berarti kamu harus beresin semua dalam satu sore. Ibu beli tiket itu biar kamu punya pegangan, bukan buat ngejar-ngejar."))),
                new DialogueLine("Dita", "Oh iya, tawaran kemarin masih serius lho. Kalau minggu ini kamu dapat kerja yang jelas di kota, bulan pertama numpang dulu di kamar sepupuku sampai gajian."),
                new DialogueLine("Raka", "Tanggapi tawaran Dita:",
                    new DialogueChoice("Makasih banyak, Dit. Itu beneran ngurangin beban pikiranku soal biaya bulan pertama.",
                        new DialogueLine("Dita", "Santai aja, Rak. Dulu waktu baru lulus aku juga ditolong senior soal kos sementara. Sekarang fokus satu langkah dulu: rapikan bukti yang kamu punya.")),
                    new DialogueChoice("Aku jadi nggak enak kalau ngerepotin sepupumu.",
                        new DialogueLine("Dita", "Nggak ngerepotin kok, kamarnya memang lagi kosong bulan depan. Paling cuma patungan listrik sama air. Anggap saja opsi cadangan yang bikin napasmu lebih lega.")),
                    new DialogueChoice("Kalau ternyata nggak ada yang cocok, aku mungkin pulang dulu bawa portofolio rapi.",
                        new DialogueLine("Dita", "Itu juga pilihan yang waras banget, Rak. Pulang bukan kalah — yang penting minggu ini kamu tetap punya kendali atas keputusanmu sendiri."))));
        }

        static DialogueSession BuildMidWeekTalk(GameState state)
        {
            string open = state.day == 3
                ? "Eh Rak, mampir sini. Baru lihat di KerjaLokal kalau Koperasi Pijar sudah buka, sementara Studio Lajur tutup malam ini ya?"
                : "Sini masuk, Rak. Kelihatan dari tadi bolak-balik papan bukti sama laptop. Sudah makan siang belum?";

            return new DialogueSession(
                new DialogueLine("Dita", open),
                new DialogueLine("Raka", "Ceritakan situasimu ke Dita:",
                    new DialogueChoice("Lagi bingung bagi waktu antara rapikan bukti kerja dan kirim lamaran.",
                        new DialogueLine("Dita", "Kalau aku dulu, aku cek dulu syarat wajib perusahaannya. Studio Lajur butuh E1, Koperasi Pijar butuh E1 dan E2. Nggak usah kejar semua barengan kalau tenaga sudah mepet.")),
                    new DialogueChoice("Rasanya masih ragu tiap kali baca draf CV sendiri, pengin dilebih-lebihkan biar lolos.",
                        new DialogueLine("Dita", "Hati-hati, Rak. Dulu temanku pernah nulis pengalaman berlebihan di CV, pas wawancara langsung mati kutu pas ditanya detail teknisnya. Lebih enak jujur tapi bisa jelasin prosesnya.")),
                    new DialogueChoice("Kadang iri lihat teman seangkatan sudah pada kerja mapan.",
                        new DialogueLine("Dita", "Aku ngerti banget rasanya. Enam bulan pertama setelah wisuda, aku sampai takut buka grup angkatan. Tapi ritme orang beda-beda, Rak — yang penting jangan sampai kamu ambil kerja asal-asalan cuma biar kelihatan cepat."))),
                new DialogueLine("Dita", "Nih tehnya diminum dulu. Di luar urusan lamaran, badanmu sendiri hari ini rasanya gimana?"),
                new DialogueLine("Raka", "Jawab Dita:",
                    new DialogueChoice("Lumayan capek, tapi setelah ngobrol begini kepala rasanya lebih enteng.",
                        new DialogueLine("Dita", "Syukurlah. Jangan lupa mandi atau duduk sebentar di jendela kalau layar mulai bikin pusing. Besok masih ada hari baru.")),
                    new DialogueChoice("Masih kepikiran batas sewa Hari 7, tapi sekarang rencanaku lebih jelas.",
                        new DialogueLine("Dita", "Itu kemajuan besar, Rak. Kalau rencana jelas, cemasnya nggak liar ke mana-mana. Semangat ya!")),
                    new DialogueChoice("Makasih ya Dit, kamar sebelah jadi berasa nggak sepi-sepi amat.",
                        new DialogueLine("Dita", "Sama-sama, Rak. Kapan pun butuh tempat rehat sebentar, pintu Kamar 06 selalu terbuka."))));
        }

        static DialogueSession BuildPreInterviewTalk(GameState state, CompanyId ivCo)
        {
            string coName = ActivitySystem.GetCompanyName(ivCo);
            string interviewer = ivCo == CompanyId.StudioLajur ? "Nara" : "Bagas";
            string focusTopic = ivCo == CompanyId.StudioLajur
                ? "contoh perbaikan antarmuka E1 dan gimana kamu kerja bareng tim"
                : "catatan uji formulir E2 dan cara kamu menentukan prioritas laporan";

            return new DialogueSession(
                new DialogueLine("Dita", $"Kamu ada panggilan wawancara {coName} sama {interviewer} jam 1 siang ini, ya? Kelihatan dari bahumu yang tegang banget."),
                new DialogueLine("Raka", "Bagaimana perasaanmu menjelang wawancara?",
                    new DialogueChoice("Takut ditanya bagian teknis yang bukan aku yang kerjakan.",
                        new DialogueLine("Dita", "Justru lebih aman kalau kamu bilang dari awal bagian mana yang kamu pegang. Pewawancara yang sehat lebih percaya orang yang tahu batasnya daripada yang nekat bilang bisa semua.")),
                    new DialogueChoice("Aku takut hasilnya gagal lagi kayak email penolakan delapan bulan kemarin.",
                        new DialogueLine("Dita", "Wajar takut, Rak. Tapi hari ini beda: kamu bukan datang dengan tangan kosong — kamu bawa bukti nyata yang kamu rapikan sendiri.")),
                    new DialogueChoice("Sebenarnya aku sempat nulis klaim agak berlebihan di CV...",
                        new DialogueLine("Dita", "Kalau memang ada yang kelewatan di CV, luruskan saja dengan tenang di awal obrolan. Lebih terhormat meluruskan sendiri daripada ketahuan pas ditanya balik."))),
                new DialogueLine("Dita", $"Yuk latihan 10 detik. Kalau nanti {interviewer} tanya soal {focusTopic}, kamu mau tekankan apa?"),
                new DialogueLine("Raka", "Coba rangkai jawabanmu:",
                    new DialogueChoice("Aku jelaskan langkah konkret yang aku uji sendiri, lalu jujur soal hal yang masih perlu pendampingan.",
                        new DialogueLine("Dita", "Nah, itu terdengar tenang dan meyakinkan! Tegas, nggak merendahkan diri sendiri, tapi juga nggak mengada-ada. Kamu siap, Rak.")),
                    new DialogueChoice("Aku tunjukkan contoh sebelum-sesudahnya dan minta kejelasan lingkup kerja dari tim mereka.",
                        new DialogueLine("Dita", "Keren! Ingat, wawancara itu dua arah — bukan cuma mereka menilai kamu, tapi kamu juga menilai apakah tim mereka layak buatmu.")),
                    new DialogueChoice("Yang penting aku tarik napas dulu, dengerin pertanyaannya sampai habis baru jawab.",
                        new DialogueLine("Dita", "Betul banget. Nggak usah buru-buru jawab dalam satu detik. Minum air putih dulu sebelum masuk panggilan ya, semoga lancar!"))));
        }

        static DialogueSession BuildHighPressureTalk(GameState state)
        {
            return new DialogueSession(
                new DialogueLine("Dita", "Rak, tunggu dulu — mukamu kelihatan pucat banget. Tadi di kamar kamu nggak apa-apa? Sini duduk dulu."),
                new DialogueLine("Raka", "Jawab Dita dengan jujur:",
                    new DialogueChoice("Rasanya kamar tadi kayak menyempit. Semua tenggat dan ketakutan numpuk di kepala.",
                        new DialogueLine("Dita", "Tarik napas pelan dulu, Rak. Nggak usah jelasin semua sekaligus. Kamu sudah terlalu lama menahan semua sendiri di dalam kamar kecil itu.")),
                    new DialogueChoice("Aku cuma capek banget, tapi takut kalau berhenti sebentar nanti ketinggalan.",
                        new DialogueLine("Dita", "Kalau mesin dipaksa jalan terus tanpa pendingin, ujungnya malah mogok total. Berhenti dua jam buat memulihkan kepala itu bukan buang waktu — itu supaya kamu masih bisa jalan besok.")),
                    new DialogueChoice("Aku nggak pengin bikin Ibu kecewa kalau minggu ini nggak bawa hasil.",
                        new DialogueLine("Dita", "Dari pesan Ibu yang kamu ceritain kemarin, Ibu justru paling takut kamu sakit di sini. Kamu lebih berharga dari satu surat tawaran kerja, Rak."))),
                new DialogueLine("Dita", "Pegang gelas teh hangat ini dulu. Pelan-pelan aja. Setelah ini, kamu mau kasih ruang buat dirimu sendiri?"),
                new DialogueLine("Raka", "Pilih langkah berikutnya:",
                    new DialogueChoice("Iya, habis ini aku mandi atau istirahat dulu sebelum pegang laptop lagi.",
                        new DialogueLine("Dita", "Keputusan bagus. Jangan lihat jam terlalu sering malam ini. Aku di sebelah kalau kamu butuh teman ngobrol lagi.")),
                    new DialogueChoice("Makasih sudah dengerin tanpa menghakimi, Dit. Dadaku kerasa lebih longgar sekarang.",
                        new DialogueLine("Dita", "Kapan saja, Rak. Kamu nggak harus pura-pura kuat setiap hari.")),
                    new DialogueChoice("Setelah tenang, aku cuma mau pilih satu hal kecil yang paling masuk akal hari ini.",
                        new DialogueLine("Dita", "Satu hal kecil aja cukup. Sisanya bisa tunggu besok pagi."))));
        }

        static DialogueSession BuildAfterRejectionTalk(GameState state)
        {
            return new DialogueSession(
                new DialogueLine("Dita", "Dari langkahmu di koridor, aku nebak hasil lamarannya belum sesuai harapan ya? Masuk dulu, Rak."),
                new DialogueLine("Raka", "Ceritakan apa yang terasa sekarang:",
                    new DialogueChoice("Iya, nggak lanjut. Rasanya percuma kemarin aku begadang rapikan papan bukti.",
                        new DialogueLine("Dita", "Bukti itu nggak ikut hilang cuma karena satu perusahaan bilang tidak, Rak. E1 dan E2 tetap jadi peganganmu — buat lowongan lain atau buat kamu bawa pulang.")),
                    new DialogueChoice("Kesal sama diri sendiri. Harusnya aku persiapan lebih matang kemarin.",
                        new DialogueLine("Dita", "Jangan terlalu keras nyalahin diri sendiri. Kamu sudah melangkah di tengah waktu dan tenaga yang terbatas. Catat saja apa yang bisa diperbaiki, jangan hukum dirimu.")),
                    new DialogueChoice("Aku cuma capek harus mulai ulang dari awal terus-terusan.",
                        new DialogueLine("Dita", "Wajar banget kalau capek. Hari ini nggak usah maksa bereskan semuanya. Istirahat dulu biar emosinya turun."))),
                new DialogueLine("Dita", "Masih ada hari tersisa sebelum tanggal 8. Menurutmu langkah paling masuk akal habis ini apa?"),
                new DialogueLine("Raka", "Tentukan sikapmu:",
                    new DialogueChoice("Kalau masih ada lowongan aman yang buka, aku coba sekali lagi dengan lebih tenang.",
                        new DialogueLine("Dita", "Sip! Cek lagi syaratnya di KerjaLokal dan pastikan CV-mu sudah sesuai bukti yang terpasang.")),
                    new DialogueChoice("Kalau memang belum rezekinya di sini, aku siap pulang dulu dan lanjut dari rumah.",
                        new DialogueLine("Dita", "Nggak ada yang salah dengan pulang sambil bawa portofolio rapi. Justru itu tanda kamu tahu kapan harus ambil napas.")),
                    new DialogueChoice("Jangan sampai aku kalap dan asal ambil tawaran aneh cuma karena panik.",
                        new DialogueLine("Dita", "Setuju banget. Panik itu musuh paling bahaya pas baca kontrak kerja. Jaga batasmu ya, Rak."))));
        }

        static DialogueSession BuildSafeOfferTalk(GameState state)
        {
            string offerName = state.HasOffer(CompanyId.StudioLajur) && state.HasOffer(CompanyId.KoperasiPijar)
                ? "Studio Lajur dan Koperasi Pijar sekaligus"
                : state.HasOffer(CompanyId.StudioLajur) ? "Studio Lajur" : "Koperasi Pijar";

            return new DialogueSession(
                new DialogueLine("Dita", $"Wah, seriusan kamu dapat penawaran dari {offerName}? Selamat ya, Rak! Duduk dulu, cerita dong!"),
                new DialogueLine("Raka", "Bagikan reaksimu ke Dita:",
                    new DialogueChoice("Masih agak nggak percaya, tapi lega banget akhirnya ada yang menghargai bukti kerjaku.",
                        new DialogueLine("Dita", "Kamu pantas dapat itu, Rak! Apalagi kamu dapatnya tanpa mengarang-ngarang isi CV. Itu pondasi yang sehat banget buat mulai kerja.")),
                    new DialogueChoice("Senang sih, tapi jujur masih takut nanti di bulan pertama nggak sanggup ikut ritmenya.",
                        new DialogueLine("Dita", "Wajar banget grogi di kerja pertama. Makanya nanti pas mengunci keputusan, tulis catatan batasmu soal pendampingan dan jam lembur tertulis.")),
                    new DialogueChoice("Aku juga masih bandingkan sama opsi pulang, supaya keputusannya benar-benar matang.",
                        new DialogueLine("Dita", "Dewasa banget mikirnya. Punya tawaran itu memberi kamu hak memilih — bukan memaksamu langsung bilang iya tanpa cek syaratnya."))),
                new DialogueLine("Dita", "Kalau kamu jadi ambil tawarannya, sepupuku kemarin sudah kuberi tahu soal kamar buat bulan pertama. Kamu tinggal bawa tas sama laptop saja."),
                new DialogueLine("Raka", "Jawab Dita:",
                    new DialogueChoice("Makasih banyak, Dit. Aku bakal cek dulu semua poin kontraknya di Map Tawaran.",
                        new DialogueLine("Dita", "Sip! Jangan lupa kabari Ibu juga ya — pasti beliau lega banget dengar kabar ini.")),
                    new DialogueChoice("Kalau sudah pasti, nanti malam aku langsung kemas barang dan kabari kamu.",
                        new DialogueLine("Dita", "Ditunggu kabar resminya! Kalau butuh kardus bekas buat buku-buku, bilang aja ya.")),
                    new DialogueChoice("Semoga di tempat baru nanti aku bisa tetap jaga ritme kerja yang sehat.",
                        new DialogueLine("Dita", "Pasti bisa, Rak. Kamu sudah belajar banyak soal mengenali batasmu sendiri minggu ini."))));
        }

        static DialogueSession BuildAksesPrimaTalk(GameState state)
        {
            return new DialogueSession(
                new DialogueLine("Dita", "Gimana tawaran yang masuk, Rak? Akses Prima kemarin sudah masuk emailmu juga kan?"),
                new DialogueLine("Raka", "Tanggapi Dita:",
                    new DialogueChoice("Iya, gajinya sampai 7,5 juta dan tanpa wawancara. Jujur sempat kepikiran.",
                        new DialogueLine("Dita", "Aku paham banget kenapa itu menggoda, apalagi waktu sewa kos tinggal beberapa hari. Tapi coba baca bagian yang paling pengin kamu lewati: tahan ijazah asli 12 bulan dan penalti resign Rp 15 juta.")),
                    new DialogueChoice("Sudah kuverifikasi di KerjaLokal — ternyata banyak pasal yang merugikan.",
                        new DialogueLine("Dita", "Bagus banget kamu cek dulu 4 aspeknya sebelum terlanjur balas. Begitu ijazah ditahan, kamu kehilangan kebebasan buat pindah kalau ternyata lingkungannya toksik.")),
                    new DialogueChoice("Kadang kesel kenapa lowongan yang nggak sehat justru prosesnya paling cepat.",
                        new DialogueLine("Dita", "Karena mereka memang mengincar orang yang sedang kepepet waktu dan biaya, Rak. Itu bukan jalan pintas, itu jerat."))),
                new DialogueLine("Dita", "Masih ada pilihan lain yang jauh lebih menghargai dirimu — termasuk tiket bus Ibu kalau memang belum ada tawaran aman minggu ini."),
                new DialogueLine("Raka", "Simpulkan pikiranmu:",
                    new DialogueChoice("Iya, lebih baik aku pulang dulu daripada mengunci diri di kontrak yang menahan ijazah.",
                        new DialogueLine("Dita", "Pilihan yang berani dan sadar, Rak. Menolak kontrak buruk itu juga bentuk menjaga masa depanmu.")),
                    new DialogueChoice("Aku masih coba kejar lowongan aman yang tersedia sebelum Hari 7.",
                        new DialogueLine("Dita", "Semangat! Kalau butuh cek ulang syarat atau latihan ngobrol lagi, ketuk saja pintuku.")),
                    new DialogueChoice("Makasih sudah jadi rem yang waras pas kepalaku mulai panik, Dit.",
                        new DialogueLine("Dita", "Untuk itulah gunanya tetangga kamar. Jangan lupa makan ya hari ini."))));
        }

        static DialogueSession BuildDay7Final(GameState state)
        {
            return new DialogueSession(
                new DialogueLine("Dita", "Besok pagi sewa Kamar 07 sudah habis ya, Rak. Rasanya baru kemarin kita ngobrol soal kipas kamarmu. Sudah kebayang mau balas apa ke Ibu?"),
                new DialogueLine("Raka", "Bagikan keputusan yang ada di kepalamu:",
                    new DialogueChoice("Aku cenderung bertahan di kota dan ambil tawaran kerja yang kontraknya paling jelas.",
                        new DialogueLine("Dita", "Mantap, Rak. Kunci kamar tempat sepupuku sudah aman buat bulan pertama. Pastikan kamu kirim catatan batas kerjamu di surat konfirmasi ya.")),
                    new DialogueChoice("Aku pikir lebih masuk akal pulang dulu besok pagi, bawa portofolio yang sudah rapi.",
                        new DialogueLine("Dita", "Keputusan yang sangat matang, Rak. Pulang sambil bawa bukti kerja yang nyata itu jauh lebih sehat daripada memaksakan diri di sini sampai kehabisan napas.")),
                    new DialogueChoice("Jujur aku masih menimbang semua pilihan di Map Tawaran sebelum menguncinya.",
                        new DialogueLine("Dita", "Ambil waktumu. Yang penting apa pun yang kamu pilih malam ini, itu keputusan yang kamu ambil dengan mata terbuka, bukan karena panik."))),
                new DialogueLine("Dita", "Kalau nanti sudah mulai kemas barang, kabari aku ya biar kubantu angkat dus atau antar ke depan gang besok pagi."),
                new DialogueLine("Raka", "Ucapkan perpisahan hangat:",
                    new DialogueChoice("Terima kasih banyak buat tujuh hari ini, Dit. Tanpa obrolan koridor ini, aku pasti jauh lebih goyah.",
                        new DialogueLine("Dita", "Sama-sama, Rak. Jaga kesehatanmu di mana pun kamu mulai besok. Jangan putus kabar ya!")),
                    new DialogueChoice("Nanti kalau aku sudah mapan sedikit, aku traktir kopi beneran di luar kos.",
                        new DialogueLine("Dita", "Awas ya aku tagih! Sukses terus buat langkah barumu, Raka.")),
                    new DialogueChoice("Aku balik ke kamar dulu buat beresin tas dan kunci pilihan akhir.",
                        new DialogueLine("Dita", "Siap, Rak. Pelan-pelan beres-beresnya, jangan sampai ada yang ketinggalan."))));
        }
    }
}
