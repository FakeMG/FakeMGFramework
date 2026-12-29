using System;
using System.Collections.Generic;

namespace FakeMG.SaveLoad
{
    /// <remarks>
    /// Members that decode or encode whole states need the main thread, because ES3 shares its type cache between calls
    /// without a lock. Any thread may call the rest: <see cref="LoadMetadata"/>, <see cref="LoadPartialState{T}"/> and the
    /// members that handle whole files and directories.
    /// </remarks>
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
        /// skipped without being decoded, so this suits a few small members of a large state. The file stays open only
        /// while its bytes are copied.
        /// </summary>
        /// <remarks>
        /// Fills public fields that are strings, booleans, numbers, enums, <see cref="DateTime"/>, or arrays and objects of
        /// these.
        /// </remarks>
        T LoadPartialState<T>(string key, string saveFilePath) where T : class;

        /// <summary>Returns file names without their directory, and none when the directory does not exist.</summary>
        string[] GetFiles(string saveDirectoryPath);

        /// <summary>Returns directory names without their parent, and none when the parent does not exist.</summary>
        string[] GetDirectories(string saveDirectoryPath);

        /// <summary>Replaces the destination. Does nothing when the source does not exist.</summary>
        void CopyFile(string sourceFilePath, string destinationFilePath);

        /// <summary>Replaces the destination. Does nothing when the source does not exist.</summary>
        void MoveFile(string sourceFilePath, string destinationFilePath);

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
