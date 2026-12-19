using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Troop card + unit stats (Warrior, Archer, Golem, Drone ...).
    /// Every unit explicitly defines what it can attack via <see cref="CanTarget"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "Unit_", menuName = "Arcane Towers/Unit Card")]
    public class UnitData : CardData
    {
        [Header("Spawn")]
        [SerializeField] private Unit prefab;
        [SerializeField, Min(1)] private int count = 1;

        [Header("Stats")]
        [SerializeField] private int maxHp = 500;
        [SerializeField] private int damage = 80;
        [SerializeField] private float attackCooldown = 1f;
        [SerializeField] private float attackRange = 0.5f;
        [SerializeField] private float detectionRange = 4f;
        [SerializeField] private float moveSpeed = 1.2f;

        [Header("Targeting")]
        [SerializeField] private bool isFlying;
        [SerializeField] private TargetFlags canTarget = TargetFlags.Ground | TargetFlags.Buildings;

        [Header("Attack visuals")]
        [Tooltip("Leave empty for melee (instant hit).")]
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private AudioClip attackSfx;

        public int MaxHp => maxHp;
        public int Damage => damage;
        public float AttackCooldown => attackCooldown;
        public float AttackRange => attackRange;
        public float DetectionRange => detectionRange;
        public float MoveSpeed => moveSpeed;
        public bool IsFlying => isFlying;
        public TargetFlags CanTarget => canTarget;
        public Projectile ProjectilePrefab => projectilePrefab;
        public AudioClip AttackSfx => attackSfx;

        public override bool CanBePlayedAt(Team team, Vector2 position) => Arena.Instance.CanDeploy(team, position);

        public override void Play(Team team, Vector2 position)
        {
            Lane lane = Arena.Instance.GetClosestLane(position);

            for (int i = 0; i < count; i++)
            {
                Vector2 offset = count > 1 ? Random.insideUnitCircle * 0.4f : Vector2.zero;
                Unit unit = Instantiate(prefab, position + offset, Quaternion.identity);
                unit.Init(this, team, lane);
            }
        }
    }
}
