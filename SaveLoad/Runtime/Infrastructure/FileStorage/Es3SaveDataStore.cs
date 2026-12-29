using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;

namespace FakeMG.SaveLoad
{
    /// <remarks>
    /// ES3 is not safe to share between threads, not even for unrelated files. Everything that uses it gets its settings
    /// from <see cref="CreateSettings"/>, which rejects other threads than the main one.
    /// </remarks>
    public sealed class Es3SaveDataStore : ISaveDataStore
    {
        private readonly SaveFileProtectionSettings _protectionSettings;
        private readonly string _storageRootPath;

        public Es3SaveDataStore(SaveFileProtectionSettings protectionSettings, string storageRootPath)
        {
            _protectionSettings = protectionSettings ?? throw new ArgumentNullException(nameof(protectionSettings));
            _storageRootPath = storageRootPath ?? throw new ArgumentNullException(nameof(storageRootPath));
        }

        #region Public Methods

        public bool FileExists(string saveFilePath)
        {
            return File.Exists(ResolvePath(saveFilePath));
        }

        public bool DirectoryExists(string saveDirectoryPath)
        {
            return string.IsNullOrEmpty(saveDirectoryPath) || Directory.Exists(ResolvePath(saveDirectoryPath));
        }

        public bool KeyExists(string key, string saveFilePath)
        {
            return ES3.KeyExists(key, CreateSettings(saveFilePath));
        }

        public SaveMetadata LoadMetadata(string saveFilePath)
        {
            if (!FileExists(saveFilePath))
            {
                return null;
            }

            var file = new FileStream(ResolvePath(saveFilePath), FileMode.Open, FileAccess.Read, FileShare.Read);
            return TryLoadEntry(file, SaveFileCatalog.METADATA_KEY, out SaveMetadata metadata) ? metadata : null;
        }

        public object LoadState(string key, string saveFilePath)
        {
            return ES3.Load(key, CreateSettings(saveFilePath));
        }

        public T LoadPartialState<T>(string key, string saveFilePath) where T : class
        {
            // Decoding from the file itself would keep it open, and whoever lists the saves meanwhile could miss this one.
            var fileCopy = new MemoryStream(File.ReadAllBytes(ResolvePath(saveFilePath)));
            return TryLoadEntry(fileCopy, key, out T partialState)
                ? partialState
                : throw new KeyNotFoundException($"The save file '{saveFilePath}' has no entry '{key}'.");
        }

        public string[] GetFiles(string saveDirectoryPath)
        {
            return ListNames(saveDirectoryPath, Directory.GetFiles);
        }

        public string[] GetDirectories(string saveDirectoryPath)
        {
            return ListNames(saveDirectoryPath, Directory.GetDirectories);
        }

        public void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            if (!FileExists(sourceFilePath))
            {
                return;
            }

            string destinationPath = ResolvePath(destinationFilePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath));
            File.Copy(ResolvePath(sourceFilePath), destinationPath, overwrite: true);
        }

        public void MoveFile(string sourceFilePath, string destinationFilePath)
        {
            if (!FileExists(sourceFilePath))
            {
                return;
            }

            DeleteFile(destinationFilePath);
            File.Move(ResolvePath(sourceFilePath), ResolvePath(destinationFilePath));
        }

        public void DeleteFile(string saveFilePath)
        {
            if (FileExists(saveFilePath))
            {
                File.Delete(ResolvePath(saveFilePath));
            }
        }

        public void DeleteDirectory(string saveDirectoryPath)
        {
            string directoryPath = ResolvePath(saveDirectoryPath);
            if (Directory.Exists(directoryPath))
            {
                Directory.Delete(directoryPath, recursive: true);
            }
        }

        public void DeleteKey(string key, string saveFilePath)
        {
            ES3.DeleteKey(key, CreateSettings(saveFilePath));
        }

        public void SaveMetadata(string saveFilePath, SaveMetadata metadata)
        {
            ES3.Save(SaveFileCatalog.METADATA_KEY, metadata, CreateSettings(saveFilePath));
        }

        public void SaveState(string key, object state, string saveFilePath)
        {
            ES3.Save(key, state, CreateSettings(saveFilePath));
        }

        public void WriteSaveFile(
            string saveFilePath,
            SaveMetadata metadata,
            IReadOnlyDictionary<string, object> capturedStates)
        {
            PrepareSaveFile(metadata, capturedStates)(saveFilePath);
        }

        public Action<string> PrepareSaveFile(SaveMetadata metadata, IReadOnlyDictionary<string, object> capturedStates)
        {
            Es3SaveText saveText = Es3SaveText.Encode(metadata, capturedStates, CreateSettings(_storageRootPath));
            return saveFilePath =>
            {
                string resolvedFilePath = ResolvePath(saveFilePath);
                Directory.CreateDirectory(Path.GetDirectoryName(resolvedFilePath));
                var file = new FileStream(resolvedFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                using Stream protectedFile = SaveFileProtection.OpenWrite(file, _protectionSettings);
                saveText.WriteTo(protectedFile);
            };
        }

        #endregion

        #region Private Methods

        private bool TryLoadEntry<T>(Stream file, string key, out T entry) where T : class
        {
            using var reader = new SaveJsonReader(SaveFileProtection.OpenRead(file, _protectionSettings));
            return reader.TryReadEntry(key, out entry);
        }

        private string[] ListNames(string saveDirectoryPath, Func<string, string[]> listPaths)
        {
            string directoryPath = ResolvePath(saveDirectoryPath);
            return Directory.Exists(directoryPath)
                ? listPaths(directoryPath).Select(Path.GetFileName).ToArray()
                : Array.Empty<string>();
        }

        private string ResolvePath(string savePath)
        {
            return Path.IsPathRooted(savePath) ? savePath : Path.Combine(_storageRootPath, savePath);
        }

        private ES3Settings CreateSettings(string saveFilePath)
        {
            if (!PlayerLoopHelper.IsMainThread)
            {
                throw new InvalidOperationException("Easy Save can only be used on the main thread.");
            }

            return Es3FileSettingsFactory.Create(ResolvePath(saveFilePath), _protectionSettings);
        }

        #endregion
    }
}
