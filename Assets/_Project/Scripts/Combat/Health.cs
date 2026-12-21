using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// HP and damage for anything that can be attacked (units, towers, fortress).
    /// Keeps a static registry so targets can be found without physics.
    /// Initialized by its owner (Unit or Tower) through <see cref="Init"/>.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class Health : MonoBehaviour
    {
        public static readonly List<Health> All = new();

        [Tooltip("Size of the body. Attack range is measured to the edge, so big towers are easier to reach.")]
        [SerializeField] private float bodyRadius = 0.3f;
        [SerializeField] private GameObject deathVfx;
        [SerializeField] private AudioClip deathSfx;

        public Team Team { get; private set; }
        public TargetKind Kind { get; private set; }
        public int MaxHp { get; private set; }
        public int CurrentHp { get; private set; }
        public float BodyRadius => bodyRadius;
        public bool IsDead => CurrentHp <= 0;

        public event System.Action<Health> Changed;
        public event System.Action<int> Damaged;
        public event System.Action<int> Healed;
        public event System.Action<Health> Died;

        private bool destroyOnDeath;

        public void Init(Team team, TargetKind kind, int maxHp, bool destroyOnDeath)
        {
            Team = team;
            Kind = kind;
            MaxHp = maxHp;
            CurrentHp = maxHp;
            this.destroyOnDeath = destroyOnDeath;
            Changed?.Invoke(this);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void TakeDamage(int amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            Changed?.Invoke(this);
            Damaged?.Invoke(amount);

            if (IsDead) Die();
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;

            int before = CurrentHp;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
            int gained = CurrentHp - before;
            Changed?.Invoke(this);
            if (gained > 0) Healed?.Invoke(gained);
        }

        private void Die()
        {
            if (deathVfx != null) Instantiate(deathVfx, transform.position, Quaternion.identity);
            AudioManager.PlaySfx(deathSfx);

            Died?.Invoke(this);

            if (destroyOnDeath) Destroy(gameObject);
        }
    }
}
