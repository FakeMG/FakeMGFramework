using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using Alchemy.Serialization;
using UnityEngine;

namespace FakeMG.Framework.Database
{
    [AlchemySerialize]
    public abstract partial class DatabaseSO<T> : ScriptableObject where T : IdentitySO
    {
        [AlchemySerializeField, NonSerialized, ReadOnly] protected Dictionary<string, T> _items = new();

        public T GetAssetByID(string id)
        {
            _items.TryGetValue(id, out T reference);
            return reference;
        }

        public IReadOnlyList<T> GetAllAssets()
        {
            return new List<T>(_items.Values);
        }

#if UNITY_EDITOR
        [Button]
        private void RebuildDatabase()
        {
            Editor.DatabaseRebuilderUtility.BuildDatabase(this, _items);
        }
#endif
    }
}
