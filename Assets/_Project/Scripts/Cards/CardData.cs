using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Base ScriptableObject for every card. Concrete cards: <see cref="UnitData"/> (troops) and <see cref="SpellData"/> (spells).
    /// To add a new card: duplicate an existing asset in Data/ and change its values.
    /// </summary>
    public abstract class CardData : ScriptableObject
    {
        [SerializeField] private string displayName = "Card";
        [SerializeField] private Sprite icon;
        [SerializeField, Range(1, 10)] private int cost = 3;
        [SerializeField, TextArea] private string description;
        [SerializeField] private AudioClip playSfx;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public int Cost => cost;
        public string Description => description;
        public AudioClip PlaySfx => playSfx;

        /// <summary>Placement rule of the card (troops: own half, spells: anywhere on the arena).</summary>
        public abstract bool CanBePlayedAt(Team team, Vector2 position);

        /// <summary>Applies the card. Energy is already spent by <see cref="CardSystem"/>.</summary>
        public abstract void Play(Team team, Vector2 position);
    }
}
