using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class AchievementSystem
{
    private const string SaveKeyPrefix = "achievement.items.";

    private readonly List<AchievementItem> items = new();
    private readonly HashSet<string> unlocked = new(StringComparer.Ordinal);
    private readonly Dictionary<AchievementItem, decimal> progress = new();
    private readonly Func<AchievementItem, decimal> readMetric;

    public IReadOnlyList<AchievementItem> Items => items;
    public event Action<AchievementItem> Unlocked;
    public event Action ProgressChanged;

    public AchievementSystem(AchievementItemsSO catalog, Func<AchievementItem, decimal> readMetric)
    {
        this.readMetric = readMetric;
        if (catalog == null) return;

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in catalog.Items)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.Id) || item.Target <= 0 || !ids.Add(item.Id))
            {
                Debug.LogWarning($"Invalid or duplicate achievement ID: '{item?.Id}'.", catalog);
                continue;
            }

            items.Add(item);
            if (PlayerPrefs.GetInt(SaveKeyPrefix + item.Id) == 1)
                unlocked.Add(item.Id);
        }
    }

    public decimal GetProgress(AchievementItem item) =>
        progress.TryGetValue(item, out decimal value) ? value : 0;

    public void Reset()
    {
        foreach (string id in unlocked)
            PlayerPrefs.DeleteKey(SaveKeyPrefix + id);

        unlocked.Clear();
        Refresh();
    }

    public void Refresh()
    {
        bool changed = false;
        bool unlockedAny = false;

        foreach (var item in items)
        {
            bool alreadyUnlocked = unlocked.Contains(item.Id);
            decimal current = alreadyUnlocked ? item.Target : Math.Clamp(readMetric(item), 0, item.Target);
            changed |= current != GetProgress(item);
            progress[item] = current;

            if (alreadyUnlocked || current < item.Target) continue;

            unlocked.Add(item.Id);
            PlayerPrefs.SetInt(SaveKeyPrefix + item.Id, 1);
            unlockedAny = true;
            Unlocked?.Invoke(item);
        }

        if (unlockedAny) PlayerPrefs.Save();
        if (changed) ProgressChanged?.Invoke();
    }
}
