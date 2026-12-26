using UnityEngine;
using UnityEngine.Rendering.Universal;

public class MonitorIntecation : MonoBehaviour
{
    [SerializeField] Animator monitorAnimator;
    [SerializeField] Light2D monitorLight;

    public void OnMonitorEndedAnimation()
    {
        monitorAnimator.SetBool("isAnimating", false);
        monitorLight.enabled = !monitorAnimator.GetBool("isClicked");
    }
}
