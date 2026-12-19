using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Homing projectile (arrow, tower bolt, drone shot). Deals damage on arrival.
    /// Use <see cref="Fire"/> for every attack: without a prefab the hit is instant (melee).
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 10f;
        [SerializeField] private GameObject hitVfx;

        private Health target;
        private int damage;

        public static void Fire(Projectile prefab, Vector2 origin, Health target, int damage)
        {
            if (prefab == null)
            {
                target.TakeDamage(damage);
                return;
            }

            Projectile projectile = Instantiate(prefab, origin, Quaternion.identity);
            projectile.target = target;
            projectile.damage = damage;
        }

        private void Update()
        {
            if (target == null || target.IsDead)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 targetPosition = target.transform.position;
            Vector2 direction = targetPosition - (Vector2)transform.position;
            transform.right = direction; // sprite should face +X
            transform.position = Vector2.MoveTowards(transform.position, targetPosition, speed * Time.deltaTime);

            if (direction.sqrMagnitude < 0.01f)
            {
                target.TakeDamage(damage);
                if (hitVfx != null) Instantiate(hitVfx, targetPosition, Quaternion.identity);
                Destroy(gameObject);
            }
        }
    }
}
