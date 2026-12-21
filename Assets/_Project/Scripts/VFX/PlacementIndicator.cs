using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// Shows a visual targeting ring at the cursor when the player has selected a card:
    /// - Spell: translucent circle matching the exact spell AoE radius (orange for Fireball, green for Heal).
    /// - Troop: deploy ring (blue when valid, red when outside deploy half) + subtle highlight of the deploy zone.
    /// </summary>
    public class PlacementIndicator : MonoBehaviour
    {
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private SpriteRenderer cursorRing;
        [SerializeField] private SpriteRenderer deployZoneOverlay;

        [SerializeField] private Color validTroopColor = new(0.32f, 0.78f, 1f, 0.45f);
        [SerializeField] private Color invalidColor = new(1f, 0.28f, 0.25f, 0.45f);
        [SerializeField] private Color damageSpellColor = new(1f, 0.48f, 0.16f, 0.38f);
        [SerializeField] private Color healSpellColor = new(0.28f, 0.95f, 0.45f, 0.38f);

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            HideAll();
        }

        private void Update()
        {
            if (playerController == null || !GameManager.IsPlaying || playerController.SelectedIndex < 0)
            {
                HideAll();
                return;
            }

            CardSystem cs = playerController.CardSystem;
            if (cs == null || playerController.SelectedIndex >= cs.Hand.Count)
            {
                HideAll();
                return;
            }

            CardData card = cs.Hand[playerController.SelectedIndex];
            if (card == null)
            {
                HideAll();
                return;
            }

            bool isSpell = card is SpellData;
            if (deployZoneOverlay != null) deployZoneOverlay.enabled = !isSpell;

            Pointer pointer = Pointer.current;
            if (pointer == null || worldCamera == null || cursorRing == null)
            {
                if (cursorRing != null) cursorRing.enabled = false;
                return;
            }

            Vector2 worldPos = worldCamera.ScreenToWorldPoint(pointer.position.ReadValue());
            bool valid = card.CanBePlayedAt(cs.Team, worldPos) && cs.Energy.CanAfford(card.Cost);

            cursorRing.enabled = true;
            cursorRing.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);

            if (card is SpellData spell)
            {
                float diameter = spell.Radius * 2f;
                cursorRing.transform.localScale = new Vector3(diameter, diameter, 1f);
                cursorRing.color = valid
                    ? (spell.Effect == SpellEffect.Damage ? damageSpellColor : healSpellColor)
                    : invalidColor;
            }
            else
            {
                float pulse = 1.15f + Mathf.Sin(Time.unscaledTime * 6f) * 0.08f;
                cursorRing.transform.localScale = new Vector3(pulse, pulse * 0.7f, 1f);
                cursorRing.color = valid ? validTroopColor : invalidColor;
            }
        }

        private void HideAll()
        {
            if (cursorRing != null) cursorRing.enabled = false;
            if (deployZoneOverlay != null) deployZoneOverlay.enabled = false;
        }
    }
}
