using UnityEngine;
using UnitySlot.Audio;
using UnitySlot.Slot;
using UnitySlot.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace UnitySlot.Core
{
    /// <summary>
    /// Coordinates overall game state, input, economy, slot spins, audio, and UI updates.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private SlotMachineController slotMachine;
        [SerializeField] private PayoutManager payoutManager;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private AudioManager audioManager;

        public GameState CurrentState { get; private set; } = GameState.Idle;

        private void OnEnable()
        {
            if (uiManager != null)
            {
                uiManager.OnSpinPressed += HandleSpinRequested;
                uiManager.OnBetIncreasePressed += HandleBetIncrease;
                uiManager.OnBetDecreasePressed += HandleBetDecrease;
                uiManager.OnSoundTogglePressed += HandleSoundToggle;
                uiManager.OnResetConfirmed += HandleResetConfirmed;
                uiManager.OnPopupVisibilityChanged += HandlePopupVisibilityChanged;
            }

            if (slotMachine != null)
            {
                slotMachine.OnSpinStarted += HandleSpinStarted;
                slotMachine.OnReelStopped += HandleReelStopped;
                slotMachine.OnSpinCompleted += HandleSpinCompleted;
            }

            if (payoutManager != null)
            {
                payoutManager.OnBalanceChanged += HandleBalanceChanged;
                payoutManager.OnBetChanged += HandleBetChanged;
                payoutManager.OnWinChanged += HandleWinChanged;
            }
        }

        private void OnDisable()
        {
            if (uiManager != null)
            {
                uiManager.OnSpinPressed -= HandleSpinRequested;
                uiManager.OnBetIncreasePressed -= HandleBetIncrease;
                uiManager.OnBetDecreasePressed -= HandleBetDecrease;
                uiManager.OnSoundTogglePressed -= HandleSoundToggle;
                uiManager.OnResetConfirmed -= HandleResetConfirmed;
                uiManager.OnPopupVisibilityChanged -= HandlePopupVisibilityChanged;
            }

            if (slotMachine != null)
            {
                slotMachine.OnSpinStarted -= HandleSpinStarted;
                slotMachine.OnReelStopped -= HandleReelStopped;
                slotMachine.OnSpinCompleted -= HandleSpinCompleted;
            }

            if (payoutManager != null)
            {
                payoutManager.OnBalanceChanged -= HandleBalanceChanged;
                payoutManager.OnBetChanged -= HandleBetChanged;
                payoutManager.OnWinChanged -= HandleWinChanged;
            }
        }

        private void Start()
        {
            if (payoutManager != null)
            {
                HandleBalanceChanged(payoutManager.Balance);
                HandleBetChanged(payoutManager.CurrentBet);
                HandleWinChanged(payoutManager.LastWin);
            }
            if (uiManager != null)
            {
                uiManager.UpdateSoundLabel(audioManager != null && audioManager.IsMuted);
                uiManager.ShowReadyMessage();
            }
            RefreshControls();
        }

        private void Update()
        {
            if (CurrentState != GameState.Idle) return;

            bool spacePressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                spacePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.Space))
            {
                spacePressed = true;
            }
#endif
            if (spacePressed)
            {
                HandleSpinRequested();
            }
        }

        private void HandleSpinRequested()
        {
            if (CurrentState != GameState.Idle || slotMachine == null || payoutManager == null)
            {
                return;
            }

            if (!payoutManager.TryPlaceBet())
            {
                audioManager?.PlayInsufficientBalance();
                uiManager?.ShowInsufficientBalance();
                uiManager?.SetConfirmPopupOpen(true);
                return;
            }

            CurrentState = GameState.Spinning;
            RefreshControls();
            uiManager?.PlayLeverPullAnimation();
            slotMachine.Spin(payoutManager.CurrentBet);
        }

        private void HandleSpinStarted()
        {
            audioManager?.PlaySpinStart();
            uiManager?.ShowSpinningMessage();
        }

        private void HandleReelStopped(int reelIndex)
        {
            audioManager?.PlayReelStop(reelIndex);
        }

        private void HandleSpinCompleted(WinResult result)
        {
            CurrentState = GameState.Evaluating;
            payoutManager?.AwardPayout(result.Payout);

            if (result.IsWin)
            {
                audioManager?.PlayWin(result.IsJackpot);
            }

            uiManager?.ShowSpinResult(result);
            CurrentState = GameState.Idle;
            RefreshControls();
        }

        private void HandleBetIncrease()
        {
            if (CurrentState != GameState.Idle || payoutManager == null) return;
            if (payoutManager.IncreaseBet())
            {
                audioManager?.PlayButtonClick();
                RefreshControls();
            }
        }

        private void HandleBetDecrease()
        {
            if (CurrentState != GameState.Idle || payoutManager == null) return;
            if (payoutManager.DecreaseBet())
            {
                audioManager?.PlayButtonClick();
                RefreshControls();
            }
        }

        private void HandleSoundToggle()
        {
            if (audioManager == null) return;
            audioManager.ToggleMute();
            audioManager.PlayButtonClick();
            uiManager?.UpdateSoundLabel(audioManager.IsMuted);
        }

        private void HandleResetConfirmed()
        {
            audioManager?.PlayButtonClick();
            slotMachine?.ClearHighlights();
            payoutManager?.ResetBalance();
            uiManager?.ShowReadyMessage();
            RefreshControls();
        }

        private void HandlePopupVisibilityChanged(bool anyPopupOpen)
        {
            audioManager?.PlayButtonClick();
            if (CurrentState == GameState.Spinning || CurrentState == GameState.Evaluating)
            {
                return;
            }
            CurrentState = anyPopupOpen ? GameState.PopupOpen : GameState.Idle;
            RefreshControls();
        }

        private void HandleBalanceChanged(int balance) => uiManager?.UpdateBalance(balance);
        private void HandleBetChanged(int bet) => uiManager?.UpdateBet(bet);
        private void HandleWinChanged(int win) => uiManager?.UpdateWin(win);

        private void RefreshControls()
        {
            if (uiManager == null || payoutManager == null) return;
            bool isIdle = CurrentState == GameState.Idle;
            bool canSpin = isIdle && payoutManager.CanAffordCurrentBet();
            uiManager.SetControlsInteractable(
                canSpin,
                isIdle && payoutManager.CanDecreaseBet(),
                isIdle && payoutManager.CanIncreaseBet());
        }
    }
}
