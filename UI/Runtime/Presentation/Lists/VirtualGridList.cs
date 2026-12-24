using System;
using System.Collections.Generic;
using FakeMG.Framework.UI.ButtonSelection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeMG.Framework.UI
{
    /// <summary>
    /// A vertically scrolling grid that creates only enough views to cover its viewport plus one row on each side, and
    /// rebinds them to other items as the list scrolls.
    /// </summary>
    /// <remarks>
    /// Item <c>i</c> always lives in view <c>i % viewCount</c>, so a view keeps its item for as long as that item stays near
    /// the viewport; a scroll rebinds only the views whose items left. Every view is active and bound to a real item, and
    /// the RectMask2D on the viewport culls the ones outside it.
    /// The scroll rect's content must be anchored to the top of its viewport with its pivot on its top edge; this class
    /// sizes its height and places every view, so it must not carry a layout group or content size fitter.
    /// </remarks>
    public sealed class VirtualGridList<TView> : IDisposable where TView : Component
    {
        private readonly ScrollRect _scrollRect;
        private readonly VirtualGridLayout _layout;
        private readonly Vector2 _cellSizePixels;
        private readonly Func<TView> _createView;
        private readonly Action<TView, int> _bindView;
        private readonly ReusableViewList<TView> _views;
        private readonly List<int> _boundItemIndices = new();

        private int _itemCount;
        private float _boundViewportHeightPixels;

        public int ItemCount => _itemCount;

        /// <summary>Every view created so far, e.g. to unsubscribe from them on teardown.</summary>
        public IReadOnlyList<TView> CreatedViews => _views.CreatedViews;

        private RectTransform Content => _scrollRect.content;

        #region Public Methods

        /// <param name="createView">Creates a view under the scroll rect's content, e.g. to subscribe to its events once.</param>
        /// <param name="bindView">Shows the item at the index in the view. Called again whenever the view is reused.</param>
        public VirtualGridList(ScrollRect scrollRect, VirtualGridSettings settings, Func<TView> createView, Action<TView, int> bindView)
        {
            _scrollRect = scrollRect;
            _layout = settings.CreateLayout();
            _cellSizePixels = settings.CellSizePixels;
            _createView = createView;
            _bindView = bindView;
            _views = new ReusableViewList<TView>(CreateCellView);
            _scrollRect.onValueChanged.AddListener(RebindViewsLeftBehindByScroll);
        }

        /// <summary>Lays out this many items and rebinds every view, e.g. after the items changed.</summary>
        public void ShowItems(int itemCount)
        {
            _itemCount = Mathf.Max(0, itemCount);
            Content.sizeDelta = new Vector2(Content.sizeDelta.x, _layout.GetContentHeightPixels(_itemCount));
            BindViewsNearViewport(true);
        }

        /// <summary>
        /// Rebinds the views when the viewport has changed height since they were bound. Call it every frame from the owner's
        /// LateUpdate: ScrollRect does not report a resize made by layout, such as the first layout after the list is shown.
        /// </summary>
        public void RebindIfViewportResized()
        {
            if (!Mathf.Approximately(_scrollRect.viewport.rect.height, _boundViewportHeightPixels))
            {
                BindViewsNearViewport(false);
            }
        }

        /// <summary>Binds every view again to the item it already shows, e.g. after that item's state changed.</summary>
        public void RebindShownViews()
        {
            BindViewsNearViewport(true);
        }

        public void ScrollToTop()
        {
            _scrollRect.StopMovement();
            Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, 0f);
            BindViewsNearViewport(false);
        }

        public bool TryGetView(int itemIndex, out TView view)
        {
            int slotIndex = _views.ShownCount > 0 ? itemIndex % _views.ShownCount : -1;
            if (itemIndex < 0 || slotIndex < 0 || _boundItemIndices[slotIndex] != itemIndex)
            {
                view = null;
                return false;
            }

            view = _views[slotIndex];
            return true;
        }

        public bool TryGetItemIndex(TView view, out int itemIndex)
        {
            for (int slotIndex = 0; slotIndex < _views.ShownCount; slotIndex++)
            {
                if (_views[slotIndex] == view)
                {
                    itemIndex = _boundItemIndices[slotIndex];
                    return true;
                }
            }

            itemIndex = -1;
            return false;
        }

        public void Dispose()
        {
            _scrollRect.onValueChanged.RemoveListener(RebindViewsLeftBehindByScroll);
        }

        #endregion

        #region Private Methods

        private TView CreateCellView()
        {
            TView view = _createView();
            var viewRectTransform = (RectTransform)view.transform;
            viewRectTransform.anchorMin = new Vector2(0f, 1f);
            viewRectTransform.anchorMax = new Vector2(0f, 1f);
            viewRectTransform.sizeDelta = _cellSizePixels;
            return view;
        }

        private void RebindViewsLeftBehindByScroll(Vector2 normalizedPosition)
        {
            BindViewsNearViewport(false);
        }

        private void BindViewsNearViewport(bool isRebindForced)
        {
            float viewportHeightPixels = _scrollRect.viewport.rect.height;
            _boundViewportHeightPixels = viewportHeightPixels;
            int viewCount = _layout.GetRequiredCardCount(_itemCount, viewportHeightPixels);
            if (viewCount != _views.ShownCount)
            {
                ResizeViewPool(viewCount);
                isRebindForced = true;
            }

            if (viewCount == 0)
            {
                return;
            }

            VirtualGridRange visibleRange = _layout.GetVisibleRange(_itemCount, Content.anchoredPosition.y, viewportHeightPixels);
            int firstBoundIndex = Mathf.Clamp(visibleRange.FirstIndex, 0, _itemCount - viewCount);
            for (int itemIndex = firstBoundIndex; itemIndex < firstBoundIndex + viewCount; itemIndex++)
            {
                int slotIndex = itemIndex % viewCount;
                if (!isRebindForced && _boundItemIndices[slotIndex] == itemIndex)
                {
                    continue;
                }

                BindSlot(slotIndex, itemIndex);
            }
        }

        // Slots keep their items where they can, so a view that still holds the same item keeps its selection.
        private void ResizeViewPool(int viewCount)
        {
            _views.Show(viewCount);
            if (_boundItemIndices.Count > viewCount)
            {
                _boundItemIndices.RemoveRange(viewCount, _boundItemIndices.Count - viewCount);
            }

            while (_boundItemIndices.Count < viewCount)
            {
                _boundItemIndices.Add(-1);
            }
        }

        private void BindSlot(int slotIndex, int itemIndex)
        {
            TView view = _views[slotIndex];
            bool isMovingToAnotherItem = _boundItemIndices[slotIndex] != itemIndex;
            if (isMovingToAnotherItem)
            {
                ReleaseSelectionAndFocusOf(view);
            }

            _boundItemIndices[slotIndex] = itemIndex;
            var viewRectTransform = (RectTransform)view.transform;
            Vector2 cellTopLeftPixels = _layout.GetItemPositionPixels(itemIndex);
            viewRectTransform.anchoredPosition = cellTopLeftPixels + new Vector2(
                _cellSizePixels.x * viewRectTransform.pivot.x,
                -_cellSizePixels.y * (1f - viewRectTransform.pivot.y));
            _bindView(view, itemIndex);
        }

        // A selected or last hovered view that scrolled far away would otherwise stay so while showing another item, and
        // confirming it would act on an item the player never picked.
        private static void ReleaseSelectionAndFocusOf(TView view)
        {
            EventSystem eventSystem = EventSystem.current;
            if (!eventSystem)
            {
                return;
            }

            if (eventSystem.TryGetComponent(out UIFocusTracker focusTracker))
            {
                focusTracker.ReleaseFocusWithin(view.transform);
            }

            if (eventSystem.currentSelectedGameObject &&
                eventSystem.currentSelectedGameObject.transform.IsChildOf(view.transform))
            {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        #endregion
    }
}
