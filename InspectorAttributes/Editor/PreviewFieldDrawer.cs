using System;
using System.Reflection;
using Alchemy.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace FakeMG.Framework.Editor
{
    [CustomAttributeDrawer(typeof(PreviewFieldAttribute))]
    public sealed class PreviewFieldDrawer : AlchemyAttributeDrawer
    {
        // Unity keeps [Header]/[Space] decorators of a PropertyField in a container with this USS class; they stay visible.
        private const string DECORATOR_CONTAINER_CLASS = "unity-decorator-drawers-container";

        private PropertyField _propertyField;
        private ThumbnailField _thumbnailField;
        private IMGUIContainer _thumbnailInput;
        private Type _assetType;

        #region Public Methods

        public override void OnCreateElement()
        {
            if (SerializedProperty == null || !ReferencesAnAsset(SerializedProperty))
            {
                Debug.LogError($"[PreviewField] on {SerializedProperty?.propertyPath} needs an object or AssetReference field.");
                return;
            }

            _assetType = FindAssetType(SerializedProperty, (FieldInfo)MemberInfo);
            _thumbnailInput = new IMGUIContainer(DrawThumbnail);
            _thumbnailInput.style.flexGrow = 1f;
            _thumbnailInput.style.height = ((PreviewFieldAttribute)Attribute).SizePixels;
            _thumbnailField = new ThumbnailField(SerializedProperty.displayName, _thumbnailInput)
            {
                tooltip = MemberInfo.GetCustomAttribute<TooltipAttribute>()?.tooltip,
            };

            _propertyField = TargetElement as PropertyField ?? TargetElement.Q<PropertyField>();
            // Unity pulls PropertyFields that host an IMGUI drawer (such as AssetReference's) left by a negative margin,
            // because IMGUI indents itself. The thumbnail field is UI Toolkit, so it needs the normal zero margin.
            _propertyField.style.marginLeft = 0f;
            // A PropertyField rebuilds its default field each time it is bound, so the swap is redone after every rebuild.
            _propertyField.RegisterCallback<GeometryChangedEvent>(ReplaceDefaultFieldAfterRebuild);
            ReplaceDefaultField();
        }

        #endregion

        #region Private Methods

        private static bool ReferencesAnAsset(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.ObjectReference || property.boxedValue is AssetReference;
        }

        private static Type FindAssetType(SerializedProperty property, FieldInfo field)
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference)
            {
                return field.FieldType;
            }

            for (Type referenceType = field.FieldType; referenceType != null; referenceType = referenceType.BaseType)
            {
                if (referenceType.IsGenericType && referenceType.GetGenericTypeDefinition() == typeof(AssetReferenceT<>))
                {
                    return referenceType.GetGenericArguments()[0];
                }
            }

            return typeof(Object);
        }

        private void ReplaceDefaultFieldAfterRebuild(GeometryChangedEvent geometryChangedEvent)
        {
            ReplaceDefaultField();
        }

        private void ReplaceDefaultField()
        {
            foreach (VisualElement child in _propertyField.Children())
            {
                if (child != _thumbnailField && !child.ClassListContains(DECORATOR_CONTAINER_CLASS))
                {
                    child.style.display = DisplayStyle.None;
                }
            }

            if (_thumbnailField.parent != _propertyField)
            {
                _propertyField.Add(_thumbnailField);
            }
        }

        private void DrawThumbnail()
        {
            SerializedProperty.serializedObject.UpdateIfRequiredOrScript();
            var previewAttribute = (PreviewFieldAttribute)Attribute;
            Rect thumbnailRect = AlignThumbnail(_thumbnailInput.contentRect, previewAttribute.SizePixels, previewAttribute.Alignment);

            EditorGUI.BeginChangeCheck();
            Object pickedAsset = EditorGUI.ObjectField(thumbnailRect, FindAssignedAsset(), _assetType, false);
            if (EditorGUI.EndChangeCheck())
            {
                AssignAsset(pickedAsset);
            }
        }

        private static Rect AlignThumbnail(Rect inputRect, float sizePixels, Align alignment)
        {
            float x = alignment switch
            {
                Align.FlexEnd => inputRect.xMax - sizePixels,
                Align.Center => inputRect.center.x - sizePixels / 2f,
                _ => inputRect.x,
            };
            return new Rect(x, inputRect.y, sizePixels, sizePixels);
        }

        private Object FindAssignedAsset()
        {
            return SerializedProperty.propertyType == SerializedPropertyType.ObjectReference
                ? SerializedProperty.objectReferenceValue
                : ((AssetReference)SerializedProperty.boxedValue).editorAsset;
        }

        private void AssignAsset(Object asset)
        {
            if (SerializedProperty.propertyType == SerializedPropertyType.ObjectReference)
            {
                SerializedProperty.objectReferenceValue = asset;
            }
            else
            {
                AssignAssetReference(asset);
            }

            SerializedProperty.serializedObject.ApplyModifiedProperties();
        }

        private void AssignAssetReference(Object asset)
        {
            var assetReference = (AssetReference)SerializedProperty.boxedValue;
            if (!assetReference.SetEditorAsset(asset))
            {
                return;
            }

            SerializedProperty.boxedValue = assetReference;
            MakeAddressable(assetReference.AssetGUID);
        }

        // Mirrors Addressables' own AssetReference field: a referenced asset must be addressable to load at runtime.
        private static void MakeAddressable(string assetGuid)
        {
            if (string.IsNullOrEmpty(assetGuid))
            {
                return;
            }

            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            // Implicit entries cover assets inside an addressable folder; those are addressable already.
            if (settings.FindAssetEntry(assetGuid, true) != null)
            {
                return;
            }

            settings.CreateOrMoveEntry(assetGuid, settings.DefaultGroup);
        }

        #endregion

        // Being a BaseField gives the thumbnail the same aligned label as every other Inspector field.
        private sealed class ThumbnailField : BaseField<Object>
        {
            public ThumbnailField(string label, VisualElement thumbnailInput) : base(label, thumbnailInput)
            {
                AddToClassList(alignedFieldUssClassName);
            }
        }
    }
}
