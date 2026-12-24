using UnityEngine;

namespace FakeMG.Framework.UI.ButtonSelection
{
    /// <summary>
    /// Marks an element whose selection matters to a mouse player too, e.g. a text field being typed in, or a list row that
    /// key commands act on. <see cref="UIFocusTracker"/> keeps it focused while the pointer is over nothing else.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KeepsFocusWhileSelected : MonoBehaviour
    {
    }
}
