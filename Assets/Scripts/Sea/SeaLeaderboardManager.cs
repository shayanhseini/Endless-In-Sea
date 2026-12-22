using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent Time-Trial Leaderboard for Endless In Sea (WebGL & Desktop PlayerPrefs JSON).
/// Ranks players strictly by fastest completion time (equivalently highest remaining time).
/// </summary>
public static class SeaLeaderboardManager
{
    private const string StorageKey = "EndlessInSea_TimeRecords_v1";
    private const string PlayerCounterKey = "EndlessInSea_PlayerCounter_v1";
    public const int MaxEntries = 8;

    [Serializable]
    public class TimeRecordEntry
    {
        public string id;
        public string playerName;
        public float completionTime;
        public float remainingTime;
        public int vesselType;
        public int difficulty;
    }

    [Serializable]
    private class RecordWrapper
    {
        public List<TimeRecordEntry> entries = new List<TimeRecordEntry>();
    }

    private static List<TimeRecordEntry> cachedEntries;

    private static List<TimeRecordEntry> EnsureLoaded()
    {
        if (cachedEntries != null)
            return cachedEntries;

        cachedEntries = new List<TimeRecordEntry>();
        string json = PlayerPrefs.GetString(StorageKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                RecordWrapper wrapper = JsonUtility.FromJson<RecordWrapper>(json);
                if (wrapper != null && wrapper.entries != null)
                    cachedEntries = wrapper.entries;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SeaLeaderboard] Failed to parse saved records: {ex.Message}");
            }
        }

        SortAndTrim();
        return cachedEntries;
    }

    private static void Save()
    {
        SortAndTrim();
        RecordWrapper wrapper = new RecordWrapper { entries = cachedEntries };
        PlayerPrefs.SetString(StorageKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    private static void SortAndTrim()
    {
        if (cachedEntries == null) return;
        // Fastest completion time first; tie-breaker: highest remaining time
        cachedEntries.Sort((a, b) =>
        {
            int cmp = a.completionTime.CompareTo(b.completionTime);
            if (cmp != 0) return cmp;
            return b.remainingTime.CompareTo(a.remainingTime);
        });
        if (cachedEntries.Count > MaxEntries)
            cachedEntries.RemoveRange(MaxEntries, cachedEntries.Count - MaxEntries);
    }

    public static IReadOnlyList<TimeRecordEntry> GetRecords()
    {
        return EnsureLoaded();
    }

    public static TimeRecordEntry GetBestRecord()
    {
        List<TimeRecordEntry> list = EnsureLoaded();
        return list.Count > 0 ? list[0] : null;
    }

    public static string GetNextDefaultPlayerName()
    {
        int next = PlayerPrefs.GetInt(PlayerCounterKey, 1);
        return $"بازیکن {next}";
    }

    private static void IncrementPlayerCounter()
    {
        int next = PlayerPrefs.GetInt(PlayerCounterKey, 1) + 1;
        PlayerPrefs.SetInt(PlayerCounterKey, next);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Adds a completed run to the leaderboard, persists it, and outputs its unique entry ID.
    /// Returns the 1-based rank (1..MaxEntries), or -1 if slower than the current top 8.
    /// </summary>
    public static int AddRecord(
        string playerName,
        float completionTime,
        float remainingTime,
        VesselType vessel,
        GameDifficulty difficulty,
        out string entryId)
    {
        List<TimeRecordEntry> list = EnsureLoaded();

        string cleanName = string.IsNullOrWhiteSpace(playerName)
            ? GetNextDefaultPlayerName()
            : playerName.Trim();

        IncrementPlayerCounter();

        entryId = Guid.NewGuid().ToString("N");
        TimeRecordEntry entry = new TimeRecordEntry
        {
            id = entryId,
            playerName = cleanName,
            completionTime = Mathf.Max(0.1f, completionTime),
            remainingTime = Mathf.Max(0f, remainingTime),
            vesselType = (int)vessel,
            difficulty = (int)difficulty
        };

        list.Add(entry);
        Save();

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].id == entryId)
                return i + 1;
        }
        return -1;
    }

    public static bool RenameRecord(string entryId, string newName)
    {
        if (string.IsNullOrEmpty(entryId) || string.IsNullOrWhiteSpace(newName))
            return false;

        List<TimeRecordEntry> list = EnsureLoaded();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].id == entryId)
            {
                list[i].playerName = newName.Trim();
                Save();
                return true;
            }
        }
        return false;
    }

    public static void ClearAllRecords()
    {
        cachedEntries = new List<TimeRecordEntry>();
        PlayerPrefs.DeleteKey(StorageKey);
        PlayerPrefs.SetInt(PlayerCounterKey, 1);
        PlayerPrefs.Save();
    }

    public static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int mins = Mathf.FloorToInt(seconds / 60f);
        float secs = seconds - mins * 60f;
        return $"{mins:00}:{secs:00.0}";
    }

    public static string FormatClock(float seconds)
    {
        int totalSec = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return $"{totalSec / 60:00}:{totalSec % 60:00}";
    }

    public static string GetVesselPersianName(int vesselType)
    {
        return SeaVesselProfile.GetPersianName((VesselType)Mathf.Clamp(vesselType, 0, SeaVesselProfile.VesselCount - 1));
    }
}
