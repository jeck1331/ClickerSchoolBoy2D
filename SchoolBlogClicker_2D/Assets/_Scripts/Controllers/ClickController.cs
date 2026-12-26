using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class ClickController : MonoBehaviour
{
    private string[] rndStrings = new []
    {
        "1",
        "boy",
        "school is bad",
        "2+2x2=8?",
        "papoi",
        "SchoolBoy",
        "asdwqe qwdaq qwe ",
        "asd qwdqwdsad asd",
        "created from room"
    };
    private InputAction _pointerAction;
    private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
    private readonly List<Collider2D> _sceneObjectHits = new List<Collider2D>(8);

    [SerializeField] private ULongValue scoreValue;
    [SerializeField] private UIntValue clickPowerValue;
    [SerializeField] private ParticleSystem vfxStarParticle;
    [SerializeField] private ParticleSystem vfxCritStarParticle;
    [SerializeField] private ObserverGameObjSO circleObserver;
    [SerializeField] private CritConfigSO critConfig;
    [SerializeField] private string miniGameTag = "ClickItemMG";
    
    [SerializeField] private RectTransform hitArea;
    [SerializeField] private Canvas canvas;
    [SerializeField] private SceneInteractableObject[] sceneInteractableObjects = Array.Empty<SceneInteractableObject>();
    [Tooltip("Optional layer filter. Nothing checks all layers.")]
    [SerializeField] private LayerMask interactableLayerMask;

    [SerializeField] private Animator boyAnimator;
    [SerializeField] private Animator monitorAnimator;
    [SerializeField] private TMP_Text monitorAnimationText;

    [Header("Click Reward Popup")]
    [SerializeField] private Animator clickRewardPopupPrefab;
    [SerializeField, Min(0.01f)] private float clickRewardPopupDuration = 0.25f;

    private const int InitialRewardPopupCount = 8;
    private const float CriticalRewardPopupScale = 1.6f;
    private static readonly int RewardPopupState = Animator.StringToHash("Base Layer.RiseAndFade");
    private readonly List<(Animator Animator, TMP_Text Label)> _rewardPopups = new(InitialRewardPopupCount);
    private RectTransform _rewardPopupParent;
    private Camera _rewardPopupCamera;
    private float _rewardPopupClipLength;

    private Coroutine monitorAnimationTextCoroutine = null;
    private Camera UICamera => canvas.worldCamera;
    private Camera _worldCamera;

    private void Awake()
    {
        _pointerAction = InputSystem.actions.FindAction("Pointer");
        _worldCamera = Camera.main;

        if (clickRewardPopupPrefab == null || canvas == null)
            return;

        Canvas rootCanvas = canvas.rootCanvas;
        _rewardPopupParent = (RectTransform)rootCanvas.transform;
        _rewardPopupCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        _rewardPopupClipLength = clickRewardPopupPrefab.runtimeAnimatorController.animationClips[0].length;
        for (int i = 0; i < InitialRewardPopupCount; i++)
            CreateRewardPopup();
    }

    private void OnEnable()
    {
        _pointerAction.performed += OnClick;
        GameplayPauseService.OnPauseChanged += HandlePauseChanged;
        HandlePauseChanged(GameplayPauseService.IsGameplayInputPaused);
    }

    private void OnDisable()
    {
        _pointerAction.performed -= OnClick;
        GameplayPauseService.OnPauseChanged -= HandlePauseChanged;
        foreach (var popup in _rewardPopups)
        {
            if (popup.Animator != null)
                popup.Animator.gameObject.SetActive(false);
        }

        if (monitorAnimationTextCoroutine != null)
        {
            StopCoroutine(monitorAnimationTextCoroutine);
            monitorAnimationTextCoroutine = null;
        }
    }

    private void LateUpdate()
    {
        foreach (var popup in _rewardPopups)
        {
            if (popup.Animator.gameObject.activeSelf &&
                popup.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
                popup.Animator.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        foreach (var popup in _rewardPopups)
        {
            if (popup.Animator != null)
                Destroy(popup.Animator.gameObject);
        }
    }

    private void ShowRewardPopup(Vector2 screenPosition, long reward, bool isCrit)
    {
        Vector2 animationScreenPosition = new Vector2(screenPosition.x + 20f, screenPosition.y);
        if (_rewardPopupParent == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rewardPopupParent, animationScreenPosition, _rewardPopupCamera, out Vector2 position))
            return;

        int index = 0;
        while (index < _rewardPopups.Count && _rewardPopups[index].Animator.gameObject.activeSelf)
            index++;

        var popup = index < _rewardPopups.Count ? _rewardPopups[index] : CreateRewardPopup();
        popup.Label.text = $"+{reward}";
        Transform popupTransform = popup.Animator.transform;
        popupTransform.localPosition = position;
        popupTransform.localScale = clickRewardPopupPrefab.transform.localScale * (isCrit ? CriticalRewardPopupScale : 1f);
        popupTransform.SetAsLastSibling();

        popup.Animator.gameObject.SetActive(true);
        popup.Animator.speed = _rewardPopupClipLength / Mathf.Max(0.01f, clickRewardPopupDuration);
        popup.Animator.Play(RewardPopupState, 0, 0f);
        popup.Animator.Update(0f);
    }

    private (Animator Animator, TMP_Text Label) CreateRewardPopup()
    {
        Animator animator = Instantiate(clickRewardPopupPrefab, _rewardPopupParent);
        animator.gameObject.SetActive(false);
        var popup = (animator, animator.GetComponentInChildren<TMP_Text>(true));
        _rewardPopups.Add(popup);
        return popup;
    }

    private void OnClick(InputAction.CallbackContext ctx)
    {
        if (GameplayPauseService.IsGameplayInputPaused)
            return;

        if (ctx.control.device is not Pointer pointer)
            return;

        Vector2 screenPosition = pointer.position.ReadValue();
        
        if (TryHitMiniGameCircle(screenPosition)) return;

        if (IsInside(screenPosition))
            ResolveClickReward(screenPosition);

        TryHitSceneObject(screenPosition);
    }

    private void ResolveClickReward(Vector2 screenPosition)
    {
        if (!monitorAnimator.GetBool("isAnimating") && !monitorAnimator.GetBool("isClicked"))
        {
            boyAnimator.SetBool("isPrint", true);
            if (monitorAnimationTextCoroutine == null)
            {
                monitorAnimationTextCoroutine = StartCoroutine(MonitorAnimationTextPrinting());
            }
        }

        long rewardUnits = CritCalculator.CalculateHitRewardUnits(clickPowerValue.Value, scoreValue.Value, critConfig, out var isCrit);
        long hitReward = GameManager.Instance.EarnCoinUnits(rewardUnits);
        ShowRewardPopup(screenPosition, hitReward, isCrit);
        Debug.Log($"Hit Reward: {hitReward}, isCrit: {isCrit}");
        if (isCrit)
        {
            if (vfxCritStarParticle != null)
            {
                vfxCritStarParticle.transform.position = ScreenToWorldPosition(screenPosition);
                vfxCritStarParticle.Play();
            }
            AudioManager.Instance?.PlaySfx(SfxType.Crit);
        }
        else
        {
            if (vfxStarParticle != null)
            {
                vfxStarParticle.transform.position = ScreenToWorldPosition(screenPosition);
                vfxStarParticle.Play();
            }
            AudioManager.Instance?.PlaySfx(SfxType.Click);
        }
        
        GameEvents.ClickResolved(isCrit, hitReward);
    }

    private bool TryHitMiniGameCircle(Vector2 screenPosition)
    {
        if (EventSystem.current == null || circleObserver == null)
            return false;

        _uiHits.Clear();
        var pointerData = new PointerEventData(EventSystem.current) { position = screenPosition };
        EventSystem.current.RaycastAll(pointerData, _uiHits);
        if (_uiHits.Count == 0) return false;

        // Only the foremost UI element receives the hit; overlays can block circles.
        var circle = _uiHits[0].gameObject.GetComponentInParent<_Scripts.Prefabs.CircleLifeCycleMGS>();
        if (circle == null || !circle.CompareTag(miniGameTag)) return false;

        circleObserver.ChangingAtScreenPosition(circle.gameObject, screenPosition);
        return true;
    }
    
    private bool TryHitSceneObject(Vector2 screenPosition)
    {
        if (sceneInteractableObjects == null || sceneInteractableObjects.Length == 0 || _worldCamera == null)
            return false;

        var filter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
        if (interactableLayerMask.value != 0)
            filter.SetLayerMask(interactableLayerMask);

        Vector2 worldPosition = ScreenToWorldPosition(screenPosition);
        int hitCount = Physics2D.OverlapPoint(worldPosition, filter, _sceneObjectHits);
        for (int i = 0; i < hitCount; i++)
        {
            if (_sceneObjectHits[i] == null) continue;

            var interactable = _sceneObjectHits[i].GetComponentInParent<SceneInteractableObject>();
            if (interactable == null || !interactable.isActiveAndEnabled ||
                Array.IndexOf(sceneInteractableObjects, interactable) < 0)
                continue;

            interactable.OnInteracted(screenPosition);
            return true;
        }

        return false;
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        if (_worldCamera == null)
            return screenPosition;

        Vector3 worldPosition = _worldCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, -_worldCamera.transform.position.z));
        worldPosition.z = 0f;
        return worldPosition;
    }

    private bool IsInside(Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            hitArea,
            screenPosition,
            UICamera
        );
    }

    private void HandlePauseChanged(bool isPaused)
    {
        
    }

    private IEnumerator MonitorAnimationTextPrinting()
    {
        bool isPrint = true;
        while (true)
        {
            if (boyAnimator.GetBool("isPrint"))
            {
                isPrint = true;
                if (monitorAnimationText.text.Length > 100) monitorAnimationText.text = "";
                monitorAnimationText.text += $"{rndStrings[Random.Range(0, rndStrings.Length - 1)]} ";
                yield return new WaitForSeconds(0.25f);
            }
            else
            {
                if (isPrint)
                {
                    isPrint = false;
                    yield return new WaitForSeconds(0.5f);
                }
                
                monitorAnimationText.text = "";
                StopCoroutine(monitorAnimationTextCoroutine);
                monitorAnimationTextCoroutine = null;
                yield return null;
            }
        }
    }
}
