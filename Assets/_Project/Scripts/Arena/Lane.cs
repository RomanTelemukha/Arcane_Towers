using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// One road (left or right). Waypoints are ordered from the PLAYER side to the ENEMY side;
    /// enemy units walk them in reverse. The last waypoint on each end should sit at the lane's side tower.
    /// </summary>
    public class Lane : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField] private Transform enemySpawnPoint;

        public int WaypointCount => waypoints.Length;

        public Vector2 GetWaypoint(Team team, int index)
        {
            int i = team == Team.Player ? index : waypoints.Length - 1 - index;
            return waypoints[i].position;
        }

        /// <summary>Default deploy point for this lane (used by the AI).</summary>
        public Vector2 GetSpawnPoint(Team team) =>
            (team == Team.Player ? playerSpawnPoint : enemySpawnPoint).position;

        private void OnDrawGizmos()
        {
            if (waypoints == null) return;

            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawWireSphere(waypoints[i].position, 0.2f);
                if (i > 0 && waypoints[i - 1] != null) Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}
