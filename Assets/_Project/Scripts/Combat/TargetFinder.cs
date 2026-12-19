using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Target search helpers shared by units, towers, spells and AI.</summary>
    public static class TargetFinder
    {
        /// <summary>Distance from a point to the edge of the target's body.</summary>
        public static float DistanceTo(Vector2 from, Health target)
        {
            float centerDistance = Vector2.Distance(from, target.transform.position);
            return Mathf.Max(0f, centerDistance - target.BodyRadius);
        }

        /// <summary>Nearest living target of <paramref name="team"/> that matches <paramref name="allowed"/> within <paramref name="radius"/>.</summary>
        public static Health FindNearest(Vector2 from, Team team, TargetFlags allowed, float radius)
        {
            Health best = null;
            float bestDistance = radius;

            foreach (Health candidate in Health.All)
            {
                if (candidate.IsDead || candidate.Team != team || !allowed.Allows(candidate.Kind)) continue;

                float distance = DistanceTo(from, candidate);
                if (distance <= bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>All living targets of <paramref name="team"/> inside a circle (used by area spells).</summary>
        public static List<Health> FindInRadius(Vector2 center, Team team, TargetFlags allowed, float radius)
        {
            var result = new List<Health>();

            foreach (Health candidate in Health.All)
            {
                if (candidate.IsDead || candidate.Team != team || !allowed.Allows(candidate.Kind)) continue;
                if (DistanceTo(center, candidate) <= radius) result.Add(candidate);
            }

            return result;
        }
    }
}
