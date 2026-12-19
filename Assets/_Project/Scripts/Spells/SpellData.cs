using UnityEngine;

namespace ArcaneTowers
{
    public enum SpellEffect
    {
        Damage, // Fireball: damages enemies in the area
        Heal    // Heal: restores HP of own troops in the area
    }

    /// <summary>Spell card. Can be cast anywhere on the arena, the effect is applied instantly in a circle.</summary>
    [CreateAssetMenu(fileName = "Spell_", menuName = "Arcane Towers/Spell Card")]
    public class SpellData : CardData
    {
        [Header("Spell")]
        [SerializeField] private SpellEffect effect = SpellEffect.Damage;
        [SerializeField] private float radius = 2.5f;
        [SerializeField] private int amount = 300;
        [SerializeField] private GameObject vfxPrefab;

        public SpellEffect Effect => effect;
        public float Radius => radius;
        public int Amount => amount;

        public override bool CanBePlayedAt(Team team, Vector2 position) => Arena.Instance.IsInsideArena(position);

        public override void Play(Team team, Vector2 position)
        {
            if (vfxPrefab != null) Instantiate(vfxPrefab, position, Quaternion.identity);

            if (effect == SpellEffect.Damage)
            {
                var targets = TargetFinder.FindInRadius(position, team.Opponent(), TargetFlags.Ground | TargetFlags.Air | TargetFlags.Buildings, radius);
                foreach (Health target in targets) target.TakeDamage(amount);
            }
            else
            {
                var targets = TargetFinder.FindInRadius(position, team, TargetFlags.Ground | TargetFlags.Air, radius);
                foreach (Health target in targets) target.Heal(amount);
            }
        }
    }
}
