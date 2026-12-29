using System;
using System.Collections.Generic;
using System.IO;
using ES3Internal;
using ES3Types;
using UnityEngine.Scripting;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Holds a complete save file as JSON text, with a placeholder for each large array that is still to be written.
    /// </summary>
    /// <remarks>
    /// Encoding needs the thread that owns the states. Writing the result uses neither ES3's type cache, which is not
    /// safe to share between threads, nor any object that gameplay can change, so any thread may do it.
    /// </remarks>
    internal sealed class Es3SaveText
    {
        [ThreadStatic] private static Es3SaveText _current;

        private readonly List<Action<SaveJsonWriter>> _deferredWrites = new();
        // Unique per file, so no saved text can look like a placeholder.
        private readonly string _placeholderPrefix = $"deferred-{Guid.NewGuid():N}-";
        private byte[] _encodedText;

        static Es3SaveText()
        {
            // Constructing an ES3 type registers it. ES3 finds types itself only in the assemblies that its settings list.
            _ = new SaveFileContentType();
        }

        /// <summary>The save file being encoded on this thread, or null.</summary>
        public static Es3SaveText Current => _current;

        private Es3SaveText()
        {
        }

        #region Public Methods

        public static Es3SaveText Encode(SaveMetadata metadata, IReadOnlyDictionary<string, object> capturedStates, ES3Settings settings)
        {
            var textSettings = (ES3Settings)settings.Clone();
            textSettings.encryptionType = ES3.EncryptionType.None;
            textSettings.compressionType = ES3.CompressionType.None;
            var saveText = new Es3SaveText();
            _current = saveText;
            try
            {
                saveText._encodedText = ES3.Serialize(new SaveFileContent(metadata, capturedStates), textSettings);
            }
            finally
            {
                _current = null;
            }

            return saveText;
        }

        /// <summary>Returns the placeholder to write now, in place of what <paramref name="write"/> writes later.</summary>
        public string Defer(Action<SaveJsonWriter> write)
        {
            _deferredWrites.Add(write);
            return GetPlaceholder(_deferredWrites.Count - 1);
        }

        public void WriteTo(Stream destination)
        {
            var writer = new SaveJsonWriter(destination);
            int position = 0;
            for (int writeIndex = 0; writeIndex < _deferredWrites.Count; writeIndex++)
            {
                byte[] placeholder = System.Text.Encoding.UTF8.GetBytes($"\"{GetPlaceholder(writeIndex)}\"");
                int offset = _encodedText.AsSpan(position).IndexOf(placeholder);
                if (offset < 0)
                {
                    throw new InvalidDataException("The encoded save lost the place of a large array.");
                }

                writer.WriteEncoded(_encodedText, position, offset);
                _deferredWrites[writeIndex](writer);
                position += offset + placeholder.Length;
            }

            writer.WriteEncoded(_encodedText, position, _encodedText.Length - position);
        }

        #endregion

        #region Private Methods

        private string GetPlaceholder(int writeIndex) => _placeholderPrefix + writeIndex;

        #endregion

        private sealed class SaveFileContent
        {
            public SaveMetadata Metadata { get; }
            public IReadOnlyDictionary<string, object> CapturedStates { get; }

            public SaveFileContent(SaveMetadata metadata, IReadOnlyDictionary<string, object> capturedStates)
            {
                Metadata = metadata;
                CapturedStates = capturedStates;
            }
        }

        /// <summary>Writes the entries of a save file, each with the runtime type header that ES3 needs to load it.</summary>
        [Preserve]
        private sealed class SaveFileContentType : ES3Type
        {
            // Public because ES3's scan constructs every type it finds, and one that it cannot construct aborts the scan.
            [Preserve]
            public SaveFileContentType() : base(typeof(SaveFileContent))
            {
            }

            public override void Write(object obj, ES3Writer writer)
            {
                var content = (SaveFileContent)obj;
                writer.Write<SaveMetadata>(SaveFileCatalog.METADATA_KEY, content.Metadata);
                foreach (KeyValuePair<string, object> capturedState in content.CapturedStates)
                {
                    writer.Write<object>(capturedState.Key, capturedState.Value);
                }
            }

            public override object Read<T>(ES3Reader reader)
            {
                throw new NotSupportedException("Save files are read one entry at a time.");
            }
        }
    }
}
