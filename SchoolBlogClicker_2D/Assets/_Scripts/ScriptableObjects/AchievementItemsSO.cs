using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/Achievements/Achievement Items")]
public sealed class AchievementItemsSO : ScriptableObject
{
    [SerializeField] private AchievementItem[] items = Array.Empty<AchievementItem>();

    public IReadOnlyList<AchievementItem> Items => items;
}

public enum AchievementMetric
{
    ClickUpgradeCount,
    IncomeUpgradeCount,
    ClickPower,
    PassiveIncome
}

[Serializable]
public sealed class AchievementItem
{
    [Tooltip("Unique save ID. Keep it stable after release.")]
    [SerializeField] private string id;
    [SerializeField] private Sprite icon;
    [SerializeField] private string title;
    [SerializeField] private string russianTitle;
    [SerializeField, TextArea] private string description;
    [SerializeField, TextArea] private string russianDescription;
    [SerializeField] private AchievementMetric metric;
    [Tooltip("For upgrade counts only. Use -1 to count all upgrades of this type.")]
    [SerializeField, Min(-1)] private int upgradeId = -1;
    [Tooltip("For click power and passive income, use the value shown on the HUD.")]
    [SerializeField, Min(1)] private int target = 1;

    public string Id => id;
    public Sprite Icon => icon;
    public string Title => GameText.Choose(title, string.IsNullOrWhiteSpace(russianTitle) ? title : russianTitle);
    public string Description => GameText.Choose(description,
        string.IsNullOrWhiteSpace(russianDescription) ? description : russianDescription);
    public AchievementMetric Metric => metric;
    public int UpgradeId => upgradeId;
    public int Target => target;
}
