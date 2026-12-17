using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace FakeMG.Framework
{
    [CreateAssetMenu(menuName = FakeMGEditorMenus.ROOT + "/IdentitySO")]
    public class IdentitySO : ScriptableObject
    {
        /// <summary>The serialized id field's name, for editor tools that set it through SerializedProperty.</summary>
        public const string ID_FIELD = nameof(_id);

        public const string ICON_FIELD = nameof(_iconSpriteAsset);

        [Header("Identity")]
        [Tooltip("Stable id used by save data and catalog lookups, and to build this asset's keys in the Identity table. " +
                 "Changing it orphans its saved references and its text.")]
        [Required]
        [Delayed]
        [SerializeField] private string _id;
        [PreviewField(75, UnityEngine.UIElements.Align.FlexStart)]
        [SerializeField] private AssetReferenceSprite _iconSpriteAsset;

        public string Id => _id;

        /// <summary>The name in the selected language, from the <see cref="IdentityText"/> table.</summary>
        public virtual string DisplayName => IdentityText.ResolveDisplayName(_id);

        /// <summary>The description in the selected language, from the <see cref="IdentityText"/> table.</summary>
        public virtual string Description => IdentityText.ResolveDescription(_id);

        public virtual AssetReferenceSprite IconSpriteAsset => _iconSpriteAsset;

        /// <summary>
        /// Whether this asset's text is stored under its own id. False for types that show another asset's text, which the
        /// inspector then shows read-only and validation does not expect rows for.
        /// </summary>
        public virtual bool HasOwnDisplayText => true;

        #region Public Methods

#if UNITY_EDITOR
        public void ConfigureIdentityForEditor(string id, AssetReferenceSprite iconSpriteAsset)
        {
            _id = id;
            _iconSpriteAsset = iconSpriteAsset;
        }
#endif

        #endregion

        #region Private Methods

#if UNITY_EDITOR
        [Button]
        private void SetIDFromFileName()
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            _id = name.Replace(" ", "_").ToLowerInvariant();
        }
#endif

        #endregion
    }
}
