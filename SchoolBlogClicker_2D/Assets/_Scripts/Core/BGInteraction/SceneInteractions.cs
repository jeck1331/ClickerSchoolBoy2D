using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class SceneInteractions : MonoBehaviour
{
    [SerializeField] private Light2D lampLight;
    [SerializeField] private Light2D monitorLight;
    [SerializeField] private Animator catAnimator;
    [SerializeField] private Animator monitorAnimator;
    
    // private Coroutine MonitorCoroutine;
    
    public void LampInteraction()
    {
        lampLight.enabled = !lampLight.enabled;
    }

    public void MonitorInteraction()
    {
        if (!monitorAnimator.GetBool("isAnimating"))
        {
            var state = monitorAnimator.GetBool("isClicked");
            monitorAnimator.SetBool("isClicked", !state);
        }
    }

    public void CatInteraction()
    {
        if (!catAnimator.GetBool("isClicked"))
         catAnimator.SetBool("isClicked", true);
    }
}
