using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Visual combat juice for any entity with <see cref="Health"/> (units and towers):
    /// - Spawn pop-in + deploy dust puff (units)
    /// - Hit tint flash + squash/wobble punch
    /// - Heal glow flash
    /// - Floating damage / heal numbers
    /// - Persistent fire flames on destroyed buildings + camera shake on tower destruction
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Transform punchTarget;
        [SerializeField] private bool isBuilding;
        [SerializeField] private float numberOffsetY = 0.55f;

        [Header("Optional VFX")]
        [SerializeField] private GameObject spawnVfx;
        [SerializeField] private GameObject hitSparkVfx;
        [SerializeField] private GameObject ruinsFireVfx;

        [Header("Feedback Tuning")]
        [SerializeField] private Color damageFlashColor = new(1f, 0.42f, 0.38f, 1f);
        [SerializeField] private Color healFlashColor = new(0.45f, 1f, 0.55f, 1f);
        [SerializeField] private float flashDuration = 0.11f;
        [SerializeField] private float punchDuration = 0.14f;

        private Health health;
        private Tower tower;
        private Color baseColor = Color.white;
        private Vector3 baseScale = Vector3.one;
        private Vector3 basePunchLocalPos;

        private float flashTimer;
        private float activeFlashDuration;
        private Color activeFlashColor;
        private float punchTimer;
        private float spawnPopTimer;

        private void Awake()
        {
            health = GetComponent<Health>();
            tower = GetComponent<Tower>();

            if (targetRenderer == null)
            {
                Transform body = transform.Find("Body");
                if (body == null) body = transform.Find("IntactVisual");
                if (body != null) body.TryGetComponent(out targetRenderer);
            }

            if (punchTarget == null && targetRenderer != null)
                punchTarget = targetRenderer.transform;

            if (targetRenderer != null) baseColor = targetRenderer.color;
            if (punchTarget != null)
            {
                baseScale = punchTarget.localScale;
                basePunchLocalPos = punchTarget.localPosition;
            }
        }

        private void Start()
        {
            if (!isBuilding)
            {
                spawnPopTimer = 0.16f;
                if (punchTarget != null) punchTarget.localScale = baseScale * 0.45f;
                if (spawnVfx != null) Instantiate(spawnVfx, transform.position + new Vector3(0f, -0.2f, 0f), Quaternion.identity);
            }
        }

        private void OnEnable()
        {
            if (health == null) return;
            health.Damaged += OnDamaged;
            health.Healed += OnHealed;
            health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health == null) return;
            health.Damaged -= OnDamaged;
            health.Healed -= OnHealed;
            health.Died -= OnDied;
        }

        private void Update()
        {
            // Spawn pop-in animation (units)
            if (spawnPopTimer > 0f && punchTarget != null)
            {
                spawnPopTimer = Mathf.Max(0f, spawnPopTimer - Time.deltaTime);
                float t = 1f - spawnPopTimer / 0.16f;
                float overshoot = t < 0.7f
                    ? Mathf.Lerp(0.45f, 1.12f, t / 0.7f)
                    : Mathf.Lerp(1.12f, 1f, (t - 0.7f) / 0.3f);
                punchTarget.localScale = baseScale * overshoot;
            }

            // Color flash
            if (flashTimer > 0f && targetRenderer != null)
            {
                flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
                float t = activeFlashDuration > 0f ? flashTimer / activeFlashDuration : 0f;
                targetRenderer.color = Color.Lerp(baseColor, activeFlashColor, t);
            }

            // Impact squash / building wobble
            if (punchTimer > 0f && punchTarget != null)
            {
                punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
                float t = punchTimer / punchDuration;

                if (isBuilding)
                {
                    float wobble = Mathf.Sin(t * Mathf.PI * 3f) * 0.06f * t;
                    punchTarget.localPosition = basePunchLocalPos + new Vector3(wobble, 0f, 0f);
                    punchTarget.localScale = new Vector3(baseScale.x * (1f + 0.04f * t), baseScale.y * (1f - 0.04f * t), baseScale.z);
                }
                else if (spawnPopTimer <= 0f)
                {
                    punchTarget.localScale = new Vector3(baseScale.x * (1f + 0.12f * t), baseScale.y * (1f - 0.10f * t), baseScale.z);
                }

                if (punchTimer <= 0f)
                {
                    punchTarget.localPosition = basePunchLocalPos;
                    if (spawnPopTimer <= 0f) punchTarget.localScale = baseScale;
                }
            }
        }

        private void OnDamaged(int amount)
        {
            TriggerFlash(damageFlashColor, flashDuration);
            punchTimer = punchDuration;

            if (hitSparkVfx != null)
                Instantiate(hitSparkVfx, transform.position + new Vector3(Random.Range(-0.15f, 0.15f), 0.1f, 0f), Quaternion.identity);

            Color numColor = amount >= 200 ? new Color(1f, 0.78f, 0.22f, 1f) : new Color(1f, 0.94f, 0.85f, 1f);
            float fontSize = amount >= 200 ? 3.2f : 2.4f;
            FloatingNumber.Spawn(transform.position + new Vector3(0f, numberOffsetY, 0f), $"-{amount}", numColor, fontSize);
        }

        private void OnHealed(int amount)
        {
            TriggerFlash(healFlashColor, flashDuration * 1.6f);
            FloatingNumber.Spawn(transform.position + new Vector3(0f, numberOffsetY, 0f), $"+{amount}", new Color(0.35f, 1f, 0.48f, 1f), 2.7f);
        }

        private void OnDied(Health _)
        {
            if (isBuilding)
            {
                bool isFortress = tower != null && tower.IsFortress;
                CameraShake.Shake(isFortress ? 0.30f : 0.18f, isFortress ? 0.42f : 0.26f);

                if (ruinsFireVfx != null)
                {
                    GameObject fire = Instantiate(ruinsFireVfx, transform.position + new Vector3(0f, 0.15f, 0f), Quaternion.identity, transform);
                    fire.transform.localScale = isFortress ? Vector3.one * 1.35f : Vector3.one * 0.95f;
                }
            }
        }

        private void TriggerFlash(Color color, float duration)
        {
            activeFlashColor = color;
            activeFlashDuration = duration;
            flashTimer = duration;
            if (targetRenderer != null) targetRenderer.color = color;
        }
    }
}
