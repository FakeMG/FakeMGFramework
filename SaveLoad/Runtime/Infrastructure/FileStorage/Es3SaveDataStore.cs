using System;
using System.Collections.Generic;
using System.IO;
using ES3Internal;

namespace FakeMG.SaveLoad
{
    public sealed class Es3SaveDataStore : ISaveDataStore
    {
        private readonly ES3Settings _settingsTemplate;
        private readonly string _storageRootPath;

        public Es3SaveDataStore(SaveFileProtectionSettings protectionSettings, string storageRootPath)
        {
            if (protectionSettings == null)
            {
                throw new System.ArgumentNullException(nameof(protectionSettings));
            }
            _storageRootPath = storageRootPath ?? throw new System.ArgumentNullException(nameof(storageRootPath));
            _settingsTemplate = Es3FileSettingsFactory.Create(storageRootPath, protectionSettings);
        }

        #region Public Methods

        public bool FileExists(string saveFilePath)
        {
            return ES3.FileExists(CreateSettings(saveFilePath));
        }

        public bool DirectoryExists(string saveDirectoryPath)
        {
            return string.IsNullOrEmpty(saveDirectoryPath) || ES3.DirectoryExists(CreateSettings(saveDirectoryPath));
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

            using ES3Reader reader = Es3LazyFileReader.Open(CreateSettings(saveFilePath));
            return reader.Read<SaveMetadata>(SaveFileCatalog.METADATA_KEY, null);
        }

        public object LoadState(string key, string saveFilePath)
        {
            return ES3.Load(key, CreateSettings(saveFilePath));
        }

        public T LoadPartialState<T>(string key, string saveFilePath) where T : class
        {
            ES3Settings settings = CreateSettings(saveFilePath);
            // Type checking would decode the state as the type it was saved with instead of T.
            settings.typeChecking = false;
            // ES3 would lock the file until it is decoded, and whoever lists the saves meanwhile would miss this one.
            using ES3Reader reader = ES3Reader.Create(File.ReadAllBytes(settings.path), settings);
            return reader.Read<T>(key);
        }

        public string[] GetFiles(string saveDirectoryPath)
        {
            if (!string.IsNullOrEmpty(saveDirectoryPath))
            {
                return ES3.GetFiles(CreateSettings(saveDirectoryPath));
            }

            if (!Directory.Exists(_storageRootPath))
            {
                return System.Array.Empty<string>();
            }

            string[] filePaths = Directory.GetFiles(_storageRootPath);
            for (int fileIndex = 0; fileIndex < filePaths.Length; fileIndex++)
            {
                filePaths[fileIndex] = Path.GetFileName(filePaths[fileIndex]);
            }

            return filePaths;
        }

        public string[] GetDirectories(string saveDirectoryPath)
        {
            if (!string.IsNullOrEmpty(saveDirectoryPath))
            {
                return ES3.GetDirectories(CreateSettings(saveDirectoryPath));
            }

            if (!Directory.Exists(_storageRootPath))
            {
                return System.Array.Empty<string>();
            }

            string[] directoryPaths = Directory.GetDirectories(_storageRootPath);
            for (int directoryIndex = 0; directoryIndex < directoryPaths.Length; directoryIndex++)
            {
                directoryPaths[directoryIndex] = Path.GetFileName(directoryPaths[directoryIndex]);
            }

            return directoryPaths;
        }

        public void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            ES3.CopyFile(CreateSettings(sourceFilePath), CreateSettings(destinationFilePath));
        }

        public void DeleteFile(string saveFilePath)
        {
            ES3.DeleteFile(CreateSettings(saveFilePath));
        }

        public void DeleteDirectory(string saveDirectoryPath)
        {
            ES3.DeleteDirectory(CreateSettings(saveDirectoryPath));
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
            Es3SaveText saveText = Es3SaveText.Encode(metadata, capturedStates, _settingsTemplate);
            return saveFilePath =>
            {
                ES3Settings settings = CreateSettings(saveFilePath);
                Directory.CreateDirectory(Path.GetDirectoryName(settings.path));
                using var fileStream = new FileStream(settings.path, FileMode.Create, FileAccess.Write, FileShare.None);
                using Stream protectedStream = ES3Stream.CreateStream(fileStream, settings, ES3FileMode.Write);
                saveText.WriteTo(protectedStream);
            };
        }

        #endregion

        #region Private Methods

        private ES3Settings CreateSettings(string saveFilePath)
        {
            string resolvedFilePath = Path.IsPathRooted(saveFilePath)
                ? saveFilePath
                : Path.Combine(_storageRootPath, saveFilePath);
            ES3Settings settings = (ES3Settings)_settingsTemplate.Clone();
            settings.path = resolvedFilePath;
            return settings;
        }

        #endregion
    }
}
