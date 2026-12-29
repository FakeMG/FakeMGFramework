using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace FakeMG.SaveLoad.Tests
{
    public sealed class Es3SaveFileProtectionTests
    {
        private readonly List<string> _temporaryFilePaths = new();

        [TearDown]
        public void TearDown()
        {
            foreach (string temporaryFilePath in _temporaryFilePaths)
            {
                if (File.Exists(temporaryFilePath))
                {
                    File.Delete(temporaryFilePath);
                }
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void WriteSaveFile_AllProtectionCombinations_RoundTripWithMatchingProfile(
            bool isEncryptionEnabled,
            bool isCompressionEnabled)
        {
            SaveFileProtectionSettings protectionSettings = CreateProtectionSettings(
                isEncryptionEnabled,
                isCompressionEnabled);
            string temporaryFilePath = CreateTemporaryFilePath();
            var saveDataStore = new Es3SaveDataStore(protectionSettings, Path.GetTempPath());

            saveDataStore.WriteSaveFile(
                temporaryFilePath,
                CreateMetadata(),
                new Dictionary<string, object> { ["Score"] = 42, ["Mission"] = "claimed", ["Rewards"] = new[] { 100, 25 } });

            Assert.That(saveDataStore.LoadState("Score", temporaryFilePath), Is.EqualTo(42));
            Assert.That(saveDataStore.LoadState("Mission", temporaryFilePath), Is.EqualTo("claimed"));
            Assert.That(saveDataStore.LoadState("Rewards", temporaryFilePath), Is.EqualTo(new[] { 100, 25 }));
            string fileText = File.ReadAllText(temporaryFilePath);
            Assert.That(
                fileText.Contains("Score"),
                Is.EqualTo(!isEncryptionEnabled && !isCompressionEnabled));
        }

        [Test]
        public void LoadMetadata_WrongPassword_RejectsProtectedFile()
        {
            string temporaryFilePath = CreateTemporaryFilePath();
            var writer = new Es3SaveDataStore(
                new SaveFileProtectionSettings(true, true, "correct-password"),
                Path.GetTempPath());
            var wrongReader = new Es3SaveDataStore(
                new SaveFileProtectionSettings(true, true, "wrong-password"),
                Path.GetTempPath());
            writer.WriteSaveFile(temporaryFilePath, CreateMetadata(), new Dictionary<string, object>());

            Assert.That(
                () => wrongReader.LoadMetadata(temporaryFilePath),
                Throws.InstanceOf<Exception>());
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void LoadMetadata_AllProtectionCombinations_ReturnsWhatWasSaved(bool isEncryptionEnabled, bool isCompressionEnabled)
        {
            string temporaryFilePath = CreateTemporaryFilePath();
            var saveDataStore = new Es3SaveDataStore(CreateProtectionSettings(isEncryptionEnabled, isCompressionEnabled), Path.GetTempPath());
            SaveMetadata metadata = CreateMetadata();
            saveDataStore.WriteSaveFile(temporaryFilePath, metadata, new Dictionary<string, object> { ["Rewards"] = new int[20_000] });

            SaveMetadata loadedMetadata = saveDataStore.LoadMetadata(temporaryFilePath);

            Assert.That(loadedMetadata.OwnerId, Is.EqualTo(metadata.OwnerId));
            Assert.That(loadedMetadata.SaveKind, Is.EqualTo(metadata.SaveKind));
            Assert.That(loadedMetadata.ApplicationVersion, Is.EqualTo(metadata.ApplicationVersion));
            Assert.That(loadedMetadata.TimestampUtc, Is.EqualTo(metadata.TimestampUtc));
        }

        [Test]
        public void LoadMetadata_MetadataAfterALargeState_IsFound()
        {
            string temporaryFilePath = CreateTemporaryFilePath();
            SaveFileProtectionSettings protectionSettings = CreateProtectionSettings(true, true);
            var saveDataStore = new Es3SaveDataStore(protectionSettings, Path.GetTempPath());
            using (ES3Writer writer = ES3Writer.Create(Es3FileSettingsFactory.Create(temporaryFilePath, protectionSettings)))
            {
                writer.Write<object>("Rewards", new int[20_000]);
                writer.Write<SaveMetadata>(SaveFileCatalog.METADATA_KEY, CreateMetadata());
                writer.Save(false);
            }

            Assert.That(saveDataStore.LoadMetadata(temporaryFilePath).OwnerId, Is.EqualTo(CreateMetadata().OwnerId));
        }

        [Test]
        public void LoadMetadata_NoMetadataOrNoFile_ReturnsNull()
        {
            string temporaryFilePath = CreateTemporaryFilePath();
            var saveDataStore = new Es3SaveDataStore(CreateProtectionSettings(true, true), Path.GetTempPath());
            Assert.That(saveDataStore.LoadMetadata(temporaryFilePath), Is.Null);

            saveDataStore.SaveState("Score", 42, temporaryFilePath);

            Assert.That(saveDataStore.LoadMetadata(temporaryFilePath), Is.Null);
        }

        /// <remarks>
        /// Reading only the start of a file must not make a file that was cut short look valid. Such a file would then count
        /// as one of the snapshots to keep, and an intact older one could be deleted in its place.
        /// </remarks>
        [Test]
        public void LoadMetadata_FileCutShortAtAnyLength_FailsWheneverDecryptingAllOfItFails()
        {
            string temporaryFilePath = CreateTemporaryFilePath();
            var saveDataStore = new Es3SaveDataStore(CreateProtectionSettings(true, true), Path.GetTempPath());
            saveDataStore.WriteSaveFile(temporaryFilePath, CreateMetadata(), new Dictionary<string, object> { ["Score"] = 42 });
            byte[] completeFile = File.ReadAllBytes(temporaryFilePath);

            for (int lengthBytes = 0; lengthBytes <= completeFile.Length; lengthBytes++)
            {
                File.WriteAllBytes(temporaryFilePath, completeFile.AsSpan(0, lengthBytes).ToArray());

                bool canLoadMetadata = Succeeds(() => saveDataStore.LoadMetadata(temporaryFilePath));

                // KeyExists goes through ES3's own stream, which decrypts the whole file.
                bool canDecryptAll = Succeeds(() => saveDataStore.KeyExists(SaveFileCatalog.METADATA_KEY, temporaryFilePath));
                Assert.That(canLoadMetadata, Is.EqualTo(canDecryptAll), $"Cut to {lengthBytes} of {completeFile.Length} bytes.");
            }
        }

        [Test]
        public void Constructor_EncryptionWithoutPassword_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new SaveFileProtectionSettings(true, false, string.Empty));
        }

        private static bool Succeeds(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private string CreateTemporaryFilePath()
        {
            string temporaryFilePath = Path.Combine(
                Path.GetTempPath(),
                $"FakeMGEs3ProtectionTests_{Guid.NewGuid():N}.es3");
            _temporaryFilePaths.Add(temporaryFilePath);
            return temporaryFilePath;
        }

        private static SaveFileProtectionSettings CreateProtectionSettings(
            bool isEncryptionEnabled,
            bool isCompressionEnabled)
        {
            return new SaveFileProtectionSettings(
                isEncryptionEnabled,
                isCompressionEnabled,
                isEncryptionEnabled ? "test-password" : string.Empty);
        }

        private static SaveMetadata CreateMetadata()
        {
            return new SaveMetadata
            {
                TimestampUtc = new DateTime(2026, 8, 18, 0, 0, 0, DateTimeKind.Utc),
                ApplicationVersion = "1.0.0",
                SaveKind = SaveFileKind.GlobalDocument,
                OwnerId = "settings",
            };
        }
    }
}
