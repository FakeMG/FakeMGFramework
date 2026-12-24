using FakeMG.Settings;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.KeyBinding
{
    /// <summary>Pictures the key of the hovered or selected binding slot.</summary>
    /// <remarks>
    /// Follows the list's <see cref="KeyBindingListView.OnBindingsDisplayed"/> rather than the service's events: a device
    /// switch hands the slot views other slots, and only the list knows when that is done, so listening to the service or
    /// the glyph tracker directly could picture the previous device's key.
    /// </remarks>
    public sealed class BindingDiagramSubscriber : MonoBehaviour
    {
        [SerializeField, Required] private SettingFocusTracker _focusTracker;
        [SerializeField, Required] private KeyBindingListView _list;
        [SerializeField, Required] private BindingDiagramView _diagram;

        #region Unity Lifecycle

        private void OnEnable()
        {
            _focusTracker.OnFocusedObjectChanged += ShowBindingOfFocusedObject;
            _list.OnBindingsDisplayed += ShowBindingOfFocusedSlot;
            ShowBindingOfFocusedSlot();
        }

        private void OnDisable()
        {
            _focusTracker.OnFocusedObjectChanged -= ShowBindingOfFocusedObject;
            _list.OnBindingsDisplayed -= ShowBindingOfFocusedSlot;
        }

        #endregion

        #region Private Methods

        private void ShowBindingOfFocusedSlot()
        {
            ShowBindingOfFocusedObject(_focusTracker.FocusedObject);
        }

        private void ShowBindingOfFocusedObject(GameObject focusedObject)
        {
            KeyBindingSlot slot = focusedObject && focusedObject.TryGetComponent(out KeyBindingSlotView slotView) ? slotView.Slot : null;
            _diagram.Show(slot == null || slot.IsUnbound ? null : slot.ControlPath);
        }

        #endregion
    }
}
