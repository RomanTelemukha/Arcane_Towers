using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    public enum TowerType
    {
        SideTower, // 1500 HP
        Fortress   // 3000 HP, destroying it ends the match
    }

    /// <summary>
    /// Automatic defense of a side tower or the main fortress.
    /// Attacks the nearest enemy (ground or air) inside its range.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [AutoStaticsCleanup]
    public partial class Tower : MonoBehaviour
    {
        public static readonly List<Tower> All = new();
        public static event System.Action<Tower> AnyDestroyed;

        [SerializeField] private Team team;
        [SerializeField] private TowerType type = TowerType.SideTower;
        [SerializeField] private int maxHp = 1500;

        [Header("Attack")]
        [SerializeField] private float attackRange = 6f;
        [SerializeField] private int damage = 50;
        [SerializeField] private float attackCooldown = 0.8f;
        [SerializeField] private TargetFlags canTarget = TargetFlags.Ground | TargetFlags.Air;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private AudioClip attackSfx;

        [Header("Visuals")]
        [SerializeField] private GameObject intactVisual;
        [SerializeField] private GameObject ruinsVisual;

        public Team Team => team;
        public TowerType Type => type;
        public bool IsFortress => type == TowerType.Fortress;
        public Health Health { get; private set; }
        public bool IsDestroyed => Health.IsDead;

        private float cooldownTimer;

        private void Awake()
        {
            Health = GetComponent<Health>();
            Health.Init(team, TargetKind.Building, maxHp, destroyOnDeath: false);
            Health.Died += OnDied;
            if (ruinsVisual != null) ruinsVisual.SetActive(false);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Update()
        {
            if (!GameManager.IsPlaying || IsDestroyed) return;

            cooldownTimer -= Time.deltaTime;
            if (cooldownTimer > 0f) return;

            Health target = TargetFinder.FindNearest(transform.position, team.Opponent(), canTarget, attackRange);
            if (target == null) return;

            Vector2 origin = firePoint != null ? firePoint.position : transform.position;
            Projectile.Fire(projectilePrefab, origin, target, damage);
            AudioManager.PlaySfx(attackSfx, 0.45f);
            cooldownTimer = attackCooldown;
        }

        private void OnDied(Health _)
        {
            if (intactVisual != null) intactVisual.SetActive(false);
            if (ruinsVisual != null) ruinsVisual.SetActive(true);
            AnyDestroyed?.Invoke(this);
        }

        public static int CountDestroyed(Team team)
        {
            int count = 0;
            foreach (Tower tower in All)
                if (tower.team == team && tower.IsDestroyed) count++;
            return count;
        }

        public static int TotalHp(Team team)
        {
            int total = 0;
            foreach (Tower tower in All)
                if (tower.team == team) total += tower.Health.CurrentHp;
            return total;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
