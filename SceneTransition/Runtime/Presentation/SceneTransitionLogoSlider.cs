using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.UI;

namespace FakeMG.SceneTransition
{
    public class SceneTransitionLogoSlider : MonoBehaviour, ISceneTransition
    {
        [Header("References")]
        [SerializeField] private CanvasGroup _transitionCanvasGroup;
        [SerializeField] private RectTransform _logoRectTransform;
        [SerializeField] private RectTransform _loadingSliderRectTransform;
        [SerializeField] private Slider _loadingProgressSlider;

        [Header("Show Animation")]
        [SerializeField] private float _fadeInDurationSeconds = 0.25f;
        [SerializeField] private float _moveDurationSeconds = 0.4f;
        [SerializeField] private Vector2 _logoHiddenOffsetPixels = new(0f, 220f);
        [SerializeField] private Vector2 _loadingSliderHiddenOffsetPixels = new(0f, -220f);
        [SerializeField] private Ease _fadeInEase = Ease.OutQuad;
        [SerializeField] private Ease _moveEase = Ease.OutBack;

        [Header("Loading Progress")]
        [Tooltip("How long the slider takes to catch up with newly reported progress, so it glides instead of jumping.")]
        [SerializeField] private float _progressCatchUpDurationSeconds = 0.25f;
        [SerializeField] private Ease _progressCatchUpEase = Ease.OutQuad;

        [Header("Hide Animation")]
        [SerializeField] private float _fadeOutDurationSeconds = 0.2f;
        [SerializeField] private Ease _fadeOutEase = Ease.InQuad;

        private Vector2 _logoShownAnchoredPositionPixels;
        private Vector2 _loadingSliderShownAnchoredPositionPixels;
        private float _reportedProgress01;
        private bool _isTransitionRunning;
        private bool _isShuttingDown;

        #region Unity Lifecycle

        private void Awake()
        {
            CacheShownLayout();
            ApplyHiddenLayout();
            _loadingProgressSlider.normalizedValue = 0f;
            _transitionCanvasGroup.alpha = 0f;
            _transitionCanvasGroup.gameObject.SetActive(false);
        }

        private void OnApplicationQuit() => StopTransition();

        private void OnDestroy() => StopTransition();

#if UNITY_EDITOR
        [Button]
        private void Show()
        {
            ShowAsync().Forget();
        }

        [Button]
        private void Hide()
        {
            HideAsync().Forget();
        }
#endif

        #endregion

        #region Public Methods

        public UniTask PlayTransitionAsync(Action process)
        {
            return PlayTransitionAsync(() =>
            {
                process?.Invoke();
                return UniTask.CompletedTask;
            });
        }

        public UniTask PlayTransitionAsync(Func<UniTask> processTask)
        {
            return PlayTransitionAsync(_ => processTask?.Invoke() ?? UniTask.CompletedTask);
        }

        public async UniTask PlayTransitionAsync(Func<IProgress<float>, UniTask> processTask)
        {
            if (_isShuttingDown) return;

            if (_isTransitionRunning)
            {
                Debug.LogWarning($"{nameof(SceneTransitionLogoSlider)} ignored a transition request because another transition is already running.", this);
                return;
            }

            _isTransitionRunning = true;
            bool hasShownTransition = false;

            try
            {
                await ShowAsync();
                if (_isShuttingDown) return;

                hasShownTransition = true;

                if (processTask != null)
                {
                    await processTask(Progress.Create<float>(ShowProgress));
                }

                if (_isShuttingDown) return;

                await CompleteProgressAsync();
            }
            finally
            {
                try
                {
                    if (hasShownTransition && !_isShuttingDown)
                    {
                        await HideAsync();
                    }
                }
                finally
                {
                    _isTransitionRunning = false;
                }
            }
        }

        #endregion

        #region Private Methods

        private async UniTask ShowAsync()
        {
            KillActiveTweens();
            ApplyHiddenLayout();

            _transitionCanvasGroup.gameObject.SetActive(true);
            _transitionCanvasGroup.alpha = 0f;
            _loadingProgressSlider.normalizedValue = 0f;
            _reportedProgress01 = 0f;

            Tween fadeTween = _transitionCanvasGroup.DOFade(1f, _fadeInDurationSeconds).SetUpdate(true).SetEase(_fadeInEase);

            Tween logoMoveTween = _logoRectTransform
                .DOAnchorPos(_logoShownAnchoredPositionPixels, _moveDurationSeconds)
                .SetUpdate(true)
                .SetEase(_moveEase);

            Tween sliderMoveTween = _loadingSliderRectTransform
                .DOAnchorPos(_loadingSliderShownAnchoredPositionPixels, _moveDurationSeconds)
                .SetUpdate(true)
                .SetEase(_moveEase);

            await UniTask.WhenAll(
                fadeTween.ToUniTask(),
                logoMoveTween.ToUniTask(),
                sliderMoveTween.ToUniTask());
        }

        /// <remarks>Lower values are ignored, so a loading bar never runs backwards.</remarks>
        private void ShowProgress(float progress01)
        {
            if (_isShuttingDown || progress01 <= _reportedProgress01) return;

            _reportedProgress01 = Mathf.Min(progress01, 1f);
            GlideToReportedProgress();
        }

        private async UniTask CompleteProgressAsync()
        {
            _reportedProgress01 = 1f;
            await GlideToReportedProgress().ToUniTask();
        }

        private Tween GlideToReportedProgress()
        {
            _loadingProgressSlider.DOKill();
            float sliderValue = Mathf.Lerp(_loadingProgressSlider.minValue, _loadingProgressSlider.maxValue, _reportedProgress01);
            return _loadingProgressSlider.DOValue(sliderValue, _progressCatchUpDurationSeconds).SetUpdate(true).SetEase(_progressCatchUpEase);
        }

        private async UniTask HideAsync()
        {
            KillActiveTweens();

            await _transitionCanvasGroup.DOFade(0f, _fadeOutDurationSeconds).SetUpdate(true).SetEase(_fadeOutEase).ToUniTask();
            if (_isShuttingDown) return;

            ApplyHiddenLayout();
            _loadingProgressSlider.normalizedValue = 0f;
            _transitionCanvasGroup.gameObject.SetActive(false);
        }

        private void CacheShownLayout()
        {
            _logoShownAnchoredPositionPixels = _logoRectTransform.anchoredPosition;
            _loadingSliderShownAnchoredPositionPixels = _loadingSliderRectTransform.anchoredPosition;
        }

        private void ApplyHiddenLayout()
        {
            _logoRectTransform.anchoredPosition = _logoShownAnchoredPositionPixels + _logoHiddenOffsetPixels;
            _loadingSliderRectTransform.anchoredPosition = _loadingSliderShownAnchoredPositionPixels + _loadingSliderHiddenOffsetPixels;
        }

        private void StopTransition()
        {
            if (_isShuttingDown) return;

            // Killing a tween can resume its awaiting transition synchronously.
            _isShuttingDown = true;
            KillActiveTweens();
        }

        private void KillActiveTweens()
        {
            _transitionCanvasGroup.DOKill();
            _logoRectTransform.DOKill();
            _loadingSliderRectTransform.DOKill();
            _loadingProgressSlider.DOKill();
        }

        #endregion
    }
}
