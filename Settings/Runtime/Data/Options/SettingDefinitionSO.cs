using UnityEngine;

namespace FakeMG.Settings
{
    public abstract class SettingDefinitionSO : ScriptableObject
    {
        [Tooltip("Stable id the stored value is saved under, and the prefix of this setting's keys in the Settings table.")]
        [SerializeField] private string _settingId;
        [Tooltip("Source-language name of the setting. The Settings table translates it; see SettingText.")]
        [SerializeField] private string _label;
        [Tooltip("Shown to the player next to the setting, to explain what it changes. The Settings table translates it.")]
        [SerializeField, TextArea] private string _description;

        public string SettingId => _settingId;

        /// <summary>The name in the selected language, or the source label when the Settings table has no translation.</summary>
        public string Label => SettingText.ResolveLabel(_settingId, _label);

        /// <summary>The description in the selected language, or the source description when the table has none.</summary>
        public string Description => SettingText.ResolveDescription(_settingId, _description);
    }
}
