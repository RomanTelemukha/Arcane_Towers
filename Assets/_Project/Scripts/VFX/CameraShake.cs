using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Subtle trauma-based 2D camera shake for spell impacts and tower destruction.
    /// Always returns cleanly to its original position so HUD alignment never drifts.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class CameraShake : MonoBehaviour
    {
        private static CameraShake instance;

        private Vector3 basePosition;
        private float trauma;
        private float currentIntensity;
        private float decayRate = 2.5f;

        private void Awake()
        {
            instance = this;
            basePosition = transform.position;
        }

        public static void Shake(float intensity, float duration = 0.2f)
        {
            if (instance == null || intensity <= 0f) return;

            instance.currentIntensity = Mathf.Max(instance.currentIntensity, intensity);
            instance.trauma = 1f;
            instance.decayRate = 1f / Mathf.Max(0.05f, duration);
        }

        private void LateUpdate()
        {
            if (trauma <= 0f) return;

            trauma = Mathf.Max(0f, trauma - Time.deltaTime * decayRate);
            if (trauma <= 0f)
            {
                currentIntensity = 0f;
                transform.position = basePosition;
                return;
            }

            float shake = trauma * trauma * currentIntensity;
            Vector2 offset = Random.insideUnitCircle * shake;
            transform.position = basePosition + new Vector3(offset.x, offset.y, 0f);
        }
    }
}
