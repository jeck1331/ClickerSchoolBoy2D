using UnityEngine;

public class CatInteraction : MonoBehaviour
{
    [SerializeField] Animator catAnimator;

    public void OnCatEndedAnimation()
    {
        catAnimator.SetBool("isClicked", false);
    }
}
