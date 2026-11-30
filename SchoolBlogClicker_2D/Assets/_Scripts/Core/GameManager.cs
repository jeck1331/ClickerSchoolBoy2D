using System;
using System.Collections;
using System.Collections.Generic;
using _Scripts.Models.Save;
using JetBrains.Annotations;
using UnityEngine;

public class GameManager : Singleton<GameManager>, IInitialize
{
    private const double MaxOfflineIncomeSeconds = 24 * 60 * 60;

    private SaveGameSystem _saveGameSystem;
    private int coinRemainder;
    private int incomeRate;
    private double lastIncomeTime;
    private double pendingIncomeUnits;
    private DateTime? pauseStartedUtc;
    [CanBeNull] private Coroutine _autoSaveCoroutine;
    [CanBeNull] private Coroutine _incomeCoroutine;

    [SerializeField] private ObserverSO scoreObserver;
    [SerializeField] private ObserverSO powerObserver;
    [SerializeField] private ObserverSO incomeObserver;

    [SerializeField] private ULongValue scoreValue;
    [SerializeField] private UIntValue powerValue;
    [SerializeField] private UIntValue incomeValue;
    
    [SerializeField] private UpgradeClickItemSO upgradeClickItem;
    [SerializeField] private UpgradeIncomeItemSO upgradeIncomeItem;
    
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private UpgradeManager upgradeManager;

    [SerializeField] private NotificationController _notificationController;
    [SerializeField] private NotificationController secondaryNotification;
    [SerializeField] private GameObject clickUpgradeBadge;
    [SerializeField] private GameObject incomeUpgradeBadge;

    private bool upgradeAvailabilityDirty;
    private bool clickUpgradeAvailable;
    private bool incomeUpgradeAvailable;
    private bool clickNotificationPending;
    private bool incomeNotificationPending;
    private readonly Queue<AchievementItem> achievementNotifications = new();

    public AchievementSystem Achievements { get; private set; }
    public long OfflineIncomeCoins { get; private set; }

    void IInitialize.Initialize()
    {
        _saveGameSystem = new SaveGameSystem();
        RuntimeSavedGameData rgd = _saveGameSystem.Load();
        
        shopManager.FillDataFromSave(rgd.UpgradeIncomeTree);
        upgradeManager.FillDataFromSave(rgd.UpgradeClickTree);
        
        coinRemainder = System.Math.Clamp(rgd.CoinRemainder, 0, UIntValue.UnitsPerCoin - 1);
        scoreValue.Value = rgd.Coins;
        powerValue.Value = upgradeManager.GetPowerValue();
        incomeValue.Value = shopManager.GetIncomeValue();
        // Returning from another scene in this session does not count as offline time.
        CreditOfflineIncome(rgd.LastTimeExit, SaveGameSystem.SessionStartedUtc);
        _saveGameSystem.Save(CurrentGameData());

        var catalog = Resources.Load<AchievementItemsSO>("StaticData/AchievementItems");
        Achievements = new AchievementSystem(catalog, ReadAchievementMetric);
        Achievements.Unlocked += achievementNotifications.Enqueue;
        RefreshAchievements();
        MarkUpgradeAvailabilityDirty();
    }

    private SavedGameData CurrentGameData() => new SavedGameData
    {
        Coins = scoreValue.Value,
        CoinRemainder = coinRemainder,
        CoinRemainderScale = UIntValue.UnitsPerCoin,
        LastTimeExit = pauseStartedUtc ?? DateTime.UtcNow,
        UpgradeClickTree = upgradeManager.GetDataToSave(),
        UpgradeIncomeTree = shopManager.GetDataToSave()
    };

    private IEnumerator AutoSave_Coroutine()
    {
        var interval = new WaitForSeconds(30);
        while (true)
        {
            yield return interval;

            if (!pauseStartedUtc.HasValue)
                SaveProgress();
        }
    }

    private void SaveProgress()
    {
        CreditIncomeUntil(Time.timeAsDouble);
        _saveGameSystem.Save(CurrentGameData());
    }

    private void CreditOfflineIncome(DateTime sinceUtc, DateTime untilUtc)
    {
        if (sinceUtc == default || incomeValue.Value <= 0) return;

        double seconds = Math.Clamp((untilUtc - sinceUtc).TotalSeconds, 0, MaxOfflineIncomeSeconds);
        long units = (long)(incomeValue.Value * seconds);
        if (units == 0) return;

        OfflineIncomeCoins += EarnCoinUnits(units);
    }

    private void OnApplicationPause(bool paused)
    {
        if (_saveGameSystem == null || !isActiveAndEnabled || paused == pauseStartedUtc.HasValue) return;

        if (paused)
        {
            CreditIncomeUntil(Time.timeAsDouble);
            pauseStartedUtc = DateTime.UtcNow;
        }
        else
        {
            DateTime sinceUtc = pauseStartedUtc.Value;
            pauseStartedUtc = null;
            lastIncomeTime = Time.timeAsDouble;
            CreditOfflineIncome(sinceUtc, DateTime.UtcNow);
        }

        SaveProgress();
    }
    
    private IEnumerator Income_Coroutine()
    {
        var interval = new WaitForSeconds(0.2f);
        while (true)
        {
            yield return interval;
            CreditIncomeUntil(Time.timeAsDouble);
        }
    }

    private void OnEnable()
    {
        SaveGameSystem.TrackExitOutsideMainScene(false);
        incomeObserver.OnValueChanged += IncomeUpdate;
        scoreObserver.OnValueChanged += MarkUpgradeAvailabilityDirty;
        GameEvents.OnUpgradePurchased += MarkUpgradeAvailabilityDirty;
        powerObserver.OnValueChanged += RefreshAchievements;
        incomeObserver.OnValueChanged += RefreshAchievements;
        GameEvents.OnUpgradePurchased += RefreshAchievements;
        
        Debug.Log($"Start income {scoreValue.Value}");
        scoreObserver.Changing();
        powerObserver.Changing();

        IncomeUpdate();

        _autoSaveCoroutine = StartCoroutine(AutoSave_Coroutine());
    }

    private void MarkUpgradeAvailabilityDirty() => upgradeAvailabilityDirty = true;

    private void RefreshAchievements() => Achievements?.Refresh();

    private decimal ReadAchievementMetric(AchievementItem achievement) => achievement.Metric switch
    {
        AchievementMetric.ClickUpgradeCount => upgradeManager.GetOwnedUpgradeCount(achievement.UpgradeId),
        AchievementMetric.IncomeUpgradeCount => shopManager.GetOwnedUpgradeCount(achievement.UpgradeId),
        AchievementMetric.ClickPower => powerValue.CoinValue,
        AchievementMetric.PassiveIncome => incomeValue.CoinValue,
        _ => 0
    };

    private void LateUpdate()
    {
        if (upgradeAvailabilityDirty)
        {
            upgradeAvailabilityDirty = false;
            RefreshUpgradeAvailability();
        }

        while (achievementNotifications.Count > 0 && GetFreeNotification() is { } notification)
            notification.ShowAchievementNotification(achievementNotifications.Dequeue(), _notificationController);

        if (clickNotificationPending && TryShowUpgradeNotification(isIncome: false))
            clickNotificationPending = false;
        if (incomeNotificationPending && TryShowUpgradeNotification(isIncome: true))
            incomeNotificationPending = false;
    }

    private bool TryShowUpgradeNotification(bool isIncome)
    {
        if ((_notificationController != null && _notificationController.IsShowingUpgrade(isIncome)) ||
            (secondaryNotification != null && secondaryNotification.IsShowingUpgrade(isIncome)))
            return true;

        var notification = GetFreeNotification();
        if (notification == null) return false;

        notification.ShowUpgradeNotification(isIncome, _notificationController);
        return true;
    }

    private NotificationController GetFreeNotification()
    {
        if (IsFree(_notificationController)) return _notificationController;
        if (IsFree(secondaryNotification)) return secondaryNotification;
        return null;

        static bool IsFree(NotificationController notification) =>
            notification != null && notification.enabled && !notification.gameObject.activeSelf &&
            (notification.transform.parent == null || notification.transform.parent.gameObject.activeInHierarchy);
    }

    private void RefreshUpgradeAvailability()
    {
        long score = scoreValue.Value;
        bool canBuyClick = HasAvailableClickUpgrade(score);
        bool canBuyIncome = HasAvailableIncomeUpgrade(score);

        clickNotificationPending = canBuyClick && (clickNotificationPending || !clickUpgradeAvailable);
        incomeNotificationPending = canBuyIncome && (incomeNotificationPending || !incomeUpgradeAvailable);
        clickUpgradeAvailable = canBuyClick;
        incomeUpgradeAvailable = canBuyIncome;

        if (clickUpgradeBadge != null)
            clickUpgradeBadge.SetActive(canBuyClick);
        if (incomeUpgradeBadge != null)
            incomeUpgradeBadge.SetActive(canBuyIncome);
    }

    private bool HasAvailableClickUpgrade(long score)
    {
        foreach (var upgrade in upgradeClickItem.Upgrades)
        {
            var state = upgradeManager.GetStateItem(upgrade.Id);
            if (state.IsSecret)
                UpgradeEconomyService.TryUnlockByPreviousId(state, upgradeManager.GetPreviousStateItem(upgrade.Id));
            if (UpgradeEconomyService.CanBuyClickUpgrade(upgrade, state, score))
                return true;
        }

        return false;
    }

    private bool HasAvailableIncomeUpgrade(long score)
    {
        foreach (var upgrade in upgradeIncomeItem.Upgrades)
        {
            var state = shopManager.GetStateItem(upgrade.Id);
            if (state.IsSecret)
                UpgradeEconomyService.TryUnlockByPreviousId(state, shopManager.GetPreviousStateItem(upgrade.Id));
            if (UpgradeEconomyService.CanBuyIncomeUpgrade(upgrade, state, score))
                return true;
        }

        return false;
    }

    private void IncomeUpdate()
    {
        CreditIncomeUntil(Time.timeAsDouble);
        incomeRate = incomeValue.Value;
        if (incomeRate > 0 && _incomeCoroutine == null)
            _incomeCoroutine = StartCoroutine(Income_Coroutine());
        else if (incomeRate == 0 && _incomeCoroutine != null)
        {
            StopCoroutine(_incomeCoroutine);
            _incomeCoroutine = null;
        }
    }

    private void CreditIncomeUntil(double now)
    {
        if (pauseStartedUtc.HasValue) return;

        if (incomeRate > 0)
            pendingIncomeUnits += incomeRate * (now - lastIncomeTime);

        lastIncomeTime = now;
        long earnedUnits = (long)pendingIncomeUnits;
        if (earnedUnits == 0) return;

        pendingIncomeUnits -= earnedUnits;
        EarnCoinUnits(earnedUnits);
    }
    
    private void OnDisable()
    {
        incomeObserver.OnValueChanged -= IncomeUpdate;
        scoreObserver.OnValueChanged -= MarkUpgradeAvailabilityDirty;
        GameEvents.OnUpgradePurchased -= MarkUpgradeAvailabilityDirty;
        powerObserver.OnValueChanged -= RefreshAchievements;
        incomeObserver.OnValueChanged -= RefreshAchievements;
        GameEvents.OnUpgradePurchased -= RefreshAchievements;
        
        if (_autoSaveCoroutine != null)
        {
            StopCoroutine(_autoSaveCoroutine);
            _autoSaveCoroutine = null;
        }
        if (_incomeCoroutine != null)
        {
            StopCoroutine(_incomeCoroutine);
            _incomeCoroutine = null;
        }

        if (_saveGameSystem != null)
        {
            SaveProgress();
            if (!pauseStartedUtc.HasValue)
                SaveGameSystem.TrackExitOutsideMainScene(true);
        }
        incomeRate = 0;
    }

    public long EarnCoinUnits(long units)
    {
        int remainder = coinRemainder + (int)(units % UIntValue.UnitsPerCoin);
        long coins = units / UIntValue.UnitsPerCoin + remainder / UIntValue.UnitsPerCoin;
        coinRemainder = remainder % UIntValue.UnitsPerCoin;
        long credited = System.Math.Min(coins, long.MaxValue - System.Math.Max(0, scoreValue.Value));
        scoreValue.Value += credited;
        return credited;
    }

    public void ResetData()
    {
        incomeRate = 0;
        pendingIncomeUnits = 0;
        coinRemainder = 0;
        OfflineIncomeCoins = 0;
        scoreValue.Value = 0;
        shopManager.Reset();
        upgradeManager.Reset();
        MarkUpgradeAvailabilityDirty();
        powerValue.Value = upgradeManager.GetPowerValue();
        incomeValue.Value = shopManager.GetIncomeValue();
        Achievements.Reset();
        achievementNotifications.Clear();
        _notificationController?.HideNotification();
        secondaryNotification?.HideNotification();
        LocalLeaderboardProvider.ClearBestScore();

        SaveProgress();
        PlayerPrefs.Save();
    }

    public void AddCoinsAndSave(long amount)
    {
        if (amount < 0) throw new System.ArgumentOutOfRangeException(nameof(amount));
        CreditIncomeUntil(Time.timeAsDouble);
        SavedGameData data = CurrentGameData();
        data.Coins += System.Math.Min(amount, long.MaxValue - System.Math.Max(0L, data.Coins));
        _saveGameSystem.Save(data);
        scoreValue.Value = data.Coins;
    }
}
