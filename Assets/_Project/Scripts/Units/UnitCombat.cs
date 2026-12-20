using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Target search and attack of a unit. Only valid targets (<see cref="UnitData.CanTarget"/>) are considered.</summary>
    public class UnitCombat : MonoBehaviour
    {
        [Tooltip("Where projectiles spawn. Defaults to the unit position.")]
        [SerializeField] private Transform firePoint;

        private Unit unit;
        private Health currentTarget;
        private float cooldownTimer;

        public Health CurrentTarget => currentTarget;

        public void Init(Unit owner) => unit = owner;

        private void Update() => cooldownTimer -= Time.deltaTime;

        /// <summary>Keeps the current target while it is alive and in detection range; otherwise looks for the nearest one.</summary>
        public Health UpdateTarget()
        {
            bool keepTarget = currentTarget != null
                              && !currentTarget.IsDead
                              && TargetFinder.DistanceTo(transform.position, currentTarget) <= unit.Data.DetectionRange;

            if (!keepTarget)
                currentTarget = TargetFinder.FindNearest(transform.position, unit.Team.Opponent(), unit.Data.CanTarget, unit.Data.DetectionRange);

            return currentTarget;
        }

        public bool IsInAttackRange(Health target) =>
            TargetFinder.DistanceTo(transform.position, target) <= unit.Data.AttackRange;

        public void TryAttack(Health target)
        {
            if (cooldownTimer > 0f) return;

            if (unit.Animator != null) unit.Animator.SetTrigger(Unit.AttackParam);

            Vector2 origin = firePoint != null ? firePoint.position : transform.position;
            Projectile.Fire(unit.Data.ProjectilePrefab, origin, target, unit.Data.Damage);
            AudioManager.PlaySfx(unit.Data.AttackSfx, 0.55f);

            cooldownTimer = unit.Data.AttackCooldown;
        }
    }
}
