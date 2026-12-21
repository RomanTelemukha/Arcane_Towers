using TMPro;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// World-space HP bar for towers and units. The fill sprite should be pivoted on its left edge;
    /// it is scaled on X by the HP ratio.
    /// </summary>
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("Child object holding the bar graphics (hidden when dead). Must NOT be this GameObject.")]
        [SerializeField] private GameObject barRoot;
        [SerializeField] private Transform fill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private bool hideWhenFull;
        [SerializeField] private Color playerFillColor = new(0.24f, 0.84f, 0.36f, 1f);
        [SerializeField] private Color enemyFillColor = new(0.92f, 0.24f, 0.24f, 1f);

        private SpriteRenderer fillRenderer;

        private void Awake()
        {
            if (health == null) health = GetComponentInParent<Health>();
            if (fill != null) fillRenderer = fill.GetComponent<SpriteRenderer>();
        }

        private void OnEnable() => health.Changed += Refresh;
        private void OnDisable() => health.Changed -= Refresh;
        private void Start() => Refresh(health);

        private void Refresh(Health h)
        {
            float ratio = h.MaxHp > 0 ? (float)h.CurrentHp / h.MaxHp : 0f;

            if (fill != null) fill.localScale = new Vector3(ratio, 1f, 1f);
            if (fillRenderer != null) fillRenderer.color = h.Team == Team.Player ? playerFillColor : enemyFillColor;
            if (hpText != null) hpText.text = h.CurrentHp.ToString();

            bool visible = !h.IsDead && !(hideWhenFull && ratio >= 1f);
            if (barRoot != null) barRoot.SetActive(visible);
            if (hpText != null) hpText.gameObject.SetActive(!h.IsDead);
        }
    }
}
