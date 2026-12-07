using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FakeMG.Framework
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.ROOT + "/IdentitySO")]
    public class IdentitySO : ScriptableObject
    {
        [Title("Identity Info")]
        [Required]
        [Delayed]
        [SerializeField] private string _id;
        [SerializeField] private string _itemName;
        [SerializeField, TextArea(3, 5)] protected string _description;
        [PreviewField(75, UnityEngine.UIElements.Align.FlexStart)]
        [SerializeField] private AssetReferenceSprite _iconSpriteAsset;

        public string Id => _id;
        public virtual string ItemName => _itemName;
        public virtual string Description => _description;
        public virtual AssetReferenceSprite IconSpriteAsset => _iconSpriteAsset;

#if UNITY_EDITOR
        public void ConfigureIdentityForEditor(string id, string itemName, AssetReferenceSprite iconSpriteAsset)
        {
            _id = id;
            _itemName = itemName;
            _iconSpriteAsset = iconSpriteAsset;
        }

        [Button]
        private void SetIDFromName()
        {
            _id = _itemName.Replace(" ", "_").ToLowerInvariant();
        }

        [Button]
        private void SetFileNameFromName()
        {
            if (string.IsNullOrEmpty(_itemName))
            {
                Debug.LogWarning("Item name is empty, cannot set file name.");
                return;
            }

            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(assetPath)) return;
            string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (fileName != _itemName)
            {
                UnityEditor.AssetDatabase.RenameAsset(assetPath, _itemName);
                UnityEditor.AssetDatabase.SaveAssets();
                UnityEditor.AssetDatabase.Refresh();
            }
        }

        [Button]
        private void SetIDFromFileName()
        {
            if (string.IsNullOrEmpty(name)) return;
            _id = name.Replace(" ", "_").ToLowerInvariant();
        }

        [Button]
        private void SetNameFromFileName()
        {
            if (string.IsNullOrEmpty(name)) return;
            _itemName = name.Replace("_", " ");
        }
#endif
    }
}
