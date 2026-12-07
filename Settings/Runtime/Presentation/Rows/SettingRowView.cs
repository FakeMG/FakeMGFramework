using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.UI;

namespace FakeMG.Settings
{
    public sealed class SettingRowView : MonoBehaviour, ISettingRow
    {
        [SerializeField, Required] private SettingUIBinder _binder;
        [SerializeField, Required] private SettingRowHighlight _highlight;
        [SerializeField, Required] private Selectable[] _selectables;

        public string Title => _binder.SettingSO.Label;
        public string Description => _binder.SettingSO.Description;
        public IReadOnlyList<Selectable> Selectables => _selectables;

        #region Public Methods

        public void ShowFocused()
        {
            _highlight.ShowFocused();
        }

        public void ShowUnfocused()
        {
            _highlight.ShowUnfocused();
        }

        #endregion
    }
}
