using UnityEditor;
using UnityEngine;
using UnitySlot.Data;
using UnitySlot.Slot;

namespace UnitySlot.Editor
{
    /// <summary>
    /// Phase 5 verification suite: validates every winning & losing combination
    /// and exact balance/payout math against the Paytable & Rules.
    /// </summary>
    public static class SlotMachineVerification
    {
        [MenuItem("Slot Machine/Run Logic Self-Test", false, 20)]
        public static void RunSelfTests()
        {
            int passed = 0;
            int failed = 0;

            SymbolData s7 = ScriptableObject.CreateInstance<SymbolData>();
            s7.Configure("7", "Red 7", null, 2, 20, 0, Color.red);

            SymbolData sBell = ScriptableObject.CreateInstance<SymbolData>();
            sBell.Configure("bell", "Gold Bell", null, 4, 10, 0, Color.yellow);

            SymbolData sBar = ScriptableObject.CreateInstance<SymbolData>();
            sBar.Configure("bar", "BAR", null, 6, 6, 0, Color.cyan);

            SymbolData sCherry = ScriptableObject.CreateInstance<SymbolData>();
            sCherry.Configure("cherry", "Cherry", null, 8, 4, 2, Color.magenta);

            WinCalculator calc = new WinCalculator();

            void Assert(bool condition, string name)
            {
                if (condition) { passed++; }
                else { failed++; Debug.LogError("[SelfTest FAILED] " + name); }
            }

            // --- All Winning Combinations ---
            // 1. 3 Red 7 = 20x
            WinResult r7 = calc.Evaluate(new[] { s7, s7, s7 }, 10);
            Assert(r7.IsWin && r7.IsJackpot && r7.Multiplier == 20 && r7.Payout == 200, "3x Red 7 = 20x (200)");

            // 2. 3 Gold Bell = 10x
            WinResult rBell = calc.Evaluate(new[] { sBell, sBell, sBell }, 25);
            Assert(rBell.IsWin && !rBell.IsJackpot && rBell.Multiplier == 10 && rBell.Payout == 250, "3x Gold Bell = 10x (250)");

            // 3. 3 BAR = 6x
            WinResult rBar = calc.Evaluate(new[] { sBar, sBar, sBar }, 50);
            Assert(rBar.IsWin && !rBar.IsJackpot && rBar.Multiplier == 6 && rBar.Payout == 300, "3x BAR = 6x (300)");

            // 4. 3 Cherry = 4x (must NOT pay 2x)
            WinResult rCherry3 = calc.Evaluate(new[] { sCherry, sCherry, sCherry }, 10);
            Assert(rCherry3.IsWin && !rCherry3.IsJackpot && rCherry3.Multiplier == 4 && rCherry3.Payout == 40, "3x Cherry = 4x (40)");

            // 5. Exactly 2 Cherry in all 3 positions = 2x
            WinResult rCherry2A = calc.Evaluate(new[] { sCherry, sCherry, sBar }, 10);
            Assert(rCherry2A.IsWin && rCherry2A.Multiplier == 2 && rCherry2A.Payout == 20 && rCherry2A.WinningReels[0] && rCherry2A.WinningReels[1] && !rCherry2A.WinningReels[2], "2x Cherry [0,1] = 2x (20)");

            WinResult rCherry2B = calc.Evaluate(new[] { sBell, sCherry, sCherry }, 10);
            Assert(rCherry2B.IsWin && rCherry2B.Multiplier == 2 && rCherry2B.Payout == 20 && !rCherry2B.WinningReels[0] && rCherry2B.WinningReels[1] && rCherry2B.WinningReels[2], "2x Cherry [1,2] = 2x (20)");

            WinResult rCherry2C = calc.Evaluate(new[] { sCherry, s7, sCherry }, 10);
            Assert(rCherry2C.IsWin && rCherry2C.Multiplier == 2 && rCherry2C.Payout == 20 && rCherry2C.WinningReels[0] && !rCherry2C.WinningReels[1] && rCherry2C.WinningReels[2], "2x Cherry [0,2] = 2x (20)");

            // --- Losing Combinations (0x) ---
            WinResult lossAllDiff = calc.Evaluate(new[] { s7, sBell, sBar }, 10);
            Assert(!lossAllDiff.IsWin && lossAllDiff.Multiplier == 0 && lossAllDiff.Payout == 0, "All different = 0x");

            WinResult lossSingleCherry = calc.Evaluate(new[] { sCherry, sBell, sBar }, 10);
            Assert(!lossSingleCherry.IsWin && lossSingleCherry.Multiplier == 0 && lossSingleCherry.Payout == 0, "Single Cherry = 0x");

            WinResult lossTwo7s = calc.Evaluate(new[] { s7, s7, sBell }, 10);
            Assert(!lossTwo7s.IsWin && lossTwo7s.Payout == 0, "2x Red 7 = 0x");

            WinResult lossTwoBells = calc.Evaluate(new[] { sBell, sBar, sBell }, 10);
            Assert(!lossTwoBells.IsWin && lossTwoBells.Payout == 0, "2x Bell = 0x");

            WinResult lossTwoBars = calc.Evaluate(new[] { s7, sBar, sBar }, 10);
            Assert(!lossTwoBars.IsWin && lossTwoBars.Payout == 0, "2x BAR = 0x");

            // --- Balance & Payout Math: balanceAfterSpin = balanceBeforeSpin - betAmount + totalPayout ---
            GameObject go = new GameObject("TempPayoutTest");
            PayoutManager pm = go.AddComponent<PayoutManager>();
            pm.InitializeEconomy();
            int before = pm.Balance;
            int bet = pm.CurrentBet;
            Assert(before == 1000 && bet == 10, "Initial balance 1000, bet 10");

            Assert(pm.TryPlaceBet() && pm.Balance == before - bet, "Deduct bet -> 990");
            WinResult win = calc.Evaluate(new[] { sBar, sBar, sBar }, bet); // 10 * 6 = 60
            pm.AwardPayout(win.Payout);
            Assert(pm.Balance == before - bet + win.Payout && pm.LastWin == 60, "Balance after 3x BAR = 1050, LastWin = 60");

            // Drain to < 5 and verify insufficient balance check
            while (pm.TryPlaceBet()) { }
            Assert(!pm.TryPlaceBet(), "Insufficient balance blocks spin");
            pm.ResetBalance();
            Assert(pm.Balance == 1000 && pm.LastWin == 0, "Reset restores 1000 and clears LastWin");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(s7);
            Object.DestroyImmediate(sBell);
            Object.DestroyImmediate(sBar);
            Object.DestroyImmediate(sCherry);

            Debug.Log($"[SlotMachineVerification] Completed: {passed} passed, {failed} failed.");
        }
    }
}
