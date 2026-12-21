using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Triggers a camera shake when this VFX GameObject spawns (e.g. Fireball, Tower explosion).</summary>
    public class CameraShakeTrigger : MonoBehaviour
    {
        [SerializeField] private float intensity = 0.12f;
        [SerializeField] private float duration = 0.18f;

        private void OnEnable() => CameraShake.Shake(intensity, duration);
    }
}
