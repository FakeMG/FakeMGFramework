using System;
using System.Collections.Generic;
using System.IO;
using FakeMG.SaveLoad;
using NUnit.Framework;

namespace FakeMG.SaveLoad.Tests
{
    public sealed class Es3SaveDataStoreTests
    {
        private string _temporaryFilePath;

        [SetUp]
        public void SetUp()
        {
            _temporaryFilePath = Path.Combine(
                Path.GetTempPath(),
                $"FakeMGEs3SaveDataStoreTests_{Guid.NewGuid():N}.es3");
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_temporaryFilePath))
            {
                File.Delete(_temporaryFilePath);
            }
        }

        [Test]
        public void WriteSaveFile_MetadataAndState_CanBeReadBack()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            var metadata = new SaveMetadata
            {
                TimestampUtc = new DateTime(2026, 8, 5, 0, 0, 0, DateTimeKind.Utc),
                ApplicationVersion = "1.0.0",
                SaveKind = SaveFileKind.GlobalDocument,
                OwnerId = "settings",
            };
            var capturedStates = new Dictionary<string, object>
            {
                ["Score"] = 42,
            };

            saveDataStore.WriteSaveFile(_temporaryFilePath, metadata, capturedStates);

            Assert.That(
                saveDataStore.LoadMetadata(_temporaryFilePath).ApplicationVersion,
                Is.EqualTo("1.0.0"));
            Assert.That(saveDataStore.LoadState("Score", _temporaryFilePath), Is.EqualTo(42));
            Assert.That(
                File.Exists(AtomicFileTransactionPaths.GetBackupPath(_temporaryFilePath)),
                Is.False);
        }

        [Test]
        public void WriteSaveFile_ReplacesCompletePayloadWithoutKeepingRemovedKeys()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            var metadata = new SaveMetadata
            {
                TimestampUtc = DateTime.UtcNow,
                ApplicationVersion = "1.0.0",
                SaveKind = SaveFileKind.GlobalDocument,
                OwnerId = "settings",
            };
            saveDataStore.WriteSaveFile(_temporaryFilePath, metadata, new Dictionary<string, object> { ["Removed"] = 1 });

            saveDataStore.WriteSaveFile(_temporaryFilePath, metadata, new Dictionary<string, object>
            {
                ["Score"] = 42,
                ["Mission"] = "claimed",
                ["Rewards"] = new[] { 100, 25 },
            });

            Assert.That(saveDataStore.KeyExists("Removed", _temporaryFilePath), Is.False);
            Assert.That(saveDataStore.LoadState("Score", _temporaryFilePath), Is.EqualTo(42));
            Assert.That(saveDataStore.LoadState("Mission", _temporaryFilePath), Is.EqualTo("claimed"));
            Assert.That(saveDataStore.LoadState("Rewards", _temporaryFilePath), Is.EqualTo(new[] { 100, 25 }));
        }

        [Test]
        public void LoadPartialState_StateSavedAsAnotherType_ReadsOnlyTheDeclaredMembers()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            var state = new FullState { Values = new[] { 4, 5 }, Name = "world" };
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(), new Dictionary<string, object> { ["State"] = state });
            // A value that cannot be decoded as a number proves that the undeclared member is skipped.
            File.WriteAllText(_temporaryFilePath, File.ReadAllText(_temporaryFilePath).Replace("4", "four"));

            PartialState partialState = saveDataStore.LoadPartialState<PartialState>("State", _temporaryFilePath);

            Assert.That(partialState.Name, Is.EqualTo("world"));
            Assert.Throws<FormatException>(() => saveDataStore.LoadState("State", _temporaryFilePath));
        }

        [Serializable]
        private sealed class FullState
        {
            public int[] Values;
            public string Name;
        }

        [Serializable]
        private sealed class PartialState
        {
            public string Name;
        }
    }
}
