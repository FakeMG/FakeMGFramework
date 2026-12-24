using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace FakeMG.Framework.UI.ButtonSelection
{
    /// <summary>
    /// Knows which UI element the player is on: the one last under the pointer while they use a mouse, or the
    /// EventSystem's selection while they navigate with a keyboard or gamepad, or have not hovered anything on the open
    /// screen yet. Moves the selection onto the focused element when a key is pressed, so keys act on what the player sees
    /// and navigation continues from it.
    /// </summary>
    /// <remarks>
    /// The EventSystem keeps its selection while a mouse player hovers something else, so focus visuals follow this instead.
    /// Add one to every EventSystem.
    /// </remarks>
    // Runs after SelectionRecovery (order 100), so the input that restores a lost selection already counts as navigation.
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(EventSystem), typeof(InputSystemUIInputModule))]
    public sealed class UIFocusTracker : MonoBehaviour
    {
        [SerializeField] private EventSystem _eventSystem;
        [SerializeField] private InputSystemUIInputModule _inputModule;

        private static readonly ExecuteEvents.EventFunction<IUIFocusHandler> NOTIFY_GAINED = (handler, _) => handler.OnFocusGained();
        private static readonly ExecuteEvents.EventFunction<IUIFocusHandler> NOTIFY_LOST = (handler, _) => handler.OnFocusLost();

        private IDisposable _buttonPressListener;
        private Vector2 _lastPointerPositionPixels;
        private bool _isNavigating;
        private GameObject _selectionWhenFocused;

        /// <remarks>
        /// Stays on the last element after the pointer moves onto nothing. Falls back to the selection, e.g. a screen's default
        /// button, before the first one, and once that one is hidden or the selection has moved on without it, e.g. into a popup
        /// that opened over it. Null when nothing is selected either.
        /// </remarks>
        public GameObject FocusedObject { get; private set; }

        #region Unity Lifecycle

        private void Reset()
        {
            _eventSystem = GetComponent<EventSystem>();
            _inputModule = GetComponent<InputSystemUIInputModule>();
        }

        private void OnEnable()
        {
            _lastPointerPositionPixels = ReadPointerPositionPixels();
            _buttonPressListener = InputSystem.onAnyButtonPress.Call(HandleButtonPress);
            _inputModule.move.action.performed += SelectFocusedObjectWhenMoved;
        }

        private void OnDisable()
        {
            _buttonPressListener.Dispose();
            _inputModule.move.action.performed -= SelectFocusedObjectWhenMoved;
            Focus(null);
        }

        private void Update()
        {
            FollowLastUsedInput();
            Focus(FindFocusedObject());
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Drops the focus if it is on this element or inside it. Call it before the element shows something else, e.g. a list
        /// row reused for another item, so keys never act on an item the player was not on.
        /// </summary>
        public void ReleaseFocusWithin(Transform element)
        {
            if (FocusedObject && FocusedObject.transform.IsChildOf(element))
            {
                Focus(null);
            }
        }

        #endregion

        #region Private Methods

        /// <remarks>Raised before any action sees the press, so even the first key already acts on the new selection.</remarks>
        private void HandleButtonPress(InputControl control)
        {
            if (control.device is Pointer)
            {
                return;
            }

            SelectFocusedObject();
            if (control.device is Gamepad)
            {
                _isNavigating = true;
            }
        }

        /// <remarks>A stick is no button, so its first move is caught here, still before the input module acts on it.</remarks>
        private void SelectFocusedObjectWhenMoved(InputAction.CallbackContext context) => SelectFocusedObject();

        private void SelectFocusedObject()
        {
            if (_isNavigating || !CanKeysChangeSelection())
            {
                return;
            }

            if (SelectionUtility.IsValidTarget(FocusedObject) && IsNavigable(FocusedObject))
            {
                _eventSystem.SetSelectedGameObject(FocusedObject);
            }
        }

        /// <remarks>Keys mean something else while a text field is typed in, or while UI input is off, e.g. to rebind a key.</remarks>
        private bool CanKeysChangeSelection()
        {
            GameObject selected = GetVisibleSelection();
            bool isTyping = selected && selected.TryGetComponent(out TMP_InputField inputField) && inputField.isFocused;
            return !isTyping && _inputModule.move.action.enabled;
        }

        private static bool IsNavigable(GameObject element)
        {
            return element.TryGetComponent(out Selectable selectable) && selectable.navigation.mode != Navigation.Mode.None;
        }

        private void FollowLastUsedInput()
        {
            Vector2 pointerPositionPixels = ReadPointerPositionPixels();
            bool hasPointerMoved = pointerPositionPixels != _lastPointerPositionPixels;
            _lastPointerPositionPixels = pointerPositionPixels;

            if (WasNavigatedThisFrame())
            {
                _isNavigating = true;
            }
            else if (hasPointerMoved || (Pointer.current != null && Pointer.current.press.wasPressedThisFrame))
            {
                _isNavigating = false;
            }
        }

        /// <remarks>
        /// Navigation keys often do other things while no menu is open, e.g. move the camera, so they count only when there
        /// is a selection to navigate from.
        /// </remarks>
        private bool WasNavigatedThisFrame()
        {
            GameObject selected = GetVisibleSelection();
            return selected
                && IsNavigable(selected)
                && (WasPerformedThisFrame(_inputModule.move) || WasPerformedThisFrame(_inputModule.submit));
        }

        private static bool WasPerformedThisFrame(InputActionReference actionReference)
        {
            return actionReference && actionReference.action != null && actionReference.action.WasPerformedThisFrame();
        }

        private GameObject FindFocusedObject()
        {
            GameObject selected = GetVisibleSelection();
            if (_isNavigating)
            {
                return selected;
            }

            // A drag that began on an element belongs to it, e.g. a slider whose handle the pointer has slipped off.
            bool isDragging = Pointer.current != null && Pointer.current.press.isPressed && !Pointer.current.press.wasPressedThisFrame;
            if (isDragging && SelectionUtility.IsAlive(FocusedObject))
            {
                return FocusedObject;
            }

            GameObject pointedObject = FindPointedObject();
            if (pointedObject)
            {
                return pointedObject;
            }

            if (selected && selected.TryGetComponent(out KeepsFocusWhileSelected _))
            {
                return selected;
            }

            return SelectionUtility.IsAlive(FocusedObject) && !HasSelectionMovedOn(selected) ? FocusedObject : selected;
        }

        /// <summary>
        /// True once something other than the focused element was selected, e.g. by a popup opening over it. A key press would
        /// otherwise select the element behind the popup.
        /// </summary>
        private bool HasSelectionMovedOn(GameObject selected)
        {
            return selected && selected != _selectionWhenFocused && selected != FocusedObject;
        }

        /// <remarks>A touch never hovers. Scrollbars are part of their list rather than something to be on.</remarks>
        private GameObject FindPointedObject()
        {
            if (Pointer.current is null or Touchscreen)
            {
                return null;
            }

            GameObject hitObject = _inputModule.GetLastRaycastResult(Pointer.current.deviceId).gameObject;
            Selectable selectable = hitObject ? hitObject.GetComponentInParent<Selectable>() : null;
            return selectable && selectable is not Scrollbar && SelectionUtility.IsValidTarget(selectable.gameObject)
                ? selectable.gameObject
                : null;
        }

        private GameObject GetVisibleSelection()
        {
            GameObject selected = _eventSystem.currentSelectedGameObject;
            return SelectionUtility.IsAlive(selected) ? selected : null;
        }

        private static Vector2 ReadPointerPositionPixels()
        {
            return Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
        }

        private void Focus(GameObject focusedObject)
        {
            if (focusedObject == FocusedObject)
            {
                return;
            }

            GameObject previousObject = FocusedObject;
            FocusedObject = focusedObject;
            _selectionWhenFocused = _eventSystem.currentSelectedGameObject;
            if (previousObject)
            {
                ExecuteEvents.Execute(previousObject, null, NOTIFY_LOST);
            }

            if (focusedObject)
            {
                ExecuteEvents.Execute(focusedObject, null, NOTIFY_GAINED);
            }
        }

        #endregion
    }
}
