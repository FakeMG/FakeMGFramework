using System.Collections.Generic;
using FakeMG.Framework.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FakeMG.UI.Tests.EditMode
{
    public sealed class VirtualGridListTests
    {
        private const int ITEM_COUNT = 100;
        private const float CELL_SIZE_PIXELS = 50f;
        private const float VIEWPORT_HEIGHT_PIXELS = 200f;

        // Two columns of 50 px rows in a 200 px viewport: four visible rows, one overscan row each side, one spare.
        private const int EXPECTED_VIEW_COUNT = (4 + 3) * 2;

        private const string SETTINGS_JSON = "{\"_columnCount\":2,\"_cellSizePixels\":{\"x\":50,\"y\":50}," +
            "\"_spacingPixels\":{\"x\":0,\"y\":0},\"_leadingPaddingPixels\":{\"x\":0,\"y\":0},\"_bottomPaddingPixels\":0}";

        private readonly List<GameObject> _createdObjects = new();
        private readonly List<int> _boundItemIndices = new();
        private ScrollRect _scrollRect;
        private VirtualGridList<RectTransform> _grid;

        [SetUp]
        public void SetUp()
        {
            _scrollRect = CreateScrollRect();
            var settings = new VirtualGridSettings();
            JsonUtility.FromJsonOverwrite(SETTINGS_JSON, settings);
            _grid = new VirtualGridList<RectTransform>(_scrollRect, settings, CreateView, RecordBinding);
            _grid.ShowItems(ITEM_COUNT);
            _boundItemIndices.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            _grid.Dispose();
            foreach (GameObject createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void ShowingManyItems_CreatesOnlyEnoughViewsToCoverTheViewport()
        {
            Assert.That(_grid.CreatedViews.Count, Is.EqualTo(EXPECTED_VIEW_COUNT));
            Assert.That(_grid.TryGetView(EXPECTED_VIEW_COUNT, out _), Is.False);
            Assert.That(_scrollRect.content.rect.height, Is.EqualTo(ITEM_COUNT / 2 * CELL_SIZE_PIXELS));
        }

        [Test]
        public void ScrollingTwoRows_RebindsOnlyTheViewsWhoseItemsLeft()
        {
            ScrollTo(2 * CELL_SIZE_PIXELS);

            Assert.That(_boundItemIndices, Is.EquivalentTo(new[] { EXPECTED_VIEW_COUNT, EXPECTED_VIEW_COUNT + 1 }));
        }

        [Test]
        public void Scrolling_KeepsEachRemainingItemInTheSameView()
        {
            _grid.TryGetView(5, out RectTransform viewBeforeScroll);

            ScrollTo(2 * CELL_SIZE_PIXELS);

            Assert.That(_grid.TryGetView(5, out RectTransform viewAfterScroll), Is.True);
            Assert.That(viewAfterScroll, Is.SameAs(viewBeforeScroll));
        }

        [Test]
        public void ViewportGrowingAfterTheFirstLayout_CreatesViewsForTheNewRowsOnTheNextResizeCheck()
        {
            _scrollRect.viewport.sizeDelta = new Vector2(100f, 2f * VIEWPORT_HEIGHT_PIXELS);

            _grid.RebindIfViewportResized();

            Assert.That(_grid.CreatedViews.Count, Is.EqualTo((8 + 3) * 2));
            Assert.That(_grid.TryGetView(20, out _), Is.True);
        }

        [Test]
        public void TryGetItemIndex_ReportsTheItemAViewShows()
        {
            _grid.TryGetView(7, out RectTransform view);

            Assert.That(_grid.TryGetItemIndex(view, out int itemIndex), Is.True);
            Assert.That(itemIndex, Is.EqualTo(7));
        }

        // ScrollRect raises its value-changed event from LateUpdate, which edit mode never runs.
        private void ScrollTo(float scrollOffsetPixels)
        {
            RectTransform content = _scrollRect.content;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, scrollOffsetPixels);
            _scrollRect.onValueChanged.Invoke(_scrollRect.normalizedPosition);
        }

        private ScrollRect CreateScrollRect()
        {
            var root = Track(new GameObject("Scroll View", typeof(RectTransform), typeof(ScrollRect)));
            ((RectTransform)root.transform).sizeDelta = new Vector2(100f, VIEWPORT_HEIGHT_PIXELS);

            var viewport = (RectTransform)Track(new GameObject("Viewport", typeof(RectTransform))).transform;
            viewport.SetParent(root.transform, false);
            viewport.sizeDelta = new Vector2(100f, VIEWPORT_HEIGHT_PIXELS);

            var content = (RectTransform)Track(new GameObject("Content", typeof(RectTransform))).transform;
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);

            var scrollRect = root.GetComponent<ScrollRect>();
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.horizontal = false;
            return scrollRect;
        }

        private RectTransform CreateView()
        {
            var view = (RectTransform)Track(new GameObject("View", typeof(RectTransform))).transform;
            view.SetParent(_scrollRect.content, false);
            return view;
        }

        private void RecordBinding(RectTransform view, int itemIndex)
        {
            _boundItemIndices.Add(itemIndex);
        }

        private GameObject Track(GameObject createdObject)
        {
            _createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
