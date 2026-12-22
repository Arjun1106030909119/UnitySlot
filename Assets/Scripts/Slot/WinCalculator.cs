using System;
using UnitySlot.Data;

namespace UnitySlot.Slot
{
    /// <summary>
    /// Result of evaluating the center payline after a spin.
    /// </summary>
    public readonly struct WinResult
    {
        public readonly bool IsWin;
        public readonly bool IsJackpot;
        public readonly int Payout;
        public readonly int Multiplier;
        public readonly SymbolData WinningSymbol;
        public readonly bool[] WinningReels;

        public WinResult(
            bool isWin,
            bool isJackpot,
            int payout,
            int multiplier,
            SymbolData winningSymbol,
            bool[] winningReels)
        {
            IsWin = isWin;
            IsJackpot = isJackpot;
            Payout = payout;
            Multiplier = multiplier;
            WinningSymbol = winningSymbol;
            WinningReels = winningReels;
        }
    }

    /// <summary>
    /// Evaluates winning combinations on the center horizontal payline.
    /// </summary>
    public class WinCalculator
    {
        public WinResult Evaluate(SymbolData[] centerSymbols, int betAmount)
        {
            if (centerSymbols == null || centerSymbols.Length < 3)
            {
                return new WinResult(false, false, 0, 0, null, new[] { false, false, false });
            }

            SymbolData s0 = centerSymbols[0];
            SymbolData s1 = centerSymbols[1];
            SymbolData s2 = centerSymbols[2];

            // 3-of-a-kind match
            if (s0 != null && s0 == s1 && s1 == s2 && s0.ThreeOfAKindMultiplier > 0)
            {
                int mult = s0.ThreeOfAKindMultiplier;
                int payout = betAmount * mult;
                bool isJackpot = mult >= 20;
                return new WinResult(true, isJackpot, payout, mult, s0, new[] { true, true, true });
            }

            // 2-of-a-kind match (e.g. Cherry bonus anywhere or adjacent)
            SymbolData twoMatchSymbol = FindTwoOfAKindBonus(s0, s1, s2, out bool[] mask);
            if (twoMatchSymbol != null)
            {
                int mult = twoMatchSymbol.TwoOfAKindMultiplier;
                int payout = betAmount * mult;
                return new WinResult(true, false, payout, mult, twoMatchSymbol, mask);
            }

            return new WinResult(false, false, 0, 0, null, new[] { false, false, false });
        }

        private static SymbolData FindTwoOfAKindBonus(SymbolData s0, SymbolData s1, SymbolData s2, out bool[] mask)
        {
            if (s0 != null && s0 == s1 && s0.TwoOfAKindMultiplier > 0)
            {
                mask = new[] { true, true, false };
                return s0;
            }
            if (s1 != null && s1 == s2 && s1.TwoOfAKindMultiplier > 0)
            {
                mask = new[] { false, true, true };
                return s1;
            }
            if (s0 != null && s0 == s2 && s0.TwoOfAKindMultiplier > 0)
            {
                mask = new[] { true, false, true };
                return s0;
            }

            mask = new[] { false, false, false };
            return null;
        }
    }
}
