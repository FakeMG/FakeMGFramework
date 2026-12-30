using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ES3Internal;
using ES3Types;
using NUnit.Framework;

namespace FakeMG.SaveLoad.Tests
{
    public sealed class Es3LargeArrayTypeTests
    {
        private string _temporaryFilePath;
        private Es3SaveDataStore _store;

        [SetUp]
        public void SetUp()
        {
            _temporaryFilePath = Path.Combine(Path.GetTempPath(), $"FakeMGEs3LargeArrayTypeTests_{Guid.NewGuid():N}.es3");
            _store = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, Path.GetTempPath());
            // Constructing the type registers it, which ES3's scan does only for game assemblies.
            _ = new NumberArrayType();
            _ = new LabelArrayType();
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_temporaryFilePath))
            {
                File.Delete(_temporaryFilePath);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WriteSaveFile_StateWithLargeArrays_LoadsEveryValue(bool isProtected)
        {
            var store = new Es3SaveDataStore(new SaveFileProtectionSettings(isProtected, isProtected, "password"), Path.GetTempPath());
            var numbers = new Number[20_000];
            for (int index = 0; index < numbers.Length; index++)
            {
                numbers[index] = new Number { Large = index * 1_000_000_007L, Small = -index };
            }

            numbers[0].Large = long.MinValue;
            numbers[1].Large = long.MaxValue;
            var state = new State { First = numbers, Second = new[] { new Number { Large = 7, Small = 8 } }, Name = "after" };

            store.WriteSaveFile(_temporaryFilePath, new SaveMetadata { OwnerId = "owner" }, new Dictionary<string, object>
            {
                ["Before"] = 1, ["State"] = state, ["After"] = 2,
            });

            var loaded = (State)store.LoadState("State", _temporaryFilePath);
            Assert.That(loaded.First, Is.EqualTo(numbers));
            Assert.That(loaded.Second, Is.EqualTo(state.Second));
            Assert.That(loaded.Empty, Is.Empty);
            Assert.That(loaded.Missing, Is.Null);
            Assert.That(loaded.Name, Is.EqualTo("after"));
            Assert.That(store.LoadState("Before", _temporaryFilePath), Is.EqualTo(1));
            Assert.That(store.LoadState("After", _temporaryFilePath), Is.EqualTo(2));
            Assert.That(store.LoadMetadata(_temporaryFilePath).OwnerId, Is.EqualTo("owner"));
        }

        /// <remarks>Released versions of a game read these files, so only the whitespace may differ from what ES3 writes itself.</remarks>
        [Test]
        public void WriteSaveFile_ComparedWithEs3ItsOwnWriter_HasTheSameJson()
        {
            var state = new State { First = new[] { new Number { Large = 1, Small = -2 }, new Number { Large = 3, Small = 4 } }, Name = "a" };
            var metadata = new SaveMetadata { OwnerId = "owner", ApplicationVersion = "1.0" };
            string es3FilePath = _temporaryFilePath + ".expected";
            try
            {
                using (ES3Writer writer = ES3Writer.Create(Es3FileSettingsFactory.Create(es3FilePath, SaveFileProtectionSettings.Plain)))
                {
                    writer.Write<SaveMetadata>(SaveFileCatalog.METADATA_KEY, metadata);
                    writer.Write<object>("State", state);
                    writer.Save(false);
                }

                _store.WriteSaveFile(_temporaryFilePath, metadata, new Dictionary<string, object> { ["State"] = state });

                Assert.That(ReadWithoutWhitespace(_temporaryFilePath), Is.EqualTo(ReadWithoutWhitespace(es3FilePath)));
            }
            finally
            {
                File.Delete(es3FilePath);
            }
        }

        [Test]
        public void WriteSaveFile_ObjectsWithText_HasTheSameJsonAsEs3AndLoadsIt()
        {
            var labels = new[]
            {
                new Label { Text = "quote \" slash / backslash \\ curly \u201C\u201D" },
                new Label { Text = "\b\f\n\r\t" },
                new Label { Text = "\u00E9 \u6C34 \U0001F30A" },
                new Label { Text = string.Empty },
                new Label { Text = null },
                null,
            };
            var state = new LabelState { Labels = labels };
            string es3FilePath = _temporaryFilePath + ".expected";
            try
            {
                using (ES3Writer writer = ES3Writer.Create(Es3FileSettingsFactory.Create(es3FilePath, SaveFileProtectionSettings.Plain)))
                {
                    writer.Write<SaveMetadata>(SaveFileCatalog.METADATA_KEY, new SaveMetadata());
                    writer.Write<object>("State", state);
                    writer.Save(false);
                }

                _store.WriteSaveFile(_temporaryFilePath, new SaveMetadata(), new Dictionary<string, object> { ["State"] = state });

                Assert.That(ReadWithoutWhitespace(_temporaryFilePath), Is.EqualTo(ReadWithoutWhitespace(es3FilePath)));
                var loaded = (LabelState)_store.LoadState("State", _temporaryFilePath);
                Assert.That(loaded.Labels.Select(label => label?.Text), Is.EqualTo(labels.Select(label => label?.Text)));
            }
            finally
            {
                File.Delete(es3FilePath);
            }
        }

        [Test]
        public void PrepareSaveFile_LargeArray_LeavesItsEncodingToTheWrite()
        {
            NumberArrayType.WrittenItemCount = 0;
            Action<string> write = _store.PrepareSaveFile(new SaveMetadata(), new Dictionary<string, object>
            {
                ["State"] = new State { First = new Number[3] },
            });
            int itemCountBeforeWriting = NumberArrayType.WrittenItemCount;

            write(_temporaryFilePath);

            Assert.That(itemCountBeforeWriting, Is.Zero);
            Assert.That(NumberArrayType.WrittenItemCount, Is.EqualTo(3));
        }

        /// <remarks>
        /// Regression: a type without a public constructor aborted the scan that ES3 runs on its first use, so the first
        /// save or load of a session failed. Other tests miss it, because that scan has already run by then.
        /// </remarks>
        [Test]
        public void ScanningForEs3Types_CanConstructEveryType()
        {
            Assert.DoesNotThrow(() => ES3Reflection.GetInstances<ES3Type>());
        }

        private static string ReadWithoutWhitespace(string filePath)
        {
            return string.Concat(File.ReadAllText(filePath).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        }

        [Serializable]
        public struct Number
        {
            public long Large;
            public int Small;
        }

        [Serializable]
        public sealed class State
        {
            public Number[] First;
            public Number[] Second;
            public Number[] Empty = Array.Empty<Number>();
            public Number[] Missing;
            public string Name;
        }

        [Serializable]
        public sealed class Label
        {
            public string Text;
        }

        [Serializable]
        public sealed class LabelState
        {
            public Label[] Labels;
        }

        private sealed class LabelArrayType : Es3LargeArrayType<Label>
        {
            protected override void WriteMembers(in Label item, SaveJsonWriter writer)
            {
                writer.WriteMember(nameof(item.Text), item.Text);
            }
        }

        private sealed class NumberArrayType : Es3LargeArrayType<Number>
        {
            public static int WrittenItemCount { get; set; }

            protected override void WriteMembers(in Number item, SaveJsonWriter writer)
            {
                WrittenItemCount++;
                writer.WriteMember(nameof(item.Large), item.Large);
                writer.WriteMember(nameof(item.Small), item.Small);
            }
        }
    }
}
