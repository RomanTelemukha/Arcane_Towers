using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>Movement and routing: lane waypoints, moving to a target, stopping.</summary>
    public class UnitMovement : MonoBehaviour
    {
        private Unit unit;
        private Lane lane;
        private int waypointIndex;

        public void Init(Unit owner, Lane ownerLane)
        {
            unit = owner;
            lane = ownerLane;
            waypointIndex = FirstWaypointAhead();
        }

        /// <summary>Walk the lane towards the enemy side tower; at the end head for the nearest enemy building (fortress).</summary>
        public void FollowLane()
        {
            if (lane != null && waypointIndex < lane.WaypointCount)
            {
                Vector2 waypoint = lane.GetWaypoint(unit.Team, waypointIndex);
                MoveTo(waypoint);
                if (Vector2.Distance(transform.position, waypoint) < 0.1f) waypointIndex++;
                return;
            }

            Health building = TargetFinder.FindNearest(transform.position, unit.Team.Opponent(), TargetFlags.Buildings, float.MaxValue);
            if (building != null) MoveTo(building.transform.position);
            else Stop();
        }

        public void MoveTo(Vector2 destination)
        {
            transform.position = Vector2.MoveTowards(transform.position, destination, unit.Data.MoveSpeed * Time.deltaTime);
            unit.FaceTowards(destination);
            SetMovingAnimation(true);
        }

        public void Stop() => SetMovingAnimation(false);

        private void SetMovingAnimation(bool isMoving)
        {
            if (unit != null && unit.Animator != null) unit.Animator.SetBool(Unit.IsMovingParam, isMoving);
        }

        /// <summary>Skip waypoints that are already behind the unit (it may be deployed mid-lane).</summary>
        private int FirstWaypointAhead()
        {
            if (lane == null) return 0;

            float forward = unit.Team == Team.Player ? 1f : -1f;
            float myProgress = transform.position.y * forward;

            for (int i = 0; i < lane.WaypointCount; i++)
            {
                if (lane.GetWaypoint(unit.Team, i).y * forward > myProgress) return i;
            }

            return lane.WaypointCount;
        }
    }
}
