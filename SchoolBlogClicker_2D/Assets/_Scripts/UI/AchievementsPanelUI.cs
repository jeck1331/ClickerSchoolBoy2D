using System.Collections.Generic;
using UnityEngine;

public sealed class AchievementsPanelUI : MonoBehaviour
{
    [SerializeField] private Transform content;
    [SerializeField] private AchievementItemView itemPrefab;

    private readonly List<AchievementItemView> rows = new();
    private AchievementSystem achievements;

    private void Start() => Bind();

    private void OnEnable() => Bind();

    private void OnDisable()
    {
        SettingsService.LanguageChanged -= Refresh;
        if (achievements == null) return;

        achievements.ProgressChanged -= Refresh;
        achievements = null;
    }

    private void Bind()
    {
        if (achievements != null || GameManager.Instance == null ||
            content == null || itemPrefab == null) return;

        achievements = GameManager.Instance.Achievements;
        if (achievements == null) return;

        achievements.ProgressChanged += Refresh;
        SettingsService.LanguageChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        var items = achievements.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (i == rows.Count)
                rows.Add(Instantiate(itemPrefab, content));

            rows[i].Refresh(items[i], achievements.GetProgress(items[i]));
        }
    }
}
