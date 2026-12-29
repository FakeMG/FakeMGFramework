using System;
using System.Collections.Generic;

namespace FakeMG.SaveLoad
{
    public interface ISaveDataStore
    {
        bool FileExists(string saveFilePath);
        bool DirectoryExists(string saveDirectoryPath);
        bool KeyExists(string key, string saveFilePath);

        /// <summary>
        /// Returns null when the file does not exist or has no metadata, and throws when it is cut short or cannot be decoded.
        /// Reads only the start and the end of the file, because metadata comes first, so its cost does not grow with the file.
        /// </summary>
        SaveMetadata LoadMetadata(string saveFilePath);

        object LoadState(string key, string saveFilePath);

        /// <summary>
        /// Loads only the members that <typeparamref name="T"/> declares, whatever type the state was saved as. The rest is
        /// skipped without being decoded, so this suits a few small members of a large state. Any thread may call it, and
        /// the file stays open only while its bytes are copied.
        /// </summary>
        T LoadPartialState<T>(string key, string saveFilePath) where T : class;

        string[] GetFiles(string saveDirectoryPath);
        string[] GetDirectories(string saveDirectoryPath);
        void CopyFile(string sourceFilePath, string destinationFilePath);

        void DeleteFile(string saveFilePath);
        void DeleteDirectory(string saveDirectoryPath);
        void DeleteKey(string key, string saveFilePath);
        void SaveMetadata(string saveFilePath, SaveMetadata metadata);
        void SaveState(string key, object state, string saveFilePath);
        void WriteSaveFile(
            string saveFilePath,
            SaveMetadata metadata,
            IReadOnlyDictionary<string, object> capturedStates);

        /// <summary>
        /// Encodes the states now, so that they may change again as soon as this returns. The result writes them to the
        /// path it is given, and any thread may run it.
        /// </summary>
        Action<string> PrepareSaveFile(SaveMetadata metadata, IReadOnlyDictionary<string, object> capturedStates);
    }
}
