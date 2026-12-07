using FakeMG.Framework;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FakeMG.ActionMapManagement
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.ACTION_MAP_MANAGEMENT + "/ActionMapSO")]
    public class ActionMapSO : ScriptableObject
    {
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField]
        [ValidateInput(nameof(IsActionMapNameValid),
            "The action map must exist in the Input Actions asset, and this asset must be named '<action map name>" + SUFFIX + "'.")]
        private string _actionMapName;

        public string ActionMapName => _actionMapName;

        private const string SUFFIX = " Action Map";

        private bool IsActionMapNameValid(string value)
        {
            return MatchesNamingPattern(value) && ActionMapExists(value);
        }

        private bool ActionMapExists(string value)
        {
            if (string.IsNullOrEmpty(value) || !_inputActions)
                return true;

            return _inputActions.FindActionMap(value) != null;
        }

        private bool MatchesNamingPattern(string value)
        {
            if (string.IsNullOrEmpty(value))
                return true;

            return name == value + SUFFIX;
        }

#if UNITY_EDITOR
        [Button]
        private void SetMapNameFromAssetName()
        {
            if (string.IsNullOrEmpty(name))
                return;

            if (name.EndsWith(SUFFIX))
            {
                _actionMapName = name.Substring(0, name.Length - SUFFIX.Length);
            }
            else
            {
                _actionMapName = name;
            }
        }

        [Button]
        private void SetAssetNameFromMapName()
        {
            if (string.IsNullOrEmpty(_actionMapName)) return;

            string newAssetName = _actionMapName + SUFFIX;
            if (name == newAssetName) return;

            UnityEditor.AssetDatabase.RenameAsset(UnityEditor.AssetDatabase.GetAssetPath(this), newAssetName);
        }
#endif
    }
}