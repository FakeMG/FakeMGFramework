using System.Collections.Generic;
using FakeMG.ActionMapManagement;
using FakeMG.Framework;
using FakeMG.InputHints;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FakeMG.KeyBinding
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.KEY_BINDING + "/Key Binding Config SO")]
    public sealed class KeyBindingConfigSO : ScriptableObject
    {
        [Header("Actions")]
        [Tooltip("The project-wide actions that overrides are applied to.")]
        [SerializeField, Required] private InputActionAsset _inputActions;
        [SerializeField, Required] private KeyBindingCatalogSO _keyBindingCatalogSO;
        [Tooltip("Maps that are never live together may share keys; every other pair of maps may not.")]
        [SerializeField, Required] private ActionMapConflictsPairsSO _actionMapConflictsPairsSO;

        [Space]
        [Header("Devices")]
        [Tooltip("The first family is listed while the input hints draw a glyph set no family claims.")]
        [SerializeField, Required] private List<BindingDeviceFamilySO> _bindingDeviceFamilySOs = new();

        [Space]
        [Header("Persistence")]
        [SerializeField, Required] private KeyBindingOverridesSettingSO _keyBindingOverridesSettingSO;

        public InputActionAsset InputActions => _inputActions;
        public KeyBindingCatalogSO KeyBindingCatalogSO => _keyBindingCatalogSO;
        public ActionMapConflictsPairsSO ActionMapConflictsPairsSO => _actionMapConflictsPairsSO;
        public IReadOnlyList<BindingDeviceFamilySO> BindingDeviceFamilySOs => _bindingDeviceFamilySOs;
        public KeyBindingOverridesSettingSO KeyBindingOverridesSettingSO => _keyBindingOverridesSettingSO;

        #region Public Methods

        public BindingDeviceFamilySO FindDeviceFamilyDrawnWith(InputGlyphSetSO glyphSetSO)
        {
            foreach (BindingDeviceFamilySO deviceFamilySO in _bindingDeviceFamilySOs)
            {
                if (deviceFamilySO.IsDrawnWith(glyphSetSO))
                {
                    return deviceFamilySO;
                }
            }

            return _bindingDeviceFamilySOs[0];
        }

        #endregion
    }
}
