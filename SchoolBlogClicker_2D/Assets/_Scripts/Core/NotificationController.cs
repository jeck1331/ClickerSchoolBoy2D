using UnityEngine;

[RequireComponent(typeof(Animator))]
public class NotificationController : MonoBehaviour
{
    private static readonly int ViewingState = Animator.StringToHash("Base Layer.NotificationViewing");
    private Animator _animator;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        _animator.Play(ViewingState, 0, 0f);
    }

    public void HideNotification()
    {
        gameObject.SetActive(false);
    }
}
