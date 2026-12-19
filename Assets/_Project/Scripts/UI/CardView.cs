using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>One card slot in the hand UI.</summary>
    public class CardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject selectedHighlight;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField, Range(0f, 1f)] private float unaffordableAlpha = 0.4f;

        public void Init(int handIndex, System.Action<int> onClick)
        {
            button.onClick.AddListener(() => onClick(handIndex));
        }

        public void Show(CardData card)
        {
            if (icon != null) icon.sprite = card != null ? card.Icon : null;
            if (nameText != null) nameText.text = card != null ? card.DisplayName : string.Empty;
            if (costText != null) costText.text = card != null ? card.Cost.ToString() : string.Empty;
        }

        public void SetSelected(bool selected)
        {
            if (selectedHighlight != null) selectedHighlight.SetActive(selected);
        }

        public void SetAffordable(bool affordable)
        {
            if (canvasGroup != null) canvasGroup.alpha = affordable ? 1f : unaffordableAlpha;
        }
    }
}
