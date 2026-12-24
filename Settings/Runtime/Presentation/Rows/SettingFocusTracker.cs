using System;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FakeMG.Settings
{
    /// <summary>Highlights the row the player last pointed at or selected, and shows its details.</summary>
    /// <remarks>
    /// Hovering only shows a row's details, it never selects: leaving the row returns to the selected one. Polls the
    /// selection, as uGUI raises no event when it changes. Pointer moves over any row reach this panel, as it is their ancestor.
    /// </remarks>
    public sealed class SettingFocusTracker : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
    {
        [SerializeField, Required] private SettingDetailsView _details;
        [Tooltip("Knows which row each selectable of the shown page belongs to.")]
        [SerializeField, Required] private SettingsTabNavigation _navigation;

        private GameObject _selectedObject;
        private ISettingRow _focusedRow;

        /// <summary>The hovered selectable of a row, or else the selected object.</summary>
        public GameObject FocusedObject { get; private set; }

        public event Action<GameObject> OnFocusedObjectChanged;

        #region Unity Lifecycle

        private void OnDisable()
        {
            _selectedObject = null;
            FocusedObject = null;
            FocusRow(null);
        }

        private void Update()
        {
            FocusNewSelection();
        }

        #endregion

        #region Public Methods

        public void OnPointerMove(PointerEventData eventData)
        {
            GameObject hoveredObject = FindRowSelectableAt(eventData.pointerCurrentRaycast.gameObject);
            FocusAndNotify(hoveredObject ? hoveredObject : _selectedObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            FocusAndNotify(_selectedObject);
        }

        #endregion

        #region Private Methods

        private void FocusNewSelection()
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            bool isHiddenSelection = selected && !selected.activeInHierarchy;
            if (selected == _selectedObject || isHiddenSelection)
            {
                return;
            }

            _selectedObject = selected;
            FocusAndNotify(selected);
        }

        /// <returns>Null when the pointer is not over a selectable of a row on the shown page.</returns>
        private GameObject FindRowSelectableAt(GameObject hoveredObject)
        {
            Selectable selectable = hoveredObject ? hoveredObject.GetComponentInParent<Selectable>() : null;
            return selectable && _navigation.FindRowOf(selectable.gameObject) != null ? selectable.gameObject : null;
        }

        private void FocusAndNotify(GameObject focusedObject)
        {
            if (focusedObject == FocusedObject)
            {
                return;
            }

            FocusedObject = focusedObject;
            FocusRow(_navigation.FindRowOf(focusedObject));
            OnFocusedObjectChanged?.Invoke(focusedObject);
        }

        private void FocusRow(ISettingRow row)
        {
            if (row == _focusedRow)
            {
                return;
            }

            _focusedRow?.ShowUnfocused();
            _focusedRow = row;
            _focusedRow?.ShowFocused();
            _details.Show(_focusedRow);
        }

        #endregion
    }
}
