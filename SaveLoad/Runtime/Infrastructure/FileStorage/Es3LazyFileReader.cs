using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using ES3Internal;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Opens a save file so that ES3 decrypts and decompresses only as far as it reads. This suits an entry near the start,
    /// such as the metadata, of a file that is mostly large states.
    /// </summary>
    internal static class Es3LazyFileReader
    {
        private static readonly byte[] _emptyJsonObject = Encoding.UTF8.GetBytes("{}");

        #region Public Methods

        public static ES3Reader Open(ES3Settings settings)
        {
            Stream stream = new FileStream(settings.path, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                if (settings.encryptionType == ES3.EncryptionType.AES)
                {
                    stream = LazyDecryptionStream.Open(stream, settings.encryptionPassword);
                }

                if (settings.compressionType == ES3.CompressionType.Gzip)
                {
                    stream = new GZipStream(stream, CompressionMode.Decompress);
                }

                var text = new StreamReader(stream);
                SkipOpeningBrace(text);
                return CreateReader(text, settings);
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }

        #endregion

        #region Private Methods

        // ES3 only opens streams of its own, so this swaps the text under a reader that is already past its opening brace.
        private static ES3Reader CreateReader(StreamReader text, ES3Settings settings)
        {
            var textSettings = (ES3Settings)settings.Clone();
            textSettings.encryptionType = ES3.EncryptionType.None;
            textSettings.compressionType = ES3.CompressionType.None;
            var reader = (ES3JSONReader)ES3Reader.Create(_emptyJsonObject, textSettings);
            reader.baseReader.Dispose();
            reader.baseReader = text;
            return reader;
        }

        private static void SkipOpeningBrace(StreamReader text)
        {
            int character;
            do
            {
                character = text.Read();
            }
            while (character >= 0 && char.IsWhiteSpace((char)character));

            if (character != '{')
            {
                throw new FormatException("The save file does not contain JSON, or it is protected differently.");
            }
        }

        #endregion
    }
}
