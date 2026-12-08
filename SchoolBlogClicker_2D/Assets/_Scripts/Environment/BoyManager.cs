using System.Collections;
using UnityEngine;

public class BoyManager : MonoBehaviour
{
    
    private Coroutine stopAnimationCoroutine;
    [SerializeField] private Animator boyAnimator;
    private void Awake()
    {
        if (boyAnimator == null)
            boyAnimator = GetComponent<Animator>();
    }

    public void onPrintExit()
    {
        // stopAnimationCoroutine = StartCoroutine(StopBoyAnimation());
        boyAnimator.SetBool("isPrint", false);
    }

    // private IEnumerator StopBoyAnimation()
    // {
    //     // yield return new WaitForSeconds(0.5f);
    //     boyAnimator.SetBool("isPrint", false);
    // }
}
