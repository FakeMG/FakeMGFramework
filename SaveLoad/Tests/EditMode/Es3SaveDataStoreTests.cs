using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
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

        /// <remarks>A save that is being read in the background must stay visible to whoever lists the saves meanwhile.</remarks>
        [Test]
        public void LoadPartialState_FileOpenInAnotherReader_StillReads()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(),
                new Dictionary<string, object> { ["State"] = new FullState { Name = "world" } });
            using var otherReader = new FileStream(_temporaryFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            PartialState partialState = saveDataStore.LoadPartialState<PartialState>("State", _temporaryFilePath);

            Assert.That(partialState.Name, Is.EqualTo("world"));
        }

        [Test]
        public void LoadPartialState_EverySupportedMemberKind_MatchesWhatWasSaved()
        {
            var saveDataStore = new Es3SaveDataStore(new SaveFileProtectionSettings(true, true, "test-password"), Path.GetTempPath());
            var nested = new NestedState { Number = -7, Text = "line\nbreak\ttab / back\\slash \"quoted\" “curly” {[,:]} żółć" };
            var state = new VariedState
            {
                Smallest = long.MinValue,
                Largest = ulong.MaxValue,
                Small = 65535,
                Fraction = 0.1f,
                PreciseFraction = -1.0 / 3.0,
                Flag = true,
                Kind = SaveFileKind.Manual,
                Time = new DateTime(2026, 12, 29, 1, 2, 3, DateTimeKind.Utc),
                Missing = null,
                Nested = nested,
                Items = new[] { nested, null, new NestedState { Text = string.Empty } },
                Numbers = new[] { 3, -4 },
                Empty = Array.Empty<NestedState>(),
            };
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(), new Dictionary<string, object>
            {
                ["Earlier"] = new Dictionary<int, string> { [1] = "}\"]" },
                ["State"] = state,
            });

            VariedState loaded = saveDataStore.LoadPartialState<VariedState>("State", _temporaryFilePath);

            Assert.That(loaded.Smallest, Is.EqualTo(state.Smallest));
            Assert.That(loaded.Largest, Is.EqualTo(state.Largest));
            Assert.That(loaded.Small, Is.EqualTo(state.Small));
            Assert.That(loaded.Fraction, Is.EqualTo(state.Fraction));
            Assert.That(loaded.PreciseFraction, Is.EqualTo(state.PreciseFraction));
            Assert.That(loaded.Flag, Is.True);
            Assert.That(loaded.Kind, Is.EqualTo(state.Kind));
            Assert.That(loaded.Time, Is.EqualTo(state.Time));
            Assert.That(loaded.Missing, Is.Null);
            Assert.That(loaded.Nested.Number, Is.EqualTo(nested.Number));
            Assert.That(loaded.Nested.Text, Is.EqualTo(nested.Text));
            Assert.That(loaded.Items, Has.Length.EqualTo(3));
            Assert.That(loaded.Items[0].Text, Is.EqualTo(nested.Text));
            Assert.That(loaded.Items[1], Is.Null);
            Assert.That(loaded.Items[2].Text, Is.Empty);
            Assert.That(loaded.Numbers, Is.EqualTo(state.Numbers));
            Assert.That(loaded.Empty, Is.Empty);
        }

        [Test]
        public void LoadPartialState_NoSuchEntry_ThrowsKeyNotFound()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(), new Dictionary<string, object> { ["Score"] = 42 });

            Assert.Throws<KeyNotFoundException>(() => saveDataStore.LoadPartialState<PartialState>("State", _temporaryFilePath));
        }

        [Test]
        public void LoadPartialState_TextCutShortAnywhereBeforeTheStateEnds_ThrowsFormatException()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(),
                new Dictionary<string, object> { ["State"] = new FullState { Name = "world", Values = new[] { 4, 5 } } });
            string completeText = File.ReadAllText(_temporaryFilePath);
            // The entry and the file each end with a brace, and only the last one is not needed.
            int stateEnd = completeText.TrimEnd().TrimEnd('}').TrimEnd().Length;

            for (int length = 0; length < stateEnd; length++)
            {
                File.WriteAllText(_temporaryFilePath, completeText[..length]);

                Assert.Throws<FormatException>(
                    () => saveDataStore.LoadPartialState<PartialState>("State", _temporaryFilePath), $"Cut to {length} characters.");
            }
        }

        /// <remarks>
        /// ES3 is not safe to share between threads. Members that use it throw on other threads, so none of these may.
        /// </remarks>
        [Test]
        public void MembersForAnyThread_OnAWorker_WorkWithoutEs3()
        {
            var saveDataStore = new Es3SaveDataStore(new SaveFileProtectionSettings(true, true, "test-password"), Path.GetTempPath());
            Action<string> write = saveDataStore.PrepareSaveFile(new SaveMetadata { OwnerId = "settings" },
                new Dictionary<string, object> { ["State"] = new FullState { Name = "world" } });
            string otherFilePath = _temporaryFilePath + ".moved";

            Task.Run(() =>
            {
                write(_temporaryFilePath);
                saveDataStore.CopyFile(_temporaryFilePath, otherFilePath);
                saveDataStore.MoveFile(otherFilePath, _temporaryFilePath);
                Assert.That(saveDataStore.FileExists(otherFilePath), Is.False);
                Assert.That(saveDataStore.DirectoryExists(Path.GetTempPath()), Is.True);
                Assert.That(saveDataStore.GetFiles(Path.GetTempPath()), Does.Contain(Path.GetFileName(_temporaryFilePath)));
                Assert.That(saveDataStore.LoadMetadata(_temporaryFilePath).OwnerId, Is.EqualTo("settings"));
                Assert.That(saveDataStore.LoadPartialState<PartialState>("State", _temporaryFilePath).Name, Is.EqualTo("world"));
            }).GetAwaiter().GetResult();

            Assert.That(((FullState)saveDataStore.LoadState("State", _temporaryFilePath)).Name, Is.EqualTo("world"));
        }

        [Test]
        public void MembersThatUseEs3_OnAWorker_Throw()
        {
            var saveDataStore = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            var states = new Dictionary<string, object> { ["Score"] = 42 };
            saveDataStore.WriteSaveFile(_temporaryFilePath, new SaveMetadata(), states);

            AssertThrowsOnAWorker(() => saveDataStore.LoadState("Score", _temporaryFilePath));
            AssertThrowsOnAWorker(() => saveDataStore.KeyExists("Score", _temporaryFilePath));
            AssertThrowsOnAWorker(() => saveDataStore.SaveState("Score", 43, _temporaryFilePath));
            AssertThrowsOnAWorker(() => saveDataStore.SaveMetadata(_temporaryFilePath, new SaveMetadata()));
            AssertThrowsOnAWorker(() => saveDataStore.DeleteKey("Score", _temporaryFilePath));
            AssertThrowsOnAWorker(() => saveDataStore.PrepareSaveFile(new SaveMetadata(), states));
            Assert.That(saveDataStore.LoadState("Score", _temporaryFilePath), Is.EqualTo(42));
        }

        private static void AssertThrowsOnAWorker(Action action)
        {
            Assert.Throws<InvalidOperationException>(() => Task.Run(action).GetAwaiter().GetResult());
        }

        [Serializable]
        private sealed class FullState
        {
            public int[] Values;
            public string Name;
        }

        [Serializable]
        private sealed class VariedState
        {
            public long Smallest;
            public ulong Largest;
            public ushort Small;
            public float Fraction;
            public double PreciseFraction;
            public bool Flag;
            public SaveFileKind Kind;
            public DateTime Time;
            public string Missing;
            public NestedState Nested;
            public NestedState[] Items;
            public int[] Numbers;
            public NestedState[] Empty;
        }

        [Serializable]
        private sealed class NestedState
        {
            public int Number;
            public string Text;
        }

        [Serializable]
        private sealed class PartialState
        {
            public string Name;
        }
    }
}
