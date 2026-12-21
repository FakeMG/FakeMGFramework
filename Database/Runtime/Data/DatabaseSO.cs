using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;

namespace FakeMG.Framework.Database
{
    public abstract class DatabaseSO<T> : ScriptableObject where T : IdentitySO
    {
        [SerializeField, ReadOnly] protected Dictionary<string, T> _items = new();

        #region Public Methods

        public T GetAssetByID(string id)
        {
            _items.TryGetValue(id, out T reference);
            return reference;
        }

        public IReadOnlyList<T> GetAllAssets()
        {
            return new List<T>(_items.Values);
        }

        #endregion

#if UNITY_EDITOR
        #region Private Methods

        [Button]
        private void RebuildDatabase()
        {
            Editor.DatabaseRebuilderUtility.BuildDatabase(this, _items);
        }

        #endregion
#endif
    }
}
