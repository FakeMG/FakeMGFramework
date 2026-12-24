using DG.Tweening;
using FakeMG.Framework.UI.ButtonSelection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeMG.Framework.UI
{
    /// <summary>Enlarges the button while the player is on it, and shrinks it while it is pressed.</summary>
    /// <remarks>
    /// Needs a <see cref="UIFocusTracker"/> on the EventSystem to know when the player is on it. Hovering only enlarges: it
    /// never selects, so the pointer passing over a button changes nothing else.
    /// </remarks>
    [RequireComponent(typeof(Button))]
    public class ButtonScaler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IUIFocusHandler
    {
        [SerializeField] private Transform _targetTransform;
        [SerializeField] private Button _button;
        [Tooltip("Applied while the player is on the button.")]
        [SerializeField] private float _selectScaleMultiplier = 1.2f;
        [SerializeField] private float _pressedShrinkAmount = 0.15f;
        [SerializeField] private float _animationDuration = 0.1f;

        private Vector3 _normalScale;
        private bool _isNormalScaleCaptured;
        private bool _isFocused;
        private bool _isPressed;
        private bool _isKeptEnlarged;

        public Transform TargetTransform
        {
            get => _targetTransform;
            set => _targetTransform = value;
        }

        private void Reset()
        {
            _targetTransform = transform;
            _button = GetComponent<Button>();
            _selectScaleMultiplier = 1.2f;
            _pressedShrinkAmount = 0.15f;
            _animationDuration = 0.1f;
        }

        private void Awake()
        {
            CaptureNormalScaleOnce();
        }

        private void OnDisable()
        {
            _isFocused = false;
            _isPressed = false;
            SnapToCurrentScale();
        }

        /// <summary>Keeps the button enlarged whatever the player is on, e.g. for the tab of the shown page.</summary>
        public void SetKeptEnlarged(bool isKeptEnlarged)
        {
            _isKeptEnlarged = isKeptEnlarged;
            AnimateToCurrentScale();
        }

        /// <summary>Ends any animation at the scale it was heading to.</summary>
        public void SnapToCurrentScale()
        {
            CaptureNormalScaleOnce();
            _targetTransform.DOKill();
            _targetTransform.localScale = GetCurrentScale();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_button.interactable) return;

            _isPressed = true;
            AnimateToCurrentScale();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            AnimateToCurrentScale();
        }

        public void OnFocusGained()
        {
            _isFocused = true;
            AnimateToCurrentScale();
        }

        public void OnFocusLost()
        {
            _isFocused = false;
            AnimateToCurrentScale();
        }

        /// <remarks>Not only in Awake: a tab system may set the scale before this button has woken up.</remarks>
        private void CaptureNormalScaleOnce()
        {
            if (_isNormalScaleCaptured) return;

            _isNormalScaleCaptured = true;
            if (_targetTransform == null)
            {
                _targetTransform = transform;
            }

            _normalScale = _targetTransform.localScale;
            if (_normalScale == Vector3.zero)
            {
                _normalScale = Vector3.one;
            }
        }

        private Vector3 GetCurrentScale()
        {
            bool isEnlarged = _isKeptEnlarged || (_isFocused && _button.interactable);
            Vector3 restingScale = isEnlarged ? _normalScale * _selectScaleMultiplier : _normalScale;
            return _isPressed ? restingScale - Vector3.one * _pressedShrinkAmount : restingScale;
        }

        private void AnimateToCurrentScale()
        {
            if (!gameObject.activeInHierarchy)
            {
                SnapToCurrentScale();
                return;
            }

            CaptureNormalScaleOnce();
            _targetTransform.DOKill();

            _targetTransform.DOScale(GetCurrentScale(), _animationDuration)
                .SetEase(Ease.InOutQuad)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }
}