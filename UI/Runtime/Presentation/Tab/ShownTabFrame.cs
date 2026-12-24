using FakeMG.Framework.UI.ButtonSelection;
using UnityEngine;

namespace FakeMG.Framework.UI.Tab
{
    /// <summary>Frames the tab button of the page being shown, whatever the player is on.</summary>
    public sealed class ShownTabFrame : ElementFrame
    {
        [SerializeField] private TabSystem _tabs;

        #region Protected Methods

        protected override GameObject FindFramedObject()
        {
            return _tabs.IsValidTabIndex(_tabs.CurrentTabIndex) ? _tabs.GetTabButton(_tabs.CurrentTabIndex).gameObject : null;
        }

        #endregion
    }
}
