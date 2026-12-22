using UnityEngine;

namespace UnitySlot.Data
{
    /// <summary>
    /// Configuration for a single slot symbol: visuals, RNG weight, and payout multipliers.
    /// </summary>
    [CreateAssetMenu(fileName = "SymbolData", menuName = "Slot Machine/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [Header("Identity & Visuals")]
        [SerializeField] private string symbolId = "symbol";
        [SerializeField] private string displayName = "Symbol";
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.35f, 1f);

        [Header("Probability & Payouts")]
        [Tooltip("Relative weight used for weighted random outcome selection.")]
        [SerializeField] [Min(1)] private int weight = 10;

        [Tooltip("Payout multiplier (times total bet) for 3 matching symbols on the payline.")]
        [SerializeField] [Min(0)] private int threeOfAKindMultiplier = 5;

        [Tooltip("Optional payout multiplier for 2 matching symbols (e.g., Cherry).")]
        [SerializeField] [Min(0)] private int twoOfAKindMultiplier = 0;

        public string SymbolId => symbolId;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public Color HighlightColor => highlightColor;
        public int Weight => weight;
        public int ThreeOfAKindMultiplier => threeOfAKindMultiplier;
        public int TwoOfAKindMultiplier => twoOfAKindMultiplier;

        public void Configure(
            string id,
            string nameText,
            Sprite symbolSprite,
            int rngWeight,
            int threeMult,
            int twoMult,
            Color glowColor)
        {
            symbolId = id;
            displayName = nameText;
            sprite = symbolSprite;
            weight = Mathf.Max(1, rngWeight);
            threeOfAKindMultiplier = Mathf.Max(0, threeMult);
            twoOfAKindMultiplier = Mathf.Max(0, twoMult);
            highlightColor = glowColor;
        }
    }
}
