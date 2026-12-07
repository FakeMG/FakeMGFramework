using FakeMG.Framework;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.Settings.Display
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.SETTINGS_DISPLAY + "/Display Settings Config SO")]
    public sealed class DisplaySettingsConfigSO : ScriptableObject
    {
        [Header("Screen")]
        [SerializeField, Required] private WindowModeOptionSettingSO _windowModeSettingSO;
        [SerializeField, Required] private ResolutionOptionSettingSO _resolutionSettingSO;

        [Space]
        [Header("Frame Pacing")]
        [SerializeField, Required] private BoolSettingSO _vSyncSettingSO;
        [Tooltip("Only takes effect while VSync is off.")]
        [SerializeField, Required] private FrameRateOptionSettingSO _frameRateSettingSO;

        public WindowModeOptionSettingSO WindowModeSettingSO => _windowModeSettingSO;
        public ResolutionOptionSettingSO ResolutionSettingSO => _resolutionSettingSO;
        public BoolSettingSO VSyncSettingSO => _vSyncSettingSO;
        public FrameRateOptionSettingSO FrameRateSettingSO => _frameRateSettingSO;
    }
}
