using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FakeMG.SaveLoad.Tests
{
    /// <summary>
    /// The save that was written last must be the one that opens next, also after an older save had to be opened or the
    /// device clock was moved back. Saves real files, because what matters is what is on the disk.
    /// </summary>
    public sealed class WorldSaveHistoryTests
    {
        private const int MAXIMUM_SAVE_COUNT = 2;
        private const string SET_ASIDE_PATTERN = "*.skipped";

        private string _storageRootPath;
        private ResumeOrCreateWorldStartupPolicySO _startupPolicySO;
        private DateTime _nowUtc;
        private int _liveScore;
        private int _loadedScore;
        private int? _rejectedScore;
        private WorldSaveManager _manager;

        [SetUp]
        public void SetUp()
        {
            _storageRootPath = Path.Combine(Path.GetTempPath(), $"{nameof(WorldSaveHistoryTests)}_{Guid.NewGuid():N}");
            _startupPolicySO = ScriptableObject.CreateInstance<ResumeOrCreateWorldStartupPolicySO>();
            _nowUtc = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc);
            _liveScore = 0;
            _loadedScore = 0;
            _rejectedScore = null;
            _manager = CreateManager();
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();
            UnityEngine.Object.DestroyImmediate(_startupPolicySO);
            Directory.Delete(_storageRootPath, true);
        }

        [Test]
        public async System.Threading.Tasks.Task SaveAfterFallback_SetsAsideTheSaveThatFailedToLoad()
        {
            string worldId = await GivenWorldWithSavesAsync(1, 2);
            string failedFileName = _manager.GetSnapshots(worldId)[0].FileName;
            await WhenWorldOpensAfterRejectingAsync(worldId, 2);

            await SaveAsync(WorldSnapshotKind.Auto, 3);

            Assert.That(_loadedScore, Is.EqualTo(1));
            Assert.That(GetSnapshotFileNames(worldId), Has.No.Member(failedFileName));
            Assert.That(GetSetAsideFileNames(), Is.EqualTo(new[] { failedFileName + ".skipped" }));
        }

        [Test]
        public async System.Threading.Tasks.Task SaveAfterFallback_IsTheSaveThatOpensNext()
        {
            string worldId = await GivenWorldWithSavesAsync(1, 2);
            await WhenWorldOpensAfterRejectingAsync(worldId, 2);
            await SaveAsync(WorldSnapshotKind.Auto, 3);
            _rejectedScore = null;

            await OpenAsync(worldId);

            Assert.That(_loadedScore, Is.EqualTo(3));
        }

        /// <remarks>The reason it failed may be gone at the next start, so nothing is given up before it has to be.</remarks>
        [Test]
        public async System.Threading.Tasks.Task FallbackWithoutSave_CanStillOpenTheNewerSaveLater()
        {
            string worldId = await GivenWorldWithSavesAsync(1, 2);
            await WhenWorldOpensAfterRejectingAsync(worldId, 2);
            _rejectedScore = null;

            await OpenAsync(worldId);

            Assert.That(_loadedScore, Is.EqualTo(2));
        }

        [Test]
        public async System.Threading.Tasks.Task FallbackThenSaveInAnotherWorld_LeavesTheNewerSaveListed()
        {
            string worldId = await GivenWorldWithSavesAsync(1, 2);
            await WhenWorldOpensAfterRejectingAsync(worldId, 2);
            string[] listedFileNames = GetSnapshotFileNames(worldId);

            await CreateWorldAsync();
            await SaveAsync(WorldSnapshotKind.Auto, 3);

            Assert.That(GetSnapshotFileNames(worldId), Is.EqualTo(listedFileNames));
            Assert.That(GetSetAsideFileNames(), Is.Empty);
        }

        [Test]
        public async System.Threading.Tasks.Task SaveAfterFallback_NewerSaveCannotBeSetAside_FailsUntilItCan()
        {
            string worldId = await GivenWorldWithSavesAsync(1, 2);
            string failedFileName = _manager.GetSnapshots(worldId)[0].FileName;
            await WhenWorldOpensAfterRejectingAsync(worldId, 2);
            string blockingPath = Path.Combine(_storageRootPath, SaveFileCatalog.CreateWorldDirectoryPath(worldId), failedFileName + ".skipped");
            Directory.CreateDirectory(blockingPath);
            string[] fileNamesBefore = GetSnapshotFileNames(worldId);
            LogAssert.Expect(LogType.Error, new Regex("IOException"));

            WorldSaveResult blocked = await _manager.TriggerAutoSaveAsync();
            await UniTask.Yield();
            string[] fileNamesAfterFailure = GetSnapshotFileNames(worldId);
            Directory.Delete(blockingPath);
            WorldSaveResult retried = await _manager.TriggerAutoSaveAsync();

            Assert.That(blocked.Status, Is.EqualTo(WorldSaveStatus.SnapshotFailed));
            Assert.That(fileNamesAfterFailure, Is.EqualTo(fileNamesBefore));
            Assert.That(retried.Succeeded, Is.True, retried.FailureReason);
            Assert.That(GetSnapshotFileNames(worldId), Has.No.Member(failedFileName));
        }

        [TestCase(WorldSnapshotKind.Auto)]
        [TestCase(WorldSnapshotKind.Manual)]
        public async System.Threading.Tasks.Task ClockMovedBack_Save_IsKeptAndOpensNext(WorldSnapshotKind kind)
        {
            string worldId = await CreateWorldAsync();
            _nowUtc = _nowUtc.AddDays(1);
            for (int saveIndex = 0; saveIndex < MAXIMUM_SAVE_COUNT; saveIndex++)
            {
                await SaveAsync(kind, 1);
            }

            _nowUtc = _nowUtc.AddDays(-1);
            await SaveAsync(kind, 2);

            await OpenAsync(worldId);

            Assert.That(_loadedScore, Is.EqualTo(2));
        }

        [Test]
        public async System.Threading.Tasks.Task ClockMovedBackBetweenSessions_Save_OpensNext()
        {
            string worldId = await CreateWorldAsync();
            _nowUtc = _nowUtc.AddDays(1);
            await SaveAsync(WorldSnapshotKind.Manual, 1);
            _nowUtc = _nowUtc.AddDays(-1);
            await OpenAsync(worldId);
            await SaveAsync(WorldSnapshotKind.Auto, 2);

            await OpenAsync(worldId);

            Assert.That(_loadedScore, Is.EqualTo(2));
        }

        /// <remarks>Regression: the world did not open, so the startup created a new empty one instead.</remarks>
        [Test]
        public async System.Threading.Tasks.Task ClockBeforeWorldCreation_Startup_ResumesTheWorld()
        {
            string worldId = await GivenWorldWithSavesAsync(1);
            _nowUtc = _nowUtc.AddDays(-1);
            RestartManager();

            await _startupPolicySO.InitializeAsync(_manager, "New world", CancellationToken.None);

            Assert.That(_manager.ActiveWorldId, Is.EqualTo(worldId));
            Assert.That(_loadedScore, Is.EqualTo(1));
        }

        /// <remarks>Released versions wrote such a snapshot when the clock was moved back during play.</remarks>
        [Test]
        public async System.Threading.Tasks.Task ClockBeforeWorldCreation_OnlySnapshotIsFromBeforeCreation_CanSave()
        {
            string worldId = await CreateWorldAsync();
            _nowUtc = _nowUtc.AddDays(-1);
            GivenSnapshotTimestamp(_manager.GetSnapshots(worldId).Single(), _nowUtc);
            await OpenAsync(worldId);

            await SaveAsync(WorldSnapshotKind.Auto, 2);

            await OpenAsync(worldId);
            Assert.That(_loadedScore, Is.EqualTo(2));
        }

        [Test]
        public async System.Threading.Tasks.Task ClockRunsNormally_Save_HasTheDeviceTime()
        {
            string worldId = await CreateWorldAsync();

            await SaveAsync(WorldSnapshotKind.Manual, 1);

            Assert.That(_manager.GetSnapshots(worldId)[0].TimestampUtc, Is.EqualTo(_nowUtc));
        }

        private async UniTask<string> GivenWorldWithSavesAsync(params int[] scores)
        {
            string worldId = await CreateWorldAsync();
            foreach (int score in scores)
            {
                await SaveAsync(WorldSnapshotKind.Manual, score);
            }

            return worldId;
        }

        private async UniTask WhenWorldOpensAfterRejectingAsync(string worldId, int rejectedScore)
        {
            _rejectedScore = rejectedScore;
            LogAssert.Expect(LogType.Error, new Regex("Failed to load candidate"));
            LogAssert.Expect(LogType.Error, new Regex("No valid candidate could load"));
            await OpenAsync(worldId);
        }

        private async UniTask<string> CreateWorldAsync()
        {
            WorldCreationResult result = await _manager.CreateWorldAsync("World");
            Assert.That(result.Succeeded, Is.True, result.FailureReason);
            // The line above resumes inside the save queue, which starts no other operation until it is left.
            await UniTask.Yield();
            return result.World.WorldId;
        }

        private async UniTask SaveAsync(WorldSnapshotKind kind, int score)
        {
            _liveScore = score;
            WorldSaveResult result = kind == WorldSnapshotKind.Auto ? await _manager.TriggerAutoSaveAsync() : await _manager.SaveManualAsync();
            Assert.That(result.Succeeded, Is.True, result.FailureReason);
            await UniTask.Yield();
        }

        /// <summary>Opens the world as a new start of the app does.</summary>
        private async UniTask OpenAsync(string worldId)
        {
            RestartManager();
            WorldOperationResult result = await _manager.OpenWorldAsync(worldId);
            Assert.That(result.Succeeded, Is.True, result.FailureReason);
            await UniTask.Yield();
        }

        private void RestartManager()
        {
            _manager.Dispose();
            _liveScore = 0;
            _manager = CreateManager();
        }

        private void GivenSnapshotTimestamp(WorldSnapshotSummary snapshot, DateTime timestampUtc)
        {
            var store = new Es3SaveDataStore(SaveFileProtectionSettings.Plain, _storageRootPath);
            string filePath = $"{SaveFileCatalog.CreateWorldDirectoryPath(snapshot.WorldId)}/{snapshot.FileName}";
            SaveMetadata metadata = store.LoadMetadata(filePath);
            metadata.TimestampUtc = timestampUtc;
            store.SaveMetadata(filePath, metadata);
        }

        private string[] GetSetAsideFileNames()
        {
            return Directory.GetFiles(_storageRootPath, SET_ASIDE_PATTERN, SearchOption.AllDirectories).Select(Path.GetFileName).ToArray();
        }

        private string[] GetSnapshotFileNames(string worldId)
        {
            return _manager.GetSnapshots(worldId).Select(snapshot => snapshot.FileName).ToArray();
        }

        private WorldSaveManager CreateManager()
        {
            SaveFileProtectionSettings protection = SaveFileProtectionSettings.Plain;
            var environment = new TestSaveEnvironment(_storageRootPath);
            var storeFactory = new Es3SaveDataStoreFactory(environment);
            var saveFileService = new SaveFileService(storeFactory, new AtomicFileTransaction(_storageRootPath),
                Substitute.For<ISaveMigrationPlan>(), environment, new SaveMetadataValidator(), new SnapshotWriteScheduler());
            var repository = new WorldSaveRepository(saveFileService, new WorldSaveCatalog(storeFactory, protection, environment),
                storeFactory, protection);
            ISaveTimeProvider clock = Substitute.For<ISaveTimeProvider>();
            clock.GetUtcNow().Returns(_ => _nowUtc = _nowUtc.AddMinutes(1));
            return new WorldSaveManager(saveFileService, repository, new WorldSnapshotRetentionPolicy(), clock,
                new WorldSaveConfiguration(MAXIMUM_SAVE_COUNT, 300f, 10f, true, "World", _startupPolicySO, MAXIMUM_SAVE_COUNT),
                new AsyncSaveParticipantDependencyOrderResolver(), new[] { CreateSaveable() });
        }

        private ISaveable CreateSaveable()
        {
            ISaveable saveable = Substitute.For<ISaveable>();
            saveable.SaveId.Returns("score");
            saveable.CaptureState().Returns(_ => _liveScore);
            saveable.TryValidateState(Arg.Any<object>(), out Arg.Any<string>()).Returns(call =>
            {
                call[1] = "Rejected by the test.";
                return _rejectedScore == null || !Equals(call.ArgAt<object>(0), _rejectedScore.Value);
            });
            saveable.When(restoring => restoring.RestoreState(Arg.Any<object>())).Do(call => _loadedScore = call.ArgAt<int>(0));
            return saveable;
        }
    }
}
