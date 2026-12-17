using UnityEditor;
using UnityEngine.UIElements;

namespace FakeMG.Localization.Editor
{
    /// <summary>Draws every <see cref="LocalizedText"/> field as a <see cref="LocalizedTextElement"/>.</summary>
    /// <remarks>
    /// UI Toolkit only, because inspectors that support both pick IMGUI when a drawer offers it, which would hide the editable
    /// text. An IMGUI-only custom editor shows nothing for this field.
    /// </remarks>
    [CustomPropertyDrawer(typeof(LocalizedText))]
    internal sealed class LocalizedTextDrawer : PropertyDrawer
    {
        #region Unity Lifecycle

        public override VisualElement CreatePropertyGUI(SerializedProperty property) => new LocalizedTextElement(property, preferredLabel);

        #endregion
    }
}
