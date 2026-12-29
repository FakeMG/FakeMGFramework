using System;
using System.Collections.Generic;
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
    /// <summary>Saves real files, because what matters is what is on the disk and when.</summary>
    public sealed class WorldSnapshotWritingTests
    {
        private const string STATE_ID = "progress";

        private readonly SaveFileProtectionSettings _protection = new(true, true, "test-password");

        private string _storageRootPath;
        private ResumeOrCreateWorldStartupPolicySO _startupPolicySO;
        private DateTime _nowUtc;
        private Progress _liveProgress;
        private SnapshotWriteScheduler _writeScheduler;
        private HeldTransaction _transaction;
        private Es3SaveDataStore _store;
        private WorldSaveManager _manager;
        private WorldLifecycleAutoSave _lifecycle;

        [SetUp]
        public void SetUp()
        {
            _storageRootPath = Path.Combine(Path.GetTempPath(), $"FakeMGWorldSnapshotWritingTests_{Guid.NewGuid():N}");
            _startupPolicySO = ScriptableObject.CreateInstance<ResumeOrCreateWorldStartupPolicySO>();
            _nowUtc = new DateTime(2026, 8, 5, 0, 0, 0, DateTimeKind.Utc);
            _liveProgress = new Progress { Score = 1 };
            _writeScheduler = new SnapshotWriteScheduler();
            _transaction = new HeldTransaction(new AtomicFileTransaction(_storageRootPath));
            _store = new Es3SaveDataStore(_protection, _storageRootPath);

            var environment = new TestSaveEnvironment(_storageRootPath);
            var storeFactory = new Es3SaveDataStoreFactory(environment);
            var saveFileService = new SaveFileService(storeFactory, _transaction, Substitute.For<ISaveMigrationPlan>(), environment,
                new SaveMetadataValidator(), _writeScheduler);
            var repository = new WorldSaveRepository(saveFileService, new WorldSaveCatalog(storeFactory, _protection, environment),
                storeFactory, _protection);
            var configuration = new WorldSaveConfiguration(5, 300f, 10f, true, "World", _startupPolicySO);
            ISaveTimeProvider clock = Substitute.For<ISaveTimeProvider>();
            clock.GetUtcNow().Returns(_ => _nowUtc = _nowUtc.AddMinutes(1));
            ISaveable saveable = Substitute.For<ISaveable>();
            saveable.SaveId.Returns(STATE_ID);
            saveable.CaptureState().Returns(_ => _liveProgress);
            saveable.TryValidateState(Arg.Any<object>(), out Arg.Any<string>()).Returns(true);
            _manager = new WorldSaveManager(saveFileService, repository, new WorldSnapshotRetentionPolicy(), clock, configuration,
                new AsyncSaveParticipantDependencyOrderResolver(), new[] { saveable });
            _lifecycle = new WorldLifecycleAutoSave(_manager, configuration, new AutoSaveGate(), _writeScheduler);
        }

        [TearDown]
        public void TearDown()
        {
            _transaction.Release();
            _writeScheduler.FinishAllWrites();
            _manager.Dispose();
            UnityEngine.Object.DestroyImmediate(_startupPolicySO);
            if (Directory.Exists(_storageRootPath))
            {
                Directory.Delete(_storageRootPath, true);
            }
        }

        [Test]
        public async System.Threading.Tasks.Task SaveManual_StateChangesDuringTheWrite_SavesTheStateFromBeforeIt()
        {
            await GivenOpenWorldAsync();
            _liveProgress.Score = 2;
            _transaction.Hold();

            UniTask<WorldSaveResult> saving = _manager.SaveManualAsync();
            _liveProgress.Score = 3;
            _transaction.Release();
            WorldSaveResult result = await saving;

            Assert.That(result.Succeeded, Is.True, result.FailureReason);
            Assert.That(LoadScore("manual_"), Is.EqualTo(2));
        }

        [Test]
        public async System.Threading.Tasks.Task SaveManual_WriteFails_KeepsThePreviousSnapshotAndLaterSavesWork()
        {
            await GivenOpenWorldAsync();
            string previousSnapshotPath = GetSnapshotPaths("autosave_").Single();
            byte[] previousContent = File.ReadAllBytes(previousSnapshotPath);
            _liveProgress.Score = 2;
            _transaction.FailNextWrite = true;
            LogAssert.Expect(LogType.Error, new Regex("Failed to save.*Disk full", RegexOptions.Singleline));

            WorldSaveResult failed = await _manager.SaveManualAsync();
            string[] filesAfterFailure = Directory.GetFiles(Path.GetDirectoryName(previousSnapshotPath), "*.sav*");
            WorldSaveResult retried = await _manager.SaveManualAsync();

            Assert.That(failed.Succeeded, Is.False);
            Assert.That(filesAfterFailure, Is.EqualTo(new[] { previousSnapshotPath }), "The failed write left files behind.");
            Assert.That(File.ReadAllBytes(previousSnapshotPath), Is.EqualTo(previousContent));
            Assert.That(retried.Succeeded, Is.True, retried.FailureReason);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async System.Threading.Tasks.Task LeavingTheApp_FinishesItsSaveBeforeReturning(bool isPauseReportedFirst)
        {
            await GivenOpenWorldAsync();
            _liveProgress.Score = 2;

            LeaveApp(isPauseReportedFirst);

            Assert.That(_manager.IsSaving, Is.False);
            Assert.That(LoadScore("autosave_"), Is.EqualTo(2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async System.Threading.Tasks.Task LeavingTheApp_DuringABackgroundWrite_FinishesBothSavesBeforeReturning(bool isPauseReportedFirst)
        {
            await GivenOpenWorldAsync();
            _transaction.Hold();
            _manager.SaveManualAsync().Forget();
            _liveProgress.Score = 2;
            ThreadPool.QueueUserWorkItem(_ => _transaction.Release());

            LeaveApp(isPauseReportedFirst);

            Assert.That(_manager.IsSaving, Is.False);
            Assert.That(LoadScore("manual_"), Is.EqualTo(1));
            Assert.That(LoadScore("autosave_"), Is.EqualTo(2));
        }

        /// <remarks>A notification or a system dialog takes the focus while the game stays visible, so it must not freeze.</remarks>
        [Test]
        public async System.Threading.Tasks.Task FocusLossWithoutPause_SavesInTheBackground()
        {
            await GivenOpenWorldAsync();
            _liveProgress.Score = 2;
            _transaction.Hold();

            _lifecycle.FocusChangedAsync(false, CancellationToken.None).Forget();
            bool wasSavingAfterwards = _manager.IsSaving;
            _transaction.Release();
            await UniTask.WaitUntil(() => !_manager.IsSaving);

            Assert.That(wasSavingAfterwards, Is.True);
            Assert.That(LoadScore("autosave_"), Is.EqualTo(2));
        }

        [Test]
        public async System.Threading.Tasks.Task OpenWorld_DeletesOnlyTheFilesOfInterruptedWrites()
        {
            await GivenOpenWorldAsync();
            string worldId = _manager.ActiveWorldId;
            string worldPath = Path.GetDirectoryName(GetSnapshotPaths("autosave_").Single());
            string[] validPaths = Directory.GetFiles(worldPath);
            File.WriteAllBytes(Path.Combine(worldPath, "autosave_1.sav.tmp"), Array.Empty<byte>());
            File.WriteAllBytes(Path.Combine(worldPath, "autosave_2.sav.tmp.tmp"), Array.Empty<byte>());
            await _manager.CloseActiveWorldAsync();

            WorldOperationResult result = await _manager.OpenWorldAsync(worldId);

            Assert.That(result.Succeeded, Is.True, result.FailureReason);
            Assert.That(Directory.GetFiles(worldPath).Where(path => !path.EndsWith(".bak")), Is.EquivalentTo(validPaths));
        }

        [Test]
        public async System.Threading.Tasks.Task PauseWithoutFocusLoss_DuringABackgroundWrite_FinishesItBeforeReturning()
        {
            await GivenOpenWorldAsync();
            _transaction.Hold();
            _manager.SaveManualAsync().Forget();
            ThreadPool.QueueUserWorkItem(_ => _transaction.Release());

            _lifecycle.PauseChanged(true);

            Assert.That(_manager.IsSaving, Is.False);
            Assert.That(GetSnapshotPaths("manual_"), Has.Length.EqualTo(1));
        }

        [Test]
        public async System.Threading.Tasks.Task ReturningToTheApp_LetsSavesRunInTheBackgroundAgain()
        {
            await GivenOpenWorldAsync();
            _lifecycle.PauseChanged(true);
            _lifecycle.FocusChangedAsync(false, CancellationToken.None).Forget();
            _lifecycle.PauseChanged(false);
            _lifecycle.FocusChangedAsync(true, CancellationToken.None).Forget();
            _transaction.Hold();

            _manager.SaveManualAsync().Forget();

            Assert.That(_manager.IsSaving, Is.True);
        }

        private async UniTask GivenOpenWorldAsync()
        {
            await _manager.CreateWorldAsync("World");
            // The line above resumes inside the save queue, which starts no other save until it is left.
            await UniTask.Yield();
        }

        private void LeaveApp(bool isPauseReportedFirst)
        {
            if (isPauseReportedFirst)
            {
                _lifecycle.PauseChanged(true);
            }

            _lifecycle.FocusChangedAsync(false, CancellationToken.None).Forget();
            _lifecycle.PauseChanged(true);
        }

        private int LoadScore(string fileNamePrefix)
        {
            string newestSnapshotPath = GetSnapshotPaths(fileNamePrefix).Last();
            return ((Progress)_store.LoadState(STATE_ID, newestSnapshotPath)).Score;
        }

        private string[] GetSnapshotPaths(string fileNamePrefix)
        {
            return Directory.GetFiles(_storageRootPath, fileNamePrefix + "*.sav", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        [Serializable]
        private sealed class Progress
        {
            public int Score;
        }

        private sealed class HeldTransaction : IAtomicFileTransaction
        {
            private readonly IAtomicFileTransaction _transaction;
            private readonly ManualResetEventSlim _mayWrite = new(true);

            public bool FailNextWrite { get; set; }

            public HeldTransaction(IAtomicFileTransaction transaction)
            {
                _transaction = transaction;
            }

            public void Hold() => _mayWrite.Reset();
            public void Release() => _mayWrite.Set();

            public void Commit(string canonicalFilePath, Action<string> writeTemporaryFile)
            {
                _mayWrite.Wait();
                _transaction.Commit(canonicalFilePath, temporaryFilePath =>
                {
                    writeTemporaryFile(temporaryFilePath);
                    if (FailNextWrite)
                    {
                        FailNextWrite = false;
                        throw new IOException("Disk full");
                    }
                });
            }

            public void PromoteValidatedBackup(string backupFilePath, string canonicalFilePath)
            {
                _transaction.PromoteValidatedBackup(backupFilePath, canonicalFilePath);
            }
        }
    }
}
