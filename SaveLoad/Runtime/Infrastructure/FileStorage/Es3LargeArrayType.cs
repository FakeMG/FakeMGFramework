using ES3Types;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Makes ES3 write an array type through hand-written code, which is much faster than reflection, and lets
    /// <see cref="ISaveDataStore.PrepareSaveFile"/> leave that work to a worker thread. The saved JSON has the same content.
    /// </summary>
    /// <remarks>
    /// Nothing may change an array of this type, or its items, once a save has captured it. Mark each subclass with
    /// <c>[Preserve]</c> and give it a public parameterless constructor so that ES3 finds it.
    /// </remarks>
    public abstract class Es3LargeArrayType<TItem> : ES3ArrayType
    {
        protected Es3LargeArrayType() : base(typeof(TItem[]))
        {
        }

        #region Public Methods

        public sealed override void Write(object obj, ES3Writer writer, ES3.ReferenceMode memberReferenceMode)
        {
            var items = (TItem[])obj;
            Es3SaveText saveText = Es3SaveText.Current;
            if (saveText == null)
            {
                base.Write(obj, writer, memberReferenceMode);
                return;
            }

            if (items.Length > 0)
            {
                writer.Write(saveText.Defer(jsonWriter => WriteItems(items, jsonWriter)), memberReferenceMode);
            }
        }

        #endregion

        #region Protected Methods

        /// <summary>Writes every saved field under its own name. Runs on any thread.</summary>
        protected abstract void WriteMembers(in TItem item, SaveJsonWriter writer);

        #endregion

        #region Private Methods

        private void WriteItems(TItem[] items, SaveJsonWriter writer)
        {
            for (int itemIndex = 0; itemIndex < items.Length; itemIndex++)
            {
                if (itemIndex > 0)
                {
                    writer.WriteCharacter(',');
                }

                if (items[itemIndex] == null)
                {
                    writer.WriteNull();
                    continue;
                }

                writer.StartObject();
                WriteMembers(in items[itemIndex], writer);
                writer.EndObject();
            }
        }

        #endregion
    }
}
