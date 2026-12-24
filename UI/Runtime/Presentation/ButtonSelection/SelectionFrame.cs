using UnityEngine;
using UnityEngine.EventSystems;

namespace FakeMG.Framework.UI.ButtonSelection
{
    /// <summary>Frames the element the player is on: hovered with a mouse, or reached with a keyboard or gamepad.</summary>
    /// <remarks>Frames every selection while the EventSystem has no <see cref="UIFocusTracker"/> to tell the two apart.</remarks>
    public class SelectionFrame : ElementFrame
    {
        [Tooltip("Optional. Only elements under this transform are framed, so a frame placed behind one panel stays hidden while " +
                 "another panel's frame shows the element. Leave empty to frame every element.")]
        [SerializeField] private Transform _selectionScope;

        #region Protected Methods

        protected override GameObject FindFramedObject()
        {
            EventSystem eventSystem = EventSystem.current;
            if (!eventSystem)
            {
                return null;
            }

            GameObject focusedObject = eventSystem.TryGetComponent(out UIFocusTracker focusTracker)
                ? focusTracker.FocusedObject
                : eventSystem.currentSelectedGameObject;
            return focusedObject && IsInSelectionScope(focusedObject.transform) ? focusedObject : null;
        }

        #endregion

        #region Private Methods

        private bool IsInSelectionScope(Transform element) => !_selectionScope || element.IsChildOf(_selectionScope);

        #endregion
    }
}
