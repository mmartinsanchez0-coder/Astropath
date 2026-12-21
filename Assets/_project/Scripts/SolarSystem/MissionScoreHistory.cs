using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>Maintains the current scoring streak and the five highest-scoring streaks on the device.</summary>
public static class MissionScoreHistory
{
    public enum Outcome { Success, WrongDestination, AsteroidCrash, SolarCrash, Abandoned }

    [Serializable]
    public class Record
    {
        public string dateUtc, targetId, arrivalId, streakId;
        public int level, points, asteroidPoints, streakTotal, durationSeconds, streakMissions;
        public Outcome outcome;
    }

    [Serializable]
    sealed class State
    {
        public int currentScore, bestScore, asteroidMask, streakMissions, historyVersion;
        public string currentStreakId;
        public bool missionActive;
        public Record activeMission;
        public List<Record> records = new List<Record>();
    }

    static State _state;
    static Record _lastRecord;
    const int MaxHistoryRecords = 5;
    static double _startedAt;
    static string HistoryPath => Path.Combine(Application.persistentDataPath, "astropath-history.json");

    public static int CurrentScore { get { Load(); return _state.currentScore; } }
    public static int BestScore { get { Load(); return _state.bestScore; } }
    public static IReadOnlyList<Record> Records { get { Load(); return _state.records; } }
    public static Record LastRecord { get { Load(); return _lastRecord; } }

    /// <summary>
    /// Opens the saved history and closes an interrupted mission as abandoned if the app previously stopped during flight.
    /// </summary>
    static void Load()
    {
        if (_state != null) return;
        _state = new State();
        string path = HistoryPath;
        try
        {
            if (File.Exists(path)) _state = JsonUtility.FromJson<State>(File.ReadAllText(path)) ?? new State();
            else if (File.Exists(path + ".bak")) _state = JsonUtility.FromJson<State>(File.ReadAllText(path + ".bak")) ?? new State();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Astropath could not read mission history: " + ex.Message);
            try
            {
                if (File.Exists(path + ".bak")) _state = JsonUtility.FromJson<State>(File.ReadAllText(path + ".bak")) ?? new State();
            }
            catch (Exception backupError) { Debug.LogWarning("Astropath could not read history backup: " + backupError.Message); }
        }
        if (_state.records == null) _state.records = new List<Record>();
        if (_state.historyVersion == 0)
        {
            MigrateMissionHistory();
            Save(refreshBackup: true);
        }
        if (_state.missionActive && _state.activeMission != null)
        {
            double elapsed = 0;
            if (DateTime.TryParse(_state.activeMission.dateUtc, out DateTime date))
                elapsed = Math.Max(0, (DateTime.UtcNow - date.ToUniversalTime()).TotalSeconds);
            EndMissionInternal(Outcome.Abandoned, null, 0, (int)Math.Min(int.MaxValue, elapsed));
        }
    }

    /// <summary>
    /// Converts the former chronological mission history into one ranked result per scoring streak.
    /// </summary>
    static void MigrateMissionHistory()
    {
        List<Record> previous = _state.records;
        _state.records = new List<Record>();
        string streakId = null;
        int completed = 0;
        foreach (Record record in previous)
        {
            if (string.IsNullOrEmpty(streakId)) streakId = Guid.NewGuid().ToString("N");
            if (record.outcome == Outcome.Success) completed++;
            record.streakId = streakId;
            record.streakMissions = completed;
            UpdateRanking(record);
            if (record.outcome != Outcome.Success)
            {
                streakId = null;
                completed = 0;
            }
        }
        _state.currentStreakId = streakId;
        _state.streakMissions = completed;
        _state.historyVersion = 1;
    }

    /// <summary>
    /// Replaces the result of the same streak, ranks higher scores first and retains a maximum of five entries.
    /// </summary>
    static void UpdateRanking(Record record)
    {
        _state.records.RemoveAll(item => item.streakId == record.streakId);
        if (record.streakTotal > 0) _state.records.Add(record);
        _state.records.Sort((a, b) =>
        {
            int scoreOrder = b.streakTotal.CompareTo(a.streakTotal);
            return scoreOrder != 0 ? scoreOrder : string.CompareOrdinal(b.dateUtc, a.dateUtc);
        });
        if (_state.records.Count > MaxHistoryRecords)
            _state.records.RemoveRange(MaxHistoryRecords, _state.records.Count - MaxHistoryRecords);
    }

    /// <summary>
    /// Starts a new mission at the existing streak score and saves its initial state for crash recovery.
    /// </summary>
    public static void BeginMission(int level, string targetId)
    {
        Load();
        if (_state.missionActive) FinishMission(Outcome.Abandoned, null, 0);
        if (string.IsNullOrEmpty(_state.currentStreakId)) _state.currentStreakId = Guid.NewGuid().ToString("N");
        _state.activeMission = new Record { level = level, targetId = targetId, dateUtc = DateTime.UtcNow.ToString("o") };
        _state.missionActive = true;
        _state.asteroidMask = 0;
        _startedAt = Time.timeAsDouble;
        Save();
    }

    /// <summary>
    /// Credits four points once per mission after every required asteroid band has been crossed safely.
    /// </summary>
    public static bool AwardAsteroidBonus()
    {
        Load();
        if (!_state.missionActive || _state.activeMission == null || _state.asteroidMask != 0) return false;
        _state.asteroidMask = 1;
        _state.activeMission.asteroidPoints += 4;
        _state.activeMission.points += 4;
        _state.currentScore += 4;
        _state.bestScore = Math.Max(_state.bestScore, _state.currentScore);
        Save();
        return true;
    }

    /// <summary>
    /// Records a mission result once, adding destination points on success and resetting the next streak after failure.
    /// </summary>
    public static Record FinishMission(Outcome outcome, string arrivalId, int destinationPoints)
    {
        Load();
        if (!_state.missionActive || _state.activeMission == null) return null;
        return EndMissionInternal(outcome, arrivalId, destinationPoints,
            (int)Math.Min(int.MaxValue, Math.Max(0, Time.timeAsDouble - _startedAt)));
    }

    /// <summary>
    /// Finalizes the active record, preserves the completed streak total and persists the resulting state.
    /// </summary>
    static Record EndMissionInternal(Outcome outcome, string arrivalId, int destinationPoints, int seconds)
    {
        Record record = _state.activeMission;
        record.outcome = outcome;
        record.arrivalId = arrivalId;
        record.durationSeconds = seconds;
        if (outcome == Outcome.Success)
        {
            record.points += destinationPoints;
            _state.currentScore += destinationPoints;
            _state.streakMissions++;
        }
        if (string.IsNullOrEmpty(_state.currentStreakId)) _state.currentStreakId = Guid.NewGuid().ToString("N");
        record.streakId = _state.currentStreakId;
        record.streakMissions = _state.streakMissions;
        record.streakTotal = _state.currentScore;
        _state.bestScore = Math.Max(_state.bestScore, record.streakTotal);
        UpdateRanking(record);
        _lastRecord = record;
        _state.activeMission = null;
        _state.missionActive = false;
        _state.asteroidMask = 0;
        if (outcome != Outcome.Success)
        {
            _state.currentScore = 0;
            _state.currentStreakId = null;
            _state.streakMissions = 0;
        }
        Save();
        return record;
    }

    /// <summary>
    /// Writes the history to the application's private storage, keeping the previous file as a recovery backup.
    /// </summary>
    static void Save(bool refreshBackup = false)
    {
        string path = HistoryPath;
        string temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temporary, JsonUtility.ToJson(_state));
            if (!File.Exists(path)) File.Move(temporary, path);
            else
            {
                try { File.Replace(temporary, path, path + ".bak"); }
                catch (Exception ex) when (ex is PlatformNotSupportedException || ex is IOException)
                {
                    File.Copy(path, path + ".bak", true);
                    File.Copy(temporary, path, true);
                    File.Delete(temporary);
                }
            }
            if (refreshBackup) File.Copy(path, path + ".bak", true);
        }
        catch (Exception ex) { Debug.LogWarning("Astropath could not save mission history: " + ex.Message); }
    }
}
