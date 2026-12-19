using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Destroys the GameObject after a delay. Put it on one-shot VFX prefabs.</summary>
    public class AutoDestroy : MonoBehaviour
    {
        [SerializeField] private float lifetime = 2f;

        private void Start() => Destroy(gameObject, lifetime);
    }
}
