using System.IO;
using System;
using _Scripts.Models.Save;
using Newtonsoft.Json;
using UnityEngine;

public class SaveGameSystem
{
    private bool _isInitialized = false;
    private const string FileName = "wasilisk_data.json";
    private string _pathFileSave;
    private static bool trackExitOutsideMainScene;

    internal static DateTime SessionStartedUtc { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void StartSession()
    {
        SessionStartedUtc = DateTime.UtcNow;
        trackExitOutsideMainScene = false;
        Application.quitting -= SaveExitOutsideMainScene;
        Application.quitting += SaveExitOutsideMainScene;
    }

    internal static void TrackExitOutsideMainScene(bool track) => trackExitOutsideMainScene = track;

    private static void SaveExitOutsideMainScene()
    {
        if (!trackExitOutsideMainScene) return;

        var saveSystem = new SaveGameSystem();
        var data = saveSystem.LoadFromFile();
        if (data.LastTimeExit == default) return;

        data.LastTimeExit = DateTime.UtcNow;
        saveSystem.Save(data);
    }

    public void Save(SavedGameData savedGameData)
    {
        CheckPath();
        
        string json = JsonConvert.SerializeObject(savedGameData);
        string temporaryPath = _pathFileSave + ".tmp";
        File.WriteAllText(temporaryPath, json);
        if (File.Exists(_pathFileSave))
            File.Replace(temporaryPath, _pathFileSave, null);
        else
            File.Move(temporaryPath, _pathFileSave);
        Debug.Log("save");
    }

    private SavedGameData LoadFromFile()
    {
        CheckPath();
        if (!File.Exists(_pathFileSave)) return FirstLaunchData();

        try
        {
            string json = File.ReadAllText(_pathFileSave);
            if (string.IsNullOrWhiteSpace(json)) return FirstLaunchData();
            var gameData = JsonConvert.DeserializeObject<SavedGameData?>(json);
            return gameData ?? FirstLaunchData();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Save file is broken. Using defaults. Reason: {ex.Message}");
            return FirstLaunchData();
        }
    }

    public RuntimeSavedGameData Load()
    {
        Debug.Log("load");
        return new RuntimeSavedGameData(LoadFromFile());
    }

    public long AddCoins(long amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        SavedGameData data = LoadFromFile();
        data.Coins += Math.Min(amount, long.MaxValue - Math.Max(0L, data.Coins));
        Save(data);
        return data.Coins;
    }

    private void CheckPath()
    {
        if (_isInitialized) return;


        _pathFileSave = Path.Combine(Application.persistentDataPath, FileName);
        _isInitialized = true;
    }

    private SavedGameData FirstLaunchData() => new SavedGameData
    {
        Coins = 0,
        IsFirstLaunch = false,
    };
}
