using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FakeMG.Framework.UI.ButtonSelection
{
    /// <summary>
    /// Draws a frame behind one object. The frame is drawn where it sits in the hierarchy, so a popup that covers the screen
    /// needs its own frame placed behind its buttons, e.g. as the first child of its panel. A framed object inside a scroll
    /// view's <see cref="RectMask2D"/> clips the frame to that mask, as the object itself is clipped. The frame also fades
    /// with the framed object, so one placed outside a popup never outlasts that popup.
    /// </summary>
    // Runs after UIFocusTracker (order 150), so the frame is on the element the player is on this very frame.
    [DefaultExecutionOrder(200)]
    public abstract class ElementFrame : MonoBehaviour
    {
        [Tooltip("Keep its pivot centred: the frame is centred on the framed object, whatever that object's pivot.")]
        [SerializeField] private RectTransform _frameRectTransform;
        [SerializeField] private Vector2 _padding = new(10f, 10f);
        [SerializeField] private float _scaleAnimationSpeed = 15f;
        [SerializeField] private float _appearThreshold = 5f;

        private readonly List<CanvasGroup> _framedCanvasGroups = new();
        private bool _isAppearing;
        private GameObject _framedObject;
        private RectTransform _framedRect;
        private RectMask2D _framedMask;
        private MaskableGraphic[] _frameGraphics;
        private float _appearThresholdSquared;
        private bool _isClipApplied;
        private bool _wasClipped;
        private Rect _appliedClipRect;

        #region Unity Lifecycle

        private void Awake()
        {
            _appearThresholdSquared = _appearThreshold * _appearThreshold;
            _frameGraphics = _frameRectTransform.GetComponentsInChildren<MaskableGraphic>(true);
        }

        /// <remarks>Re-enabled graphics may have lost their clip, so the next update applies it again.</remarks>
        private void OnEnable()
        {
            _isClipApplied = false;
        }

        private void Update()
        {
            GameObject framedObject = FindFramedObject();

            if (framedObject != _framedObject)
            {
                _framedObject = framedObject;
                bool isFramed = framedObject && !IsDrawnAboveFrame(framedObject.transform);
                _framedRect = isFramed ? framedObject.GetComponent<RectTransform>() : null;
                _framedMask = isFramed ? framedObject.GetComponentInParent<RectMask2D>() : null;
                FindFramedCanvasGroups();
            }

            // The framed object may sit on a panel that was hidden, e.g. the button that opened an empty panel.
            if (!_framedRect || !_framedRect.gameObject.activeInHierarchy)
            {
                _frameRectTransform.sizeDelta = Vector2.zero;
                _frameRectTransform.localScale = Vector3.zero;
                _isAppearing = false;
                return;
            }

            // Measured against the frame's parent rather than the frame, whose own scale animates while it appears.
            float framedToFrameScale = _framedRect.lossyScale.x / _frameRectTransform.parent.lossyScale.x;
            Vector2 targetSizePixels = (_framedRect.rect.size + _padding) * framedToFrameScale;

            bool isSizeNearZero = _frameRectTransform.sizeDelta.sqrMagnitude < _appearThresholdSquared;
            if (isSizeNearZero && !_isAppearing)
            {
                _isAppearing = true;
                _frameRectTransform.localScale = Vector3.zero;
            }

            if (_isAppearing)
            {
                _frameRectTransform.localScale = Vector3.Lerp(
                    _frameRectTransform.localScale,
                    Vector3.one,
                    Time.unscaledDeltaTime * _scaleAnimationSpeed
                );

                if (_frameRectTransform.localScale.x >= 0.99f)
                {
                    _frameRectTransform.localScale = Vector3.one;
                    _isAppearing = false;
                }
            }

            _frameRectTransform.position = _framedRect.TransformPoint(_framedRect.rect.center);
            if (_frameRectTransform.sizeDelta != targetSizePixels)
            {
                _frameRectTransform.sizeDelta = targetSizePixels;
            }

            ClipToFramedObjectMaskIfChanged();
            FadeWithFramedObject();
        }

        #endregion

        #region Protected Methods

        /// <summary>Called every frame.</summary>
        /// <returns>Null to hide the frame.</returns>
        protected abstract GameObject FindFramedObject();

        #endregion

        #region Private Methods

        /// <summary>
        /// True for an element on its own sorted canvas that the frame is not part of, e.g. an open dropdown list: the frame
        /// would draw behind that canvas, showing only as slivers around its edges.
        /// </summary>
        private bool IsDrawnAboveFrame(Transform framedTransform)
        {
            Canvas framedCanvas = framedTransform.GetComponentInParent<Canvas>();
            return framedCanvas && framedCanvas.overrideSorting && !_frameRectTransform.IsChildOf(framedCanvas.transform);
        }

        /// <summary>Finds the groups that fade the framed object but not the frame, which Unity already fades with its own.</summary>
        private void FindFramedCanvasGroups()
        {
            _framedCanvasGroups.Clear();
            if (_framedRect)
            {
                _framedRect.GetComponentsInParent(true, _framedCanvasGroups);
                _framedCanvasGroups.RemoveAll(canvasGroup => _frameRectTransform.IsChildOf(canvasGroup.transform));
            }
        }

        /// <remarks>Only writes when the alpha changes, since every write dirties the frame's canvas.</remarks>
        private void FadeWithFramedObject()
        {
            var alpha01 = 1f;
            foreach (CanvasGroup canvasGroup in _framedCanvasGroups)
            {
                if (canvasGroup.enabled)
                {
                    alpha01 *= canvasGroup.alpha;
                }
            }

            foreach (MaskableGraphic frameGraphic in _frameGraphics)
            {
                if (!Mathf.Approximately(frameGraphic.canvasRenderer.GetAlpha(), alpha01))
                {
                    frameGraphic.canvasRenderer.SetAlpha(alpha01);
                }
            }
        }

        /// <remarks>
        /// The mask's rect and the frame's clip rect share one space only while both sit under the same root canvas. Only
        /// writes when the clip changes, since every write dirties the frame's canvas.
        /// </remarks>
        private void ClipToFramedObjectMaskIfChanged()
        {
            bool isClipped = _framedMask && _framedMask.isActiveAndEnabled;
            Rect clipRect = isClipped ? _framedMask.canvasRect : default;
            if (_isClipApplied && isClipped == _wasClipped && clipRect == _appliedClipRect)
            {
                return;
            }

            _isClipApplied = true;
            _wasClipped = isClipped;
            _appliedClipRect = clipRect;
            foreach (MaskableGraphic frameGraphic in _frameGraphics)
            {
                frameGraphic.SetClipRect(clipRect, isClipped);
            }
        }

        #endregion
    }
}