using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Computer opponent. Plays by the same rules as the player (own EnergySystem + CardSystem).
    /// Basic loop: every few seconds look at the hand, pick an affordable card, pick a lane, play it.
    /// Small extras: defends the lane where player troops approach its towers and only casts spells when useful.
    /// </summary>
    public class AIController : MonoBehaviour
    {
        [SerializeField] private CardSystem cardSystem;
        [SerializeField] private Vector2 thinkIntervalRange = new(1.5f, 3f);
        [Tooltip("Player troops closer than this to an AI building are considered a threat.")]
        [SerializeField] private float defenseRadius = 6f;
        [Range(0f, 1f)]
        [SerializeField] private float healThreshold = 0.6f;

        private float thinkTimer;
        private Team Team => cardSystem.Team;

        private void Start() => thinkTimer = Random.Range(thinkIntervalRange.x, thinkIntervalRange.y);

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            thinkTimer -= Time.deltaTime;
            if (thinkTimer > 0f) return;

            thinkTimer = Random.Range(thinkIntervalRange.x, thinkIntervalRange.y);
            Think();
        }

        private void Think()
        {
            Health threat = FindThreat();

            // Try the hand in random order so the AI is not predictable.
            List<int> order = new() { 0, 1, 2, 3 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            foreach (int handIndex in order)
            {
                CardData card = cardSystem.Hand[handIndex];
                if (card == null || !cardSystem.Energy.CanAfford(card.Cost)) continue;

                if (TryChoosePosition(card, threat, out Vector2 position) && cardSystem.TryPlay(handIndex, position))
                    return;
            }
        }

        private bool TryChoosePosition(CardData card, Health threat, out Vector2 position)
        {
            position = default;

            if (card is SpellData spell)
            {
                Health spellTarget = spell.Effect == SpellEffect.Damage ? threat : FindDamagedAlly();
                if (spellTarget == null) return false;

                position = spellTarget.transform.position;
                return true;
            }

            // Troop: defend the threatened lane, otherwise attack a random lane.
            Lane lane = threat != null
                ? Arena.Instance.GetClosestLane(threat.transform.position)
                : (Random.value < 0.5f ? Arena.Instance.LeftLane : Arena.Instance.RightLane);

            position = lane.GetSpawnPoint(Team) + Random.insideUnitCircle * 0.5f;
            return true;
        }

        /// <summary>Player troop closest to any AI building, if inside the defense radius.</summary>
        private Health FindThreat()
        {
            Health closest = null;
            float closestDistance = defenseRadius;

            foreach (Tower tower in Tower.All)
            {
                if (tower.Team != Team || tower.IsDestroyed) continue;

                Health enemy = TargetFinder.FindNearest(tower.transform.position, Team.Opponent(),
                    TargetFlags.Ground | TargetFlags.Air, closestDistance);
                if (enemy == null) continue;

                closest = enemy;
                closestDistance = TargetFinder.DistanceTo(tower.transform.position, enemy);
            }

            return closest;
        }

        private Health FindDamagedAlly()
        {
            foreach (Health health in Health.All)
            {
                if (health.Team != Team || health.IsDead || health.Kind == TargetKind.Building) continue;
                if (health.CurrentHp < health.MaxHp * healThreshold) return health;
            }

            return null;
        }
    }
}
