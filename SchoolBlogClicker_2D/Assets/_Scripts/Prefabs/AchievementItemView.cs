using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AchievementItemView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text description;
    [SerializeField] private TMP_Text goal;
    [SerializeField] private Image lockedOverlay;
    [SerializeField] private Outline unlockedOutline;

    public void Refresh(AchievementItem item, decimal progress)
    {
        icon.sprite = item.Icon;
        icon.enabled = item.Icon != null;
        title.text = item.Title;
        description.text = item.Description;
        goal.text = $"{GameText.Number(progress)}/{GameText.Number(item.Target)}";

        bool unlocked = progress >= item.Target;
        lockedOverlay.enabled = !unlocked;
        unlockedOutline.enabled = unlocked;
    }
}
