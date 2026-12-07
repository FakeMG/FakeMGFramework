using System;
using UnityEngine.UIElements;

namespace FakeMG.Framework
{
    /// <summary>
    /// Draws an object or Addressables reference field as a square thumbnail, like Odin's PreviewField: click it to
    /// pick an asset or drop one onto it. Unlike Alchemy's Preview, there is no separate object field, and ShowIf and
    /// HideIf hide the thumbnail with the field.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PreviewFieldAttribute : Attribute
    {
        public PreviewFieldAttribute(float sizePixels, Align alignment = Align.FlexEnd)
        {
            SizePixels = sizePixels;
            Alignment = alignment;
        }

        public float SizePixels { get; }
        public Align Alignment { get; }
    }
}
