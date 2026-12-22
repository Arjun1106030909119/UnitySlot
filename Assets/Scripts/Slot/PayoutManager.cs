using System;
using UnityEngine;

namespace UnitySlot.Slot
{
    /// <summary>
    /// Manages virtual coin balance, bet steps, bet deductions, and payout credits.
    /// </summary>
    public class PayoutManager : MonoBehaviour
    {
        [Header("Economy Settings")]
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 5, 10, 25, 50, 100 };
        [SerializeField] private int defaultBetIndex = 1;

        public int Balance { get; private set; }
        public int CurrentBetIndex { get; private set; }
        public int CurrentBet => betOptions != null && betOptions.Length > 0 ? betOptions[CurrentBetIndex] : 10;
        public int LastWin { get; private set; }

        public event Action<int> OnBalanceChanged;
        public event Action<int> OnBetChanged;
        public event Action<int> OnWinChanged;

        private void Awake()
        {
            InitializeEconomy();
        }

        public void InitializeEconomy()
        {
            Balance = Mathf.Max(0, startingBalance);
            CurrentBetIndex = Mathf.Clamp(defaultBetIndex, 0, Mathf.Max(0, betOptions.Length - 1));
            LastWin = 0;
            NotifyAll();
        }

        public bool CanAffordCurrentBet()
        {
            return Balance >= CurrentBet;
        }

        public bool TryPlaceBet()
        {
            if (!CanAffordCurrentBet())
            {
                return false;
            }

            Balance -= CurrentBet;
            LastWin = 0;
            OnBalanceChanged?.Invoke(Balance);
            OnWinChanged?.Invoke(LastWin);
            return true;
        }

        public void AwardPayout(int amount)
        {
            if (amount <= 0)
            {
                LastWin = 0;
                OnWinChanged?.Invoke(0);
                return;
            }

            Balance += amount;
            LastWin = amount;
            OnBalanceChanged?.Invoke(Balance);
            OnWinChanged?.Invoke(LastWin);
        }

        public bool IncreaseBet()
        {
            if (betOptions == null || betOptions.Length == 0 || CurrentBetIndex >= betOptions.Length - 1)
            {
                return false;
            }

            CurrentBetIndex++;
            OnBetChanged?.Invoke(CurrentBet);
            return true;
        }

        public bool DecreaseBet()
        {
            if (betOptions == null || betOptions.Length == 0 || CurrentBetIndex <= 0)
            {
                return false;
            }

            CurrentBetIndex--;
            OnBetChanged?.Invoke(CurrentBet);
            return true;
        }

        public void ResetBalance()
        {
            Balance = Mathf.Max(0, startingBalance);
            LastWin = 0;
            NotifyAll();
        }

        public bool CanIncreaseBet() => betOptions != null && CurrentBetIndex < betOptions.Length - 1;
        public bool CanDecreaseBet() => CurrentBetIndex > 0;

        private void NotifyAll()
        {
            OnBalanceChanged?.Invoke(Balance);
            OnBetChanged?.Invoke(CurrentBet);
            OnWinChanged?.Invoke(LastWin);
        }
    }
}
