using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Arena layout: bounds, the river line that splits the halves and the two lanes.
    /// Player half is BELOW the river (y &lt; riverY), enemy half is ABOVE it.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class Arena : MonoBehaviour
    {
        public static Arena Instance { get; private set; }

        [SerializeField] private Rect bounds = new(-4.5f, -8f, 9f, 16f);
        [SerializeField] private float riverY = 0f;
        [Tooltip("Units cannot be deployed closer than this to the river.")]
        [SerializeField] private float deployMarginFromRiver = 1f;
        [SerializeField] private Lane leftLane;
        [SerializeField] private Lane rightLane;

        public Lane LeftLane => leftLane;
        public Lane RightLane => rightLane;

        private void Awake() => Instance = this;

        public bool IsInsideArena(Vector2 position) => bounds.Contains(position);

        /// <summary>Troops may only be deployed on their own half.</summary>
        public bool CanDeploy(Team team, Vector2 position)
        {
            if (!IsInsideArena(position)) return false;

            return team == Team.Player
                ? position.y <= riverY - deployMarginFromRiver
                : position.y >= riverY + deployMarginFromRiver;
        }

        /// <summary>Left lane for the left side of the arena, right lane otherwise.</summary>
        public Lane GetClosestLane(Vector2 position) => position.x < bounds.center.x ? leftLane : rightLane;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector3(bounds.xMin, riverY), new Vector3(bounds.xMax, riverY));
        }
    }
}
