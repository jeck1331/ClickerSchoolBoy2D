using UnityEngine;
using UnityEngine.Events;

public class SceneInteractableObject : MonoBehaviour, IInteractableObject
{
    [SerializeField] private UnityEvent<Vector2> onInteracted = new UnityEvent<Vector2>();

    public void OnInteracted(Vector2 screenPosition)
    {
        onInteracted.Invoke(screenPosition);
    }
}
