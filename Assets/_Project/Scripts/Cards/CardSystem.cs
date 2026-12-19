using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Deck of one side: 6 cards, 4 in hand, 2 waiting in a queue.
    /// A played card goes to the end of the queue; the first queued card takes its slot.
    /// Used the same way by <see cref="PlayerController"/> and <see cref="AIController"/>.
    /// </summary>
    public class CardSystem : MonoBehaviour
    {
        public const int HandSize = 4;
        public const int DeckSize = 6;

        [SerializeField] private Team team;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private List<CardData> deck = new();
        [SerializeField] private bool shuffleOnStart = true;

        private readonly CardData[] hand = new CardData[HandSize];
        private readonly Queue<CardData> queue = new();

        public Team Team => team;
        public EnergySystem Energy => energy;
        public IReadOnlyList<CardData> Hand => hand;
        public CardData NextCard => queue.Count > 0 ? queue.Peek() : null;

        public event System.Action HandChanged;

        private void Awake()
        {
            var cards = new List<CardData>(deck);
            if (shuffleOnStart) Shuffle(cards);

            for (int i = 0; i < cards.Count; i++)
            {
                if (i < HandSize) hand[i] = cards[i];
                else queue.Enqueue(cards[i]);
            }
        }

        public bool CanPlay(int handIndex, Vector2 position)
        {
            if (!GameManager.IsPlaying || handIndex < 0 || handIndex >= HandSize) return false;

            CardData card = hand[handIndex];
            return card != null && energy.CanAfford(card.Cost) && card.CanBePlayedAt(team, position);
        }

        public bool TryPlay(int handIndex, Vector2 position)
        {
            if (!CanPlay(handIndex, position)) return false;

            CardData card = hand[handIndex];
            energy.TrySpend(card.Cost);
            card.Play(team, position);
            AudioManager.PlaySfx(card.PlaySfx);

            queue.Enqueue(card);
            hand[handIndex] = queue.Dequeue();
            HandChanged?.Invoke();
            return true;
        }

        private static void Shuffle(List<CardData> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        private void OnValidate()
        {
            if (deck.Count > 0 && deck.Count != DeckSize)
                Debug.LogWarning($"{name}: deck should contain exactly {DeckSize} cards (has {deck.Count}).", this);
        }
    }
}
