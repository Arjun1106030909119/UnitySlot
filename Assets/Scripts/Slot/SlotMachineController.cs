using System;
using System.Collections;
using UnityEngine;
using UnitySlot.Data;

namespace UnitySlot.Slot
{
    /// <summary>
    /// Coordinates weighted RNG outcome generation, staggered reel spins,
    /// win calculation, and winning symbol highlights.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [Header("Reels & Symbols")]
        [SerializeField] private ReelController[] reels;
        [SerializeField] private SymbolData[] symbolPool;

        [Header("Staggered Timing (seconds)")]
        [SerializeField] private float baseSpinDuration = 1.0f;
        [SerializeField] private float reelStopStagger = 0.42f;

        private readonly WinCalculator _winCalculator = new WinCalculator();
        private SymbolData[] _plannedOutcomes;
        private int _stoppedCount;

        public bool IsSpinning { get; private set; }
        public SymbolData[] SymbolPool => symbolPool;

        public event Action OnSpinStarted;
        public event Action<int> OnReelStopped;
        public event Action<WinResult> OnSpinCompleted;

        private void Awake()
        {
            InitializeReels();
        }

        public void InitializeReels()
        {
            if (reels == null) return;
            foreach (ReelController reel in reels)
            {
                if (reel != null)
                {
                    reel.Initialize(symbolPool);
                }
            }
        }

        public void Spin(int betAmount)
        {
            if (IsSpinning || reels == null || reels.Length == 0 || symbolPool == null || symbolPool.Length == 0)
            {
                return;
            }

            StartCoroutine(SpinSequenceRoutine(betAmount));
        }

        public void ClearHighlights()
        {
            if (reels == null) return;
            foreach (ReelController reel in reels)
            {
                if (reel != null)
                {
                    reel.ClearHighlight();
                }
            }
        }

        private IEnumerator SpinSequenceRoutine(int betAmount)
        {
            IsSpinning = true;
            ClearHighlights();

            // Pre-calculate final reel outcomes using weighted UnityEngine.Random before animation starts
            _plannedOutcomes = new SymbolData[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                _plannedOutcomes[i] = PickWeightedSymbol();
            }

            OnSpinStarted?.Invoke();

            _stoppedCount = 0;
            for (int i = 0; i < reels.Length; i++)
            {
                int reelIndex = i;
                float duration = baseSpinDuration + (i * reelStopStagger);
                reels[i].StartSpin(_plannedOutcomes[i], duration, () =>
                {
                    _stoppedCount++;
                    OnReelStopped?.Invoke(reelIndex);
                });
            }

            while (_stoppedCount < reels.Length)
            {
                yield return null;
            }

            WinResult result = _winCalculator.Evaluate(_plannedOutcomes, betAmount);
            if (result.IsWin && result.WinningSymbol != null)
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (result.WinningReels != null && i < result.WinningReels.Length && result.WinningReels[i])
                    {
                        reels[i].SetWinHighlight(true, result.WinningSymbol.HighlightColor);
                    }
                }
            }

            IsSpinning = false;
            OnSpinCompleted?.Invoke(result);
        }

        private SymbolData PickWeightedSymbol()
        {
            int totalWeight = 0;
            foreach (SymbolData sym in symbolPool)
            {
                if (sym != null)
                {
                    totalWeight += Mathf.Max(1, sym.Weight);
                }
            }

            if (totalWeight <= 0)
            {
                return symbolPool[0];
            }

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int cumulative = 0;
            foreach (SymbolData sym in symbolPool)
            {
                if (sym == null) continue;
                cumulative += Mathf.Max(1, sym.Weight);
                if (roll < cumulative)
                {
                    return sym;
                }
            }

            return symbolPool[symbolPool.Length - 1];
        }
    }
}
