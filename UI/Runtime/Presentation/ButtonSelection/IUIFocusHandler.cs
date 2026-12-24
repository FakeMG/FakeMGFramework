using UnityEngine.EventSystems;

namespace FakeMG.Framework.UI.ButtonSelection
{
    /// <summary>Told by <see cref="UIFocusTracker"/> when the player moves onto or off this object.</summary>
    public interface IUIFocusHandler : IEventSystemHandler
    {
        void OnFocusGained();
        void OnFocusLost();
    }
}
