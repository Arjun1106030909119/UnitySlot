using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnitySlot.Data;

namespace UnitySlot.Slot
{
    /// <summary>
    /// Controls a single vertical reel strip: smooth acceleration, continuous wrapping,
    /// deterministic landing on the pre-selected target symbol, and win highlight pulse.
    /// </summary>
    public class ReelController : MonoBehaviour
    {
        [Header("Reel Strip Configuration")]
        [SerializeField] private RectTransform[] symbolSlots;
        [SerializeField] private Image[] symbolImages;
        [SerializeField] private float cellSpacing = 70f;
        [SerializeField] private float spinSpeed = 1450f;
        [SerializeField] private float settleDuration = 0.32f;

        private SymbolData[] _symbolPool;
        private SymbolData[] _slotSymbols;
        private Coroutine _spinCoroutine;
        private Coroutine _highlightCoroutine;
        private int _centerSlotIndex = 2;

        public bool IsSpinning { get; private set; }
        public SymbolData CurrentCenterSymbol { get; private set; }

        public void Initialize(SymbolData[] pool)
        {
            _symbolPool = pool;
            if (symbolSlots == null || symbolSlots.Length == 0)
            {
                return;
            }

            _slotSymbols = new SymbolData[symbolSlots.Length];
            int mid = symbolSlots.Length / 2;
            _centerSlotIndex = mid;

            for (int i = 0; i < symbolSlots.Length; i++)
            {
                float y = (mid - i) * cellSpacing;
                symbolSlots[i].anchoredPosition = new Vector2(0f, y);
                SymbolData randomSym = GetRandomSymbol();
                SetSlotSymbol(i, randomSym);
            }

            CurrentCenterSymbol = _slotSymbols[_centerSlotIndex];
            ApplyRowFocusDimming();
        }

        public void StartSpin(SymbolData targetSymbol, float duration, Action onStopped)
        {
            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }
            ClearHighlight();
            _spinCoroutine = StartCoroutine(SpinRoutine(targetSymbol, duration, onStopped));
        }

        public void SetWinHighlight(bool active, Color glowColor)
        {
            if (_highlightCoroutine != null)
            {
                StopCoroutine(_highlightCoroutine);
                _highlightCoroutine = null;
            }

            if (!active)
            {
                ResetSlotVisuals();
                return;
            }

            _highlightCoroutine = StartCoroutine(HighlightPulseRoutine(glowColor));
        }

        public void ClearHighlight()
        {
            if (_highlightCoroutine != null)
            {
                StopCoroutine(_highlightCoroutine);
                _highlightCoroutine = null;
            }
            ResetSlotVisuals();
        }

        private IEnumerator SpinRoutine(SymbolData targetSymbol, float duration, Action onStopped)
        {
            IsSpinning = true;
            int count = symbolSlots.Length;
            float totalSpan = count * cellSpacing;
            float bottomLimit = -((count / 2f) * cellSpacing + cellSpacing * 0.5f);

            // Brief mechanical anticipation kick upward before dropping into full spin
            float kickElapsed = 0f;
            const float kickDuration = 0.08f;
            while (kickElapsed < kickDuration)
            {
                kickElapsed += Time.deltaTime;
                float t = kickElapsed / kickDuration;
                float offset = Mathf.Sin(t * Mathf.PI) * 10f;
                for (int i = 0; i < count; i++)
                {
                    Vector2 p = symbolSlots[i].anchoredPosition;
                    symbolSlots[i].anchoredPosition = new Vector2(0f, p.y + offset * Time.deltaTime * 15f);
                }
                yield return null;
            }

            // Smooth acceleration + constant high-speed spin
            float elapsed = 0f;
            float currentSpeed = spinSpeed * 0.25f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float accelT = Mathf.Clamp01(elapsed / 0.22f);
                currentSpeed = Mathf.Lerp(spinSpeed * 0.25f, spinSpeed, accelT);
                float deltaY = currentSpeed * Time.deltaTime;

                for (int i = 0; i < count; i++)
                {
                    Vector2 pos = symbolSlots[i].anchoredPosition;
                    pos.y -= deltaY;
                    if (pos.y <= bottomLimit)
                    {
                        pos.y += totalSpan;
                        SetSlotSymbol(i, GetRandomSymbol());
                    }
                    symbolSlots[i].anchoredPosition = pos;
                }
                yield return null;
            }

            // Prepare deterministic landing: arrange slots cleanly above & below center,
            // with the target symbol guaranteed to land at y = 0.
            int mid = count / 2;
            _centerSlotIndex = mid;
            float startOffset = cellSpacing * 1.35f;

            for (int i = 0; i < count; i++)
            {
                SymbolData sym = (i == mid) ? targetSymbol : GetRandomSymbol();
                SetSlotSymbol(i, sym);
            }
            CurrentCenterSymbol = targetSymbol;

            // Smooth deceleration with slight mechanical overshoot & settle
            float settleElapsed = 0f;
            while (settleElapsed < settleDuration)
            {
                settleElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(settleElapsed / settleDuration);
                // EaseOutBack for authentic mechanical reel bounce
                float eased = EaseOutBack(t, 1.35f);
                float currentOffset = Mathf.LerpUnclamped(startOffset, 0f, eased);

                for (int i = 0; i < count; i++)
                {
                    float targetY = (mid - i) * cellSpacing + currentOffset;
                    symbolSlots[i].anchoredPosition = new Vector2(0f, targetY);
                }
                yield return null;
            }

            // Snap to exact final positions
            for (int i = 0; i < count; i++)
            {
                symbolSlots[i].anchoredPosition = new Vector2(0f, (mid - i) * cellSpacing);
            }

            IsSpinning = false;
            _spinCoroutine = null;
            ApplyRowFocusDimming();
            onStopped?.Invoke();
        }

        private IEnumerator HighlightPulseRoutine(Color glowColor)
        {
            if (symbolSlots == null || _centerSlotIndex >= symbolSlots.Length)
            {
                yield break;
            }

            RectTransform centerRt = symbolSlots[_centerSlotIndex];
            Image centerImg = symbolImages[_centerSlotIndex];
            float t = 0f;

            while (true)
            {
                t += Time.deltaTime * 5.5f;
                float wave = (Mathf.Sin(t) + 1f) * 0.5f;
                float scale = Mathf.Lerp(1f, 1.18f, wave);
                centerRt.localScale = new Vector3(scale, scale, 1f);
                centerImg.color = Color.Lerp(Color.white, glowColor, wave * 0.65f);
                yield return null;
            }
        }

        private void ResetSlotVisuals()
        {
            if (symbolSlots == null) return;
            for (int i = 0; i < symbolSlots.Length; i++)
            {
                if (symbolSlots[i] != null)
                {
                    symbolSlots[i].localScale = Vector3.one;
                }
                if (symbolImages != null && i < symbolImages.Length && symbolImages[i] != null)
                {
                    symbolImages[i].color = Color.white;
                }
            }
            ApplyRowFocusDimming();
        }

        private void ApplyRowFocusDimming()
        {
            if (symbolImages == null) return;
            for (int i = 0; i < symbolImages.Length; i++)
            {
                if (symbolImages[i] == null) continue;
                symbolImages[i].color = (i == _centerSlotIndex)
                    ? Color.white
                    : new Color(0.76f, 0.78f, 0.86f, 0.85f);
            }
        }

        private void SetSlotSymbol(int index, SymbolData data)
        {
            if (data == null || symbolImages == null || index >= symbolImages.Length)
            {
                return;
            }

            _slotSymbols[index] = data;
            symbolImages[index].sprite = data.Sprite;
        }

        private SymbolData GetRandomSymbol()
        {
            if (_symbolPool == null || _symbolPool.Length == 0)
            {
                return null;
            }
            return _symbolPool[UnityEngine.Random.Range(0, _symbolPool.Length)];
        }

        private static float EaseOutBack(float t, float overshoot)
        {
            float c3 = overshoot + 1f;
            float u = t - 1f;
            return 1f + c3 * (u * u * u) + overshoot * (u * u);
        }
    }
}
