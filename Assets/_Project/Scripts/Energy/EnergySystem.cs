using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Energy of one side (player or AI). Max 10, starts at 5.
    /// Regen: 1 per 2 s, and 1 per 1 s during the final minute.
    /// </summary>
    public class EnergySystem : MonoBehaviour
    {
        [SerializeField] private float maxEnergy = 10f;
        [SerializeField] private float startEnergy = 5f;
        [SerializeField] private float secondsPerEnergy = 2f;
        [SerializeField] private float finalMinuteSecondsPerEnergy = 1f;

        public float Current { get; private set; }
        public float Max => maxEnergy;

        public event System.Action<float> Changed;

        private void Awake() => Current = startEnergy;

        private void Update()
        {
            if (!GameManager.IsPlaying || Current >= maxEnergy) return;

            float secondsPerUnit = GameManager.Instance.IsFinalMinute ? finalMinuteSecondsPerEnergy : secondsPerEnergy;
            Current = Mathf.Min(maxEnergy, Current + Time.deltaTime / secondsPerUnit);
            Changed?.Invoke(Current);
        }

        public bool CanAfford(int cost) => Current >= cost;

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost)) return false;

            Current -= cost;
            Changed?.Invoke(Current);
            return true;
        }
    }
}
