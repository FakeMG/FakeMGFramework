#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace FakeMG.Outline.Tests
{
    public sealed class RenderingLayerSelectionOutlineLifecycleTests
    {
        private const string PREFAB_GUID = "9a6acdf3cb2efbb4682df85875fa79bf";
        private const uint SELECTION_MASK = 2u;
        private const uint ORIGINAL_RENDERING_MASK = 1u;

        private readonly List<GameObject> _instances = new();
        private IObjectResolver _container;
        private GameObject _prefab;

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(PREFAB_GUID));
            Assert.That(_prefab, Is.Not.Null);
            _container = new ContainerBuilder().Build();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject instance in _instances)
            {
                if (instance != null)
                {
                    Object.DestroyImmediate(instance);
                }
            }

            _instances.Clear();
            _container.Dispose();
        }

        [Test]
        public void MovingSelection_ReportsCurrentWorldBounds()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            Assert.That(controller.TryGetWorldBounds(out Bounds originalBoundsMeters), Is.True);
            Vector3 offsetMeters = new(10f, 3f, -2f);

            controller.transform.position += offsetMeters;
            bool hasBounds = controller.TryGetWorldBounds(out Bounds movedBoundsMeters);

            Assert.That(hasBounds, Is.True);
            Assert.That(movedBoundsMeters.center, Is.EqualTo(originalBoundsMeters.center + offsetMeters));
            Assert.That(movedBoundsMeters.size, Is.EqualTo(originalBoundsMeters.size));
        }

        [Test]
        public void Selection_RegistersTheMaskAndPreservesOtherRenderingLayers()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();

            controller.SetSelected(true);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
            Assert.That(controller.GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK | SELECTION_MASK));
        }

        [Test]
        public void DeselectingOneController_PreservesTheOtherSelection()
        {
            RenderingLayerSelectionOutline first = InstantiateController();
            RenderingLayerSelectionOutline second = InstantiateController();
            first.SetSelected(true);
            second.SetSelected(true);

            first.SetSelected(false);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
            Assert.That(first.GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK));
            Assert.That(second.GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK | SELECTION_MASK));
        }

        [Test]
        public void RepeatedSelection_DoesNotDuplicateRegistration()
        {
            int initialSelectionCount = RenderingLayerOutlineSelectionRegistry.Shared.ActiveSelectionCount;
            RenderingLayerSelectionOutline controller = InstantiateController();

            controller.SetSelected(true);
            controller.SetSelected(true);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.ActiveSelectionCount, Is.EqualTo(initialSelectionCount + 1));
            controller.SetSelected(false);
            controller.SetSelected(false);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.ActiveSelectionCount, Is.EqualTo(initialSelectionCount));
        }

        [Test]
        public void DisableAndReuse_RestoreThenRegisterTheSelection()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);

            controller.transform.parent.gameObject.SetActive(false);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.False);
            Assert.That(controller.GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK));
            controller.transform.parent.gameObject.SetActive(true);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.False);
            controller.SetSelected(true);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
        }

        [Test]
        public void DestroyingASelectedController_UnregistersItsSelection()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);

            Object.DestroyImmediate(controller.transform.parent.gameObject);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.False);
        }

        [Test]
        public void DestroyAfterDisable_DoesNotRemoveAnotherOwnersSelection()
        {
            RenderingLayerSelectionOutline first = InstantiateController();
            RenderingLayerSelectionOutline second = InstantiateController();
            first.SetSelected(true);
            second.SetSelected(true);

            first.transform.parent.gameObject.SetActive(false);
            Object.DestroyImmediate(first.transform.parent.gameObject);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
            second.SetSelected(false);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.False);
        }

        [Test]
        public void SelectingWhileDisabled_RegistersOnlyAfterEnable()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.transform.parent.gameObject.SetActive(false);

            controller.SetSelected(true);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.False);
            controller.transform.parent.gameObject.SetActive(true);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
        }

        [Test]
        public void ReassertingSelectionAfterRegistryReset_RestoresOneRegistration()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);
            RenderingLayerOutlineSelectionRegistry.Shared.ClearSelections();

            controller.SetSelected(true);
            controller.SetSelected(true);

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.ActiveSelectionCount, Is.EqualTo(1));
        }

        [Test]
        public void RefreshRenderers_RendererAddedLater_GetsTheSelectedOutline()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);
            Renderer addedRenderer = AddChildRenderer(controller, Vector3.zero);

            controller.RefreshRenderers();

            Assert.That(addedRenderer.renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK | SELECTION_MASK));
        }

        [Test]
        public void RefreshRenderers_RendererMovedAway_GetsItsOriginalLayersBack()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);
            Renderer addedRenderer = AddChildRenderer(controller, Vector3.zero);
            controller.RefreshRenderers();

            addedRenderer.transform.SetParent(null);
            controller.RefreshRenderers();
            controller.SetSelected(false);
            controller.SetSelected(true);

            Assert.That(addedRenderer.renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK));
        }

        [Test]
        public void RefreshRenderers_RendererAddedLater_GrowsTheWorldBounds()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            Assert.That(controller.TryGetWorldBounds(out Bounds originalBoundsMeters), Is.True);
            Vector3 farAwayMeters = originalBoundsMeters.center + new Vector3(20f, 0f, 0f);
            AddChildRenderer(controller, farAwayMeters);

            controller.RefreshRenderers();

            Assert.That(controller.TryGetWorldBounds(out Bounds refreshedBoundsMeters), Is.True);
            Assert.That(refreshedBoundsMeters.Contains(farAwayMeters), Is.True);
        }

        [Test]
        public void RefreshRenderers_RendererDestroyed_KeepsTheRestSelected()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            controller.SetSelected(true);
            Renderer addedRenderer = AddChildRenderer(controller, Vector3.zero);
            controller.RefreshRenderers();

            Object.DestroyImmediate(addedRenderer.gameObject);
            controller.RefreshRenderers();

            Assert.That(RenderingLayerOutlineSelectionRegistry.Shared.HasSelection(SELECTION_MASK), Is.True);
            Assert.That(controller.GetComponent<Renderer>().renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK | SELECTION_MASK));
        }

        [Test]
        public void RefreshRenderers_RendererAddedWhileNotSelected_IsOutlinedOnceSelected()
        {
            RenderingLayerSelectionOutline controller = InstantiateController();
            Renderer addedRenderer = AddChildRenderer(controller, Vector3.zero);

            controller.RefreshRenderers();
            uint unselectedMask = addedRenderer.renderingLayerMask;
            controller.SetSelected(true);

            Assert.That(unselectedMask, Is.EqualTo(ORIGINAL_RENDERING_MASK));
            Assert.That(addedRenderer.renderingLayerMask, Is.EqualTo(ORIGINAL_RENDERING_MASK | SELECTION_MASK));
        }

        #endregion

        #region Private Methods

        private Renderer AddChildRenderer(RenderingLayerSelectionOutline controller, Vector3 positionMeters)
        {
            GameObject child = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _instances.Add(child);
            child.transform.SetParent(controller.transform, false);
            child.transform.position = positionMeters;
            Renderer childRenderer = child.GetComponent<Renderer>();
            childRenderer.renderingLayerMask = ORIGINAL_RENDERING_MASK;
            return childRenderer;
        }

        private RenderingLayerSelectionOutline InstantiateController()
        {
            GameObject instance = _container.Instantiate(_prefab);
            _instances.Add(instance);
            return instance.GetComponentInChildren<RenderingLayerSelectionOutline>();
        }

        #endregion
    }
}
#endif
