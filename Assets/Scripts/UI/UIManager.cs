using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnitySlot.Slot;

namespace UnitySlot.UI
{
    /// <summary>
    /// Manages all HUD elements, button listeners, lever pull visuals,
    /// win/loss status banners, and modal popups.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Text Displays")]
        [SerializeField] private Text balanceText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text soundLabelText;

        [Header("Primary Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button leverButton;
        [SerializeField] private Button betDecreaseButton;
        [SerializeField] private Button betIncreaseButton;

        [Header("Top Utility Controls")]
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Button resetButton;

        [Header("Popups")]
        [SerializeField] private GameObject paytablePopup;
        [SerializeField] private Button closePaytableButton;
        [SerializeField] private GameObject confirmResetPopup;
        [SerializeField] private Button confirmYesButton;
        [SerializeField] private Button confirmNoButton;

        [Header("Lever Visuals")]
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;
        [SerializeField] private Vector2 leverUpPos = new Vector2(274.5f, -119f);
        [SerializeField] private Vector2 leverUpSize = new Vector2(94f, 272f);
        [SerializeField] private Vector2 leverDownPos = new Vector2(274.5f, -281.5f);
        [SerializeField] private Vector2 leverDownSize = new Vector2(94f, 61f);

        private Coroutine _leverCoroutine;
        private Coroutine _statusPulseCoroutine;

        public event Action OnSpinPressed;
        public event Action OnBetIncreasePressed;
        public event Action OnBetDecreasePressed;
        public event Action OnSoundTogglePressed;
        public event Action OnResetConfirmed;
        public event Action<bool> OnPopupVisibilityChanged;

        private void Awake()
        {
            RegisterListeners();
        }

        private void OnDestroy()
        {
            UnregisterListeners();
        }

        private void RegisterListeners()
        {
            if (spinButton != null) spinButton.onClick.AddListener(() => OnSpinPressed?.Invoke());
            if (leverButton != null) leverButton.onClick.AddListener(() => OnSpinPressed?.Invoke());
            if (betDecreaseButton != null) betDecreaseButton.onClick.AddListener(() => OnBetDecreasePressed?.Invoke());
            if (betIncreaseButton != null) betIncreaseButton.onClick.AddListener(() => OnBetIncreasePressed?.Invoke());
            if (soundToggleButton != null) soundToggleButton.onClick.AddListener(() => OnSoundTogglePressed?.Invoke());

            if (paytableButton != null) paytableButton.onClick.AddListener(TogglePaytable);
            if (closePaytableButton != null) closePaytableButton.onClick.AddListener(() => SetPaytableOpen(false));
            if (resetButton != null) resetButton.onClick.AddListener(() => SetConfirmPopupOpen(true));
            if (confirmYesButton != null) confirmYesButton.onClick.AddListener(HandleConfirmYes);
            if (confirmNoButton != null) confirmNoButton.onClick.AddListener(() => SetConfirmPopupOpen(false));
        }

        private void UnregisterListeners()
        {
            if (spinButton != null) spinButton.onClick.RemoveAllListeners();
            if (leverButton != null) leverButton.onClick.RemoveAllListeners();
            if (betDecreaseButton != null) betDecreaseButton.onClick.RemoveAllListeners();
            if (betIncreaseButton != null) betIncreaseButton.onClick.RemoveAllListeners();
            if (soundToggleButton != null) soundToggleButton.onClick.RemoveAllListeners();
            if (paytableButton != null) paytableButton.onClick.RemoveAllListeners();
            if (closePaytableButton != null) closePaytableButton.onClick.RemoveAllListeners();
            if (resetButton != null) resetButton.onClick.RemoveAllListeners();
            if (confirmYesButton != null) confirmYesButton.onClick.RemoveAllListeners();
            if (confirmNoButton != null) confirmNoButton.onClick.RemoveAllListeners();
        }

        public void UpdateBalance(int balance)
        {
            if (balanceText != null)
            {
                balanceText.text = $"${balance:N0}";
            }
        }

        public void UpdateBet(int bet)
        {
            if (betText != null)
            {
                betText.text = $"${bet:N0}";
            }
        }

        public void UpdateWin(int win)
        {
            if (winText != null)
            {
                winText.text = $"${win:N0}";
                winText.color = win > 0 ? new Color(1f, 0.9f, 0.25f) : new Color(0.78f, 0.78f, 0.85f);
            }
        }

        public void UpdateSoundLabel(bool isMuted)
        {
            if (soundLabelText != null)
            {
                soundLabelText.text = isMuted ? "SOUND: OFF" : "SOUND: ON";
                soundLabelText.color = isMuted ? new Color(1f, 0.55f, 0.55f) : new Color(0.55f, 1f, 0.7f);
            }
        }

        public void SetControlsInteractable(bool canSpin, bool canDecreaseBet, bool canIncreaseBet)
        {
            if (spinButton != null) spinButton.interactable = canSpin;
            if (leverButton != null) leverButton.interactable = canSpin;
            if (betDecreaseButton != null) betDecreaseButton.interactable = canDecreaseBet;
            if (betIncreaseButton != null) betIncreaseButton.interactable = canIncreaseBet;
        }

        public void ShowSpinningMessage()
        {
            SetStatus("GOOD LUCK!", new Color(0.75f, 0.95f, 1f), false);
        }

        public void ShowSpinResult(WinResult result)
        {
            if (result.IsJackpot)
            {
                SetStatus($"JACKPOT! +${result.Payout:N0}!", new Color(1f, 0.86f, 0.2f), true);
            }
            else if (result.IsWin)
            {
                string symName = result.WinningSymbol != null ? result.WinningSymbol.DisplayName.ToUpperInvariant() : "WIN";
                SetStatus($"{symName} WIN! +${result.Payout:N0}", new Color(0.45f, 1f, 0.65f), true);
            }
            else
            {
                SetStatus("TRY AGAIN!", new Color(0.85f, 0.85f, 0.95f), false);
            }
        }

        public void ShowInsufficientBalance()
        {
            SetStatus("INSUFFICIENT COINS!", new Color(1f, 0.45f, 0.45f), true);
        }

        public void ShowReadyMessage()
        {
            SetStatus("PRESS SPIN OR PULL LEVER!", new Color(1f, 0.94f, 0.72f), false);
        }

        public void PlayLeverPullAnimation()
        {
            if (leverImage == null || leverUpSprite == null || leverDownSprite == null)
            {
                return;
            }
            if (_leverCoroutine != null)
            {
                StopCoroutine(_leverCoroutine);
            }
            _leverCoroutine = StartCoroutine(LeverRoutine());
        }

        public void TogglePaytable()
        {
            bool isCurrentlyOpen = paytablePopup != null && paytablePopup.activeSelf;
            SetPaytableOpen(!isCurrentlyOpen);
        }

        public void SetPaytableOpen(bool isOpen)
        {
            if (paytablePopup != null)
            {
                paytablePopup.SetActive(isOpen);
                if (isOpen && confirmResetPopup != null)
                {
                    confirmResetPopup.SetActive(false);
                }
                NotifyPopupState();
            }
        }

        public void SetConfirmPopupOpen(bool isOpen)
        {
            if (confirmResetPopup != null)
            {
                confirmResetPopup.SetActive(isOpen);
                if (isOpen && paytablePopup != null)
                {
                    paytablePopup.SetActive(false);
                }
                NotifyPopupState();
            }
        }

        private void HandleConfirmYes()
        {
            SetConfirmPopupOpen(false);
            OnResetConfirmed?.Invoke();
        }

        private void NotifyPopupState()
        {
            bool anyOpen = (paytablePopup != null && paytablePopup.activeSelf) ||
                           (confirmResetPopup != null && confirmResetPopup.activeSelf);
            OnPopupVisibilityChanged?.Invoke(anyOpen);
        }

        private IEnumerator LeverRoutine()
        {
            SetLeverState(true);
            yield return new WaitForSeconds(0.28f);
            SetLeverState(false);
            _leverCoroutine = null;
        }

        private void SetLeverState(bool pulledDown)
        {
            if (leverImage == null) return;
            RectTransform rt = leverImage.rectTransform;
            leverImage.sprite = pulledDown ? leverDownSprite : leverUpSprite;
            rt.anchoredPosition = pulledDown ? leverDownPos : leverUpPos;
            rt.sizeDelta = pulledDown ? leverDownSize : leverUpSize;
        }

        private void SetStatus(string message, Color color, bool pulse)
        {
            if (statusText == null) return;

            if (_statusPulseCoroutine != null)
            {
                StopCoroutine(_statusPulseCoroutine);
                _statusPulseCoroutine = null;
            }

            statusText.rectTransform.localScale = Vector3.one;
            statusText.text = message;
            statusText.color = color;

            if (pulse)
            {
                _statusPulseCoroutine = StartCoroutine(PulseStatusRoutine());
            }
        }

        private IEnumerator PulseStatusRoutine()
        {
            float elapsed = 0f;
            const float duration = 0.45f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
                statusText.rectTransform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            statusText.rectTransform.localScale = Vector3.one;
            _statusPulseCoroutine = null;
        }
    }
}
