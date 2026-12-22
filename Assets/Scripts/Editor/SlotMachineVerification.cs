using UnityEditor;
using UnityEngine;
using UnitySlot.Data;
using UnitySlot.Slot;

namespace UnitySlot.Editor
{
    /// <summary>
    /// Phase 5 verification suite: validates WinCalculator and PayoutManager rules.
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

            // Test 1: 3x Red 7 Jackpot
            WinResult r1 = calc.Evaluate(new[] { s7, s7, s7 }, 10);
            Assert(r1.IsWin && r1.IsJackpot && r1.Payout == 200, "3x Red 7 Jackpot = 200");

            // Test 2: 3x Bell
            WinResult r2 = calc.Evaluate(new[] { sBell, sBell, sBell }, 25);
            Assert(r2.IsWin && !r2.IsJackpot && r2.Payout == 250, "3x Bell = 250");

            // Test 3: 2x Cherry bonus
            WinResult r3 = calc.Evaluate(new[] { sCherry, sBar, sCherry }, 10);
            Assert(r3.IsWin && r3.Payout == 20, "2x Cherry = 20");

            // Test 4: Losing spin
            WinResult r4 = calc.Evaluate(new[] { s7, sBell, sBar }, 10);
            Assert(!r4.IsWin && r4.Payout == 0, "Losing spin = 0");

            // Test 5: PayoutManager balance & insufficient funds
            GameObject go = new GameObject("TempPayoutTest");
            PayoutManager pm = go.AddComponent<PayoutManager>();
            pm.InitializeEconomy();
            Assert(pm.Balance == 1000 && pm.CurrentBet == 10, "Initial balance 1000, bet 10");
            Assert(pm.TryPlaceBet() && pm.Balance == 990, "Deduct bet -> 990");
            pm.AwardPayout(100);
            Assert(pm.Balance == 1090 && pm.LastWin == 100, "Award payout -> 1090");

            // Drain to < 5 and verify insufficient balance check
            while (pm.TryPlaceBet()) { }
            Assert(!pm.TryPlaceBet(), "Insufficient balance blocks spin");
            pm.ResetBalance();
            Assert(pm.Balance == 1000, "Reset restores 1000");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(s7);
            Object.DestroyImmediate(sBell);
            Object.DestroyImmediate(sBar);
            Object.DestroyImmediate(sCherry);

            Debug.Log($"[SlotMachineVerification] Completed: {passed} passed, {failed} failed.");
        }
    }
}
