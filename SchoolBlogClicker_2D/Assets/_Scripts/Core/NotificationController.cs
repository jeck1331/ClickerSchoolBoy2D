using TMPro;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class NotificationController : MonoBehaviour
{
    private static readonly int ViewingState = Animator.StringToHash("Base Layer.NotificationViewing");

    [SerializeField] private TMP_Text messageText;
    [SerializeField] private string clickUpgradeEnglish = "Click upgrade available";
    [SerializeField] private string clickUpgradeRussian = "Доступно улучшение клика";
    [SerializeField] private string incomeUpgradeEnglish = "Income upgrade available";
    [SerializeField] private string incomeUpgradeRussian = "Доступно улучшение дохода";

    private Animator _animator;
    private bool isIncomeUpgrade;
    private NotificationController messageSource;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        SettingsService.LanguageChanged += RefreshMessage;
        RefreshMessage();
        _animator.Play(ViewingState, 0, 0f);
    }

    private void OnDisable() => SettingsService.LanguageChanged -= RefreshMessage;

    public bool IsShowingUpgrade(bool isIncome) =>
        gameObject.activeSelf && isIncomeUpgrade == isIncome;

    public void ShowUpgradeNotification(bool isIncome, NotificationController source = null)
    {
        isIncomeUpgrade = isIncome;
        messageSource = source;
        gameObject.SetActive(true);
    }

    private void RefreshMessage()
    {
        if (messageText == null) return;

        var source = messageSource != null ? messageSource : this;
        messageText.text = source.GetUpgradeMessage(isIncomeUpgrade);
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
