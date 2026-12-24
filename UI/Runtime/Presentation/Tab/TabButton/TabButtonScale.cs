using UnityEngine;

namespace FakeMG.Framework.UI.Tab.TabButton
{
    /// <summary>Keeps the tab button of the shown page enlarged.</summary>
    /// <remarks>
    /// Goes through the button's <see cref="ButtonScaler"/>, which also scales it for hovering and pressing: with two owners
    /// of one scale, the pointer leaving the shown page's tab would shrink it back.
    /// </remarks>
    public class TabButtonScale : TabButtonBase
    {
        [SerializeField] private ButtonScaler _buttonScaler;

        #region Unity Lifecycle

        protected override void Reset()
        {
            base.Reset();
            _buttonScaler = GetComponent<ButtonScaler>();
        }

        #endregion

        #region Public Methods

        public override void AnimateSelection()
        {
            _buttonScaler.SetKeptEnlarged(true);
        }

        public override void AnimateDeselection()
        {
            _buttonScaler.SetKeptEnlarged(false);
        }

        public override void InstantlySelect()
        {
            _buttonScaler.SetKeptEnlarged(true);
            _buttonScaler.SnapToCurrentScale();
        }

        public override void InstantlyDeselect()
        {
            _buttonScaler.SetKeptEnlarged(false);
            _buttonScaler.SnapToCurrentScale();
        }

        #endregion
    }
}
