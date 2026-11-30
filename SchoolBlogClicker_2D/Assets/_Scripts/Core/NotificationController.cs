using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Animator))]
public class NotificationController : MonoBehaviour
{
    private static readonly int ViewingState = Animator.StringToHash("Base Layer.NotificationViewing");

    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image notificationIcon;
    [SerializeField] private string achievementEnglish = "Achievement unlocked";
    [SerializeField] private string achievementRussian = "\u0414\u043e\u0441\u0442\u0438\u0436\u0435\u043d\u0438\u0435 \u043f\u043e\u043b\u0443\u0447\u0435\u043d\u043e";
    [SerializeField] private string clickUpgradeEnglish = "Click upgrade available";
    [SerializeField] private string clickUpgradeRussian = "Доступно улучшение клика";
    [SerializeField] private string incomeUpgradeEnglish = "Income upgrade available";
    [SerializeField] private string incomeUpgradeRussian = "Доступно улучшение дохода";

    private Animator _animator;
    private Sprite defaultIcon;
    private bool defaultPreserveAspect;
    private bool hasNotification;
    private bool isIncomeUpgrade;
    private AchievementItem achievement;
    private NotificationController messageSource;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (notificationIcon == null && transform.Find("Image") is { } iconTransform)
            notificationIcon = iconTransform.GetComponent<Image>();
        if (notificationIcon != null)
        {
            defaultIcon = notificationIcon.sprite;
            defaultPreserveAspect = notificationIcon.preserveAspect;
        }
    }

    private void OnEnable()
    {
        if (!hasNotification)
        {
            HideNotification();
            return;
        }

        SettingsService.LanguageChanged += RefreshMessage;
        RefreshMessage();
        if (notificationIcon != null)
        {
            var achievementIcon = achievement?.Icon;
            notificationIcon.sprite = achievementIcon != null ? achievementIcon : defaultIcon;
            notificationIcon.preserveAspect = achievementIcon != null || defaultPreserveAspect;
        }
        _animator.Play(ViewingState, 0, 0f);
    }

    private void OnDisable()
    {
        SettingsService.LanguageChanged -= RefreshMessage;
        hasNotification = false;
    }

    public bool IsShowingUpgrade(bool isIncome) =>
        hasNotification && isActiveAndEnabled && achievement == null && isIncomeUpgrade == isIncome;

    public void ShowUpgradeNotification(bool isIncome, NotificationController source = null)
    {
        achievement = null;
        isIncomeUpgrade = isIncome;
        messageSource = source;
        hasNotification = true;
        gameObject.SetActive(true);
    }

    public void ShowAchievementNotification(AchievementItem item, NotificationController source = null)
    {
        achievement = item;
        messageSource = source;
        hasNotification = true;
        gameObject.SetActive(true);
    }

    private void RefreshMessage()
    {
        if (messageText == null) return;

        var source = messageSource != null ? messageSource : this;
        messageText.text = achievement == null
            ? source.GetUpgradeMessage(isIncomeUpgrade)
            : $"{GameText.Choose(source.achievementEnglish, source.achievementRussian)}: {achievement.Title}";
    }

    private string GetUpgradeMessage(bool isIncome)
    {
        return isIncome
            ? GameText.Choose(incomeUpgradeEnglish, incomeUpgradeRussian)
            : GameText.Choose(clickUpgradeEnglish, clickUpgradeRussian);
    }

    public void HideNotification()
    {
        gameObject.SetActive(false);
    }
}
