using System;
using UnityEngine;

namespace FakeMG.Framework.UI
{
    /// <summary>Designer-authored cell layout for a <see cref="VirtualGridList{TView}"/>.</summary>
    [Serializable]
    public sealed class VirtualGridSettings
    {
        [Tooltip("Cells in each row.")]
        [SerializeField, Min(1)] private int _columnCount = 5;

        [Tooltip("Size every cell is laid out at.")]
        [SerializeField] private Vector2 _cellSizePixels = new(100f, 100f);

        [Tooltip("Gap between neighbouring cells: x between columns, y between rows.")]
        [SerializeField] private Vector2 _spacingPixels = new(10f, 10f);

        [Space]
        [Tooltip("Room before the first column (x) and above the first row (y). Leave enough for the focused cell's scale-up and focus plate, or they are clipped.")]
        [SerializeField] private Vector2 _leadingPaddingPixels = new(10f, 10f);

        [Tooltip("Room below the last row.")]
        [SerializeField, Min(0f)] private float _bottomPaddingPixels = 10f;

        public Vector2 CellSizePixels => _cellSizePixels;

        #region Public Methods

        public VirtualGridLayout CreateLayout()
        {
            return new VirtualGridLayout(_columnCount, _cellSizePixels, _spacingPixels, _leadingPaddingPixels, _bottomPaddingPixels);
        }

        #endregion
    }
}
