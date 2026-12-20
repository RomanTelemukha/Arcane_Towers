using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArcaneTowers
{
    /// <summary>
    /// Human input: select a card in the UI, then click/tap on the arena to play it.
    /// Rules (energy, placement) are enforced by <see cref="CardSystem"/>.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private CardSystem cardSystem;
        [SerializeField] private Camera worldCamera;

        public int SelectedIndex { get; private set; } = -1;
        public CardSystem CardSystem => cardSystem;

        public event System.Action<int> SelectionChanged;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
        }

        /// <summary>Called by card buttons. Clicking the selected card again deselects it.</summary>
        public void SelectCard(int handIndex)
        {
            SelectedIndex = SelectedIndex == handIndex ? -1 : handIndex;
            SelectionChanged?.Invoke(SelectedIndex);
            AudioManager.PlayUiClick();
        }

        private void Update()
        {
            if (SelectedIndex < 0 || !GameManager.IsPlaying) return;

            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector2 worldPosition = worldCamera.ScreenToWorldPoint(pointer.position.ReadValue());
            if (cardSystem.TryPlay(SelectedIndex, worldPosition))
            {
                SelectedIndex = -1;
                SelectionChanged?.Invoke(SelectedIndex);
            }
            else
            {
                AudioManager.PlayUiError();
            }
        }
    }
}
