using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SELA.Core
{
    public struct SaveOperationResult
    {
        public bool Success;
        public string Message;
    }

    public struct LoadOperationResult
    {
        public bool Success;
        public bool LoadedFromDayStartFallback;
        public GameState State;
        public string Message;
    }

    public struct ManualSaveSlotInfo
    {
        public int SlotIndex;
        public bool HasSave;
        public bool IsTopSlot;
        public long SavedUtcTicks;
        public string SavedAtLabel;
        public int Day;
        public int CurrentHour;
        public SessionType Session;
        public int Energy;
        public int Pressure;
        public string EvidenceSummary;
        public GameState State;

        public string FormattedTime => $"{CurrentHour:00}:00";
        public string HeaderBadge => $"SLOT {SlotIndex:00} · H{Day} · {FormattedTime}";
        public string SummaryLine => HasSave
            ? $"Hari {Day} · {FormattedTime} ({Session}) — Kamar 07"
            : "Belum ada simpanan manual di slot ini.";
        public string DetailLine => HasSave
            ? $"Bukti: {EvidenceSummary} · Tenaga {Energy}/{GameState.MaxEnergy} · Tekanan {Pressure}/{GameState.MaxPressure}" +
              (string.IsNullOrEmpty(SavedAtLabel) ? string.Empty : $" · {SavedAtLabel}")
            : string.Empty;
    }

    public class SaveSystem
    {
        public const string AutosaveFileName = "sela_autosave.json";
        public const string DayStartFileName = "sela_day_start.json";
        public const int ManualSlotCount = 3;

        static long lastIssuedUtcTicks;

        readonly string directory;

        public string AutosavePath => Path.Combine(directory, AutosaveFileName);
        public string DayStartPath => Path.Combine(directory, DayStartFileName);

        public string GetManualSlotPath(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 1, ManualSlotCount);
            return Path.Combine(directory, $"sela_manual_slot_{clamped}.json");
        }

        public SaveSystem(string customDirectory = null)
        {
            directory = string.IsNullOrEmpty(customDirectory)
                ? Application.persistentDataPath
                : customDirectory;
        }

        public SaveOperationResult SaveManualSlot(int slotIndex, GameState state)
        {
            if (slotIndex < 1 || slotIndex > ManualSlotCount)
                return new SaveOperationResult { Success = false, Message = $"Slot simpanan tidak valid ({slotIndex})." };
            if (state == null)
                return new SaveOperationResult { Success = false, Message = "State permainan kosong." };

            long nowTicks = DateTime.UtcNow.Ticks;
            if (nowTicks <= lastIssuedUtcTicks)
                nowTicks = lastIssuedUtcTicks + 1;
            lastIssuedUtcTicks = nowTicks;
            state.savedUtcTicks = nowTicks;

            var res = WriteAtomic(GetManualSlotPath(slotIndex), state);
            if (res.Success)
                res.Message = $"Tersimpan ke Slot {slotIndex:00} (Hari {state.day} · {state.FormattedTime}).";
            return res;
        }

        public LoadOperationResult LoadManualSlot(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > ManualSlotCount)
                return new LoadOperationResult { Success = false, Message = $"Slot simpanan tidak valid ({slotIndex})." };

            string path = GetManualSlotPath(slotIndex);
            if (TryReadState(path, out var state, out string err))
            {
                return new LoadOperationResult
                {
                    Success = true,
                    LoadedFromDayStartFallback = false,
                    State = state,
                    Message = $"Memuat Slot {slotIndex:00}: Hari {state.day} · {state.FormattedTime} ({state.session})"
                };
            }

            return new LoadOperationResult
            {
                Success = false,
                LoadedFromDayStartFallback = false,
                State = null,
                Message = $"Slot {slotIndex:00} tidak terbaca ({err})."
            };
        }

        public bool DeleteManualSlot(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > ManualSlotCount) return false;
            string path = GetManualSlotPath(slotIndex);
            bool existed = File.Exists(path);
            TryDelete(path);
            TryDelete(path + ".tmp");
            return existed;
        }

        public ManualSaveSlotInfo[] GetManualSlots()
        {
            var slots = new ManualSaveSlotInfo[ManualSlotCount];
            int topIndex = -1;
            long bestTicks = long.MinValue;

            for (int i = 0; i < ManualSlotCount; i++)
            {
                int slotNum = i + 1;
                string path = GetManualSlotPath(slotNum);
                var info = new ManualSaveSlotInfo { SlotIndex = slotNum, HasSave = false };

                if (File.Exists(path) && TryReadState(path, out var state, out _))
                {
                    long ticks = state.savedUtcTicks > 0
                        ? state.savedUtcTicks
                        : File.GetLastWriteTimeUtc(path).Ticks;

                    string timeLabel = "";
                    try
                    {
                        var local = new DateTime(ticks, DateTimeKind.Utc).ToLocalTime();
                        timeLabel = $"Disimpan {local:HH:mm}";
                    }
                    catch { /* ignore invalid ticks */ }

                    info.HasSave = true;
                    info.SavedUtcTicks = ticks;
                    info.SavedAtLabel = timeLabel;
                    info.Day = state.day;
                    info.CurrentHour = state.currentHour;
                    info.Session = state.session;
                    info.Energy = state.energy;
                    info.Pressure = state.pressure;
                    info.EvidenceSummary = state.EvidenceSummary;
                    info.State = state;

                    if (ticks > bestTicks)
                    {
                        bestTicks = ticks;
                        topIndex = i;
                    }
                }

                slots[i] = info;
            }

            if (topIndex >= 0)
                slots[topIndex].IsTopSlot = true;

            return slots;
        }

        public bool HasAnyManualSave() => GetTopManualSlotIndex() > 0;

        public int GetManualSaveCount()
        {
            int count = 0;
            var slots = GetManualSlots();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].HasSave) count++;
            return count;
        }

        public int GetTopManualSlotIndex()
        {
            var slots = GetManualSlots();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].IsTopSlot && slots[i].HasSave)
                    return slots[i].SlotIndex;
            return -1;
        }

        public ManualSaveSlotInfo GetTopManualSlot()
        {
            var slots = GetManualSlots();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].IsTopSlot && slots[i].HasSave)
                    return slots[i];
            return default;
        }

        public LoadOperationResult LoadTopManualSlot()
        {
            int top = GetTopManualSlotIndex();
            if (top < 1)
                return new LoadOperationResult { Success = false, Message = "Belum ada simpanan manual." };
            return LoadManualSlot(top);
        }

        public SaveOperationResult SaveAutosave(GameState state)
        {
            return WriteAtomic(AutosavePath, state);
        }

        public SaveOperationResult SaveDayStartCheckpoint(GameState state)
        {
            return WriteAtomic(DayStartPath, state);
        }

        public bool HasAnySave() => File.Exists(AutosavePath) || File.Exists(DayStartPath);
        public bool HasAutosave() => File.Exists(AutosavePath);
        public bool HasDayStartCheckpoint() => File.Exists(DayStartPath);

        public LoadOperationResult LoadAutosave(bool allowFallbackToDayStart = true)
        {
            if (TryReadState(AutosavePath, out var state, out string err))
            {
                return new LoadOperationResult
                {
                    Success = true,
                    LoadedFromDayStartFallback = false,
                    State = state,
                    Message = $"Autosave terakhir: Hari {state.day} · {state.FormattedTime} ({state.session})"
                };
            }

            if (allowFallbackToDayStart && TryReadState(DayStartPath, out var fallback, out string fbErr))
            {
                return new LoadOperationResult
                {
                    Success = true,
                    LoadedFromDayStartFallback = true,
                    State = fallback,
                    Message = $"Autosave tidak terbaca ({err}). Tersedia awal hari: Hari {fallback.day} · 08:00 (Pagi)."
                };
            }

            return new LoadOperationResult
            {
                Success = false,
                LoadedFromDayStartFallback = false,
                State = null,
                Message = "Simpanan tidak terbaca. Mulai permainan baru diperlukan."
            };
        }

        public LoadOperationResult LoadDayStartCheckpoint()
        {
            if (TryReadState(DayStartPath, out var state, out string err))
            {
                return new LoadOperationResult
                {
                    Success = true,
                    LoadedFromDayStartFallback = false,
                    State = state,
                    Message = $"Awal hari: Hari {state.day} · 08:00 (Pagi)"
                };
            }

            return new LoadOperationResult
            {
                Success = false,
                LoadedFromDayStartFallback = false,
                State = null,
                Message = $"Checkpoint awal hari tidak terbaca ({err})."
            };
        }

        public void DeleteAllSaves()
        {
            TryDelete(AutosavePath);
            TryDelete(DayStartPath);
            TryDelete(AutosavePath + ".tmp");
            TryDelete(DayStartPath + ".tmp");
            for (int i = 1; i <= ManualSlotCount; i++)
                DeleteManualSlot(i);
        }

        SaveOperationResult WriteAtomic(string targetPath, GameState state)
        {
            string tempPath = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                byte[] payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(state, true));
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(payload, 0, payload.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(targetPath))
                    File.Replace(tempPath, targetPath, null);
                else
                    File.Move(tempPath, targetPath);

                return new SaveOperationResult { Success = true, Message = "Tersimpan." };
            }
            catch (Exception ex)
            {
                return new SaveOperationResult
                {
                    Success = false,
                    Message = "Progres terbaru belum tersimpan: " + ex.Message
                };
            }
            finally
            {
                try { TryDelete(tempPath); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        static bool TryReadState(string path, out GameState state, out string error)
        {
            state = null;
            if (!File.Exists(path))
            {
                error = "file tidak ditemukan";
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "file kosong";
                    return false;
                }

                var parsed = JsonUtility.FromJson<GameState>(json);
                if (parsed == null || parsed.saveVersion <= 0 || parsed.day < GameState.MinDay || parsed.day > GameState.MaxDay)
                {
                    error = "format simpanan tidak valid";
                    return false;
                }

                parsed.ClampStats();
                state = parsed;
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        static void TryDelete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
