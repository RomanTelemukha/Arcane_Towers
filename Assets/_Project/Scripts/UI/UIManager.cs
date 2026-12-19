using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    /// <summary>
    /// Screen UI: timer, energy, 4 cards in hand + next card, result screen with Restart.
    /// Tower/unit HP is shown by world-space <see cref="HealthBar"/> components.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private EnergySystem playerEnergy;
        [SerializeField] private PlayerController playerController;

        [Header("Timer")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Color finalMinuteColor = new(1f, 0.4f, 0.3f);

        [Header("Energy")]
        [SerializeField] private Image energyFill;
        [SerializeField] private TMP_Text energyText;

        [Header("Cards")]
        [SerializeField] private CardView[] cardViews = new CardView[CardSystem.HandSize];
        [SerializeField] private Image nextCardIcon;

        [Header("Result")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button restartButton;

        private CardSystem playerCards;

        private void Start()
        {
            playerCards = playerController.CardSystem;

            for (int i = 0; i < cardViews.Length; i++)
                cardViews[i].Init(i, playerController.SelectCard);

            playerCards.HandChanged += RefreshHand;
            playerController.SelectionChanged += RefreshSelection;
            GameManager.Instance.MatchEnded += ShowResult;
            restartButton.onClick.AddListener(GameManager.Instance.Restart);

            resultPanel.SetActive(false);
            RefreshHand();
            RefreshSelection(-1);
        }

        private void OnDestroy()
        {
            if (playerCards != null) playerCards.HandChanged -= RefreshHand;
            if (playerController != null) playerController.SelectionChanged -= RefreshSelection;
            if (GameManager.Instance != null) GameManager.Instance.MatchEnded -= ShowResult;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;

            int seconds = Mathf.CeilToInt(game.TimeRemaining);
            timerText.text = $"{seconds / 60}:{seconds % 60:00}";
            timerText.color = game.IsFinalMinute ? finalMinuteColor : Color.white;

            energyFill.fillAmount = playerEnergy.Current / playerEnergy.Max;
            energyText.text = Mathf.FloorToInt(playerEnergy.Current).ToString();

            for (int i = 0; i < cardViews.Length; i++)
            {
                CardData card = playerCards.Hand[i];
                cardViews[i].SetAffordable(card != null && playerEnergy.CanAfford(card.Cost));
            }
        }

        private void RefreshHand()
        {
            for (int i = 0; i < cardViews.Length; i++)
                cardViews[i].Show(playerCards.Hand[i]);

            if (nextCardIcon != null)
                nextCardIcon.sprite = playerCards.NextCard != null ? playerCards.NextCard.Icon : null;
        }

        private void RefreshSelection(int selectedIndex)
        {
            for (int i = 0; i < cardViews.Length; i++)
                cardViews[i].SetSelected(i == selectedIndex);
        }

        private void ShowResult(MatchResult result)
        {
            resultPanel.SetActive(true);
            resultText.text = result switch
            {
                MatchResult.Victory => "Victory",
                MatchResult.Defeat => "Defeat",
                _ => "Draw"
            };
        }
    }
}
