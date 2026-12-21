using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Unit "brain": wires the components together and runs the behaviour loop from the design document:
    /// 1. find nearest valid enemy in detection range;
    /// 2. if it is in attack range - attack;
    /// 3. otherwise move to it;
    /// 4. no enemies nearby - walk own lane to the enemy tower, then to the fortress.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(UnitMovement), typeof(UnitCombat))]
    public class Unit : MonoBehaviour
    {
        // Animator parameters every unit Animator Controller should have.
        public static readonly int IsMovingParam = Animator.StringToHash("IsMoving");
        public static readonly int AttackParam = Animator.StringToHash("Attack");

        [SerializeField] private Animator animator;
        [Tooltip("Optional AnimatorController override for Enemy-team units (e.g. Red Units).")]
        [SerializeField] private RuntimeAnimatorController enemyAnimatorController;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [Tooltip("Optional marker (e.g. a ring under the unit) tinted with the team color.")]
        [SerializeField] private SpriteRenderer teamMarker;
        [SerializeField] private Color playerColor = new(0.3f, 0.6f, 1f);
        [SerializeField] private Color enemyColor = new(1f, 0.35f, 0.3f);

        public UnitData Data { get; private set; }
        public Team Team { get; private set; }
        public Health Health { get; private set; }
        public UnitMovement Movement { get; private set; }
        public UnitCombat Combat { get; private set; }
        public Animator Animator => animator;

        public void Init(UnitData data, Team team, Lane lane)
        {
            Data = data;
            Team = team;
            Health = GetComponent<Health>();
            Movement = GetComponent<UnitMovement>();
            Combat = GetComponent<UnitCombat>();

            Health.Init(team, data.IsFlying ? TargetKind.Air : TargetKind.Ground, data.MaxHp, destroyOnDeath: true);
            Movement.Init(this, lane);
            Combat.Init(this);

            if (team == Team.Enemy && animator != null && enemyAnimatorController != null)
                animator.runtimeAnimatorController = enemyAnimatorController;

            if (teamMarker != null) teamMarker.color = team == Team.Player ? playerColor : enemyColor;
        }

        private void Update()
        {
            if (Data == null) return;

            if (!GameManager.IsPlaying)
            {
                Movement.Stop();
                return;
            }

            Health target = Combat.UpdateTarget();

            if (target == null)
            {
                Movement.FollowLane();
            }
            else if (Combat.IsInAttackRange(target))
            {
                Movement.Stop();
                FaceTowards(target.transform.position);
                Combat.TryAttack(target);
            }
            else
            {
                Movement.MoveTo(target.transform.position);
            }

            if (bodyRenderer != null)
            {
                bodyRenderer.sortingOrder = Data.IsFlying
                    ? 14
                    : 5 + Mathf.Clamp(Mathf.RoundToInt((8f - transform.position.y) * 0.5f), 0, 8);
            }
        }

        public void FaceTowards(Vector2 point)
        {
            if (bodyRenderer == null) return;

            float dx = point.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f) bodyRenderer.flipX = dx < 0f;
        }
    }
}
