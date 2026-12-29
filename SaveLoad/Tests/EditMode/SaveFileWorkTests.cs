using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace FakeMG.SaveLoad.Tests
{
    public sealed class SaveFileWorkTests
    {
        private SnapshotWriteScheduler _scheduler;
        private SaveFileWork _fileWork;
        private List<string> _fileOperations;

        [SetUp]
        public void SetUp()
        {
            _scheduler = new SnapshotWriteScheduler();
            _fileWork = new SaveFileWork(_scheduler);
            _fileOperations = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            _scheduler.FinishAllWrites();
        }

        [Test]
        public async System.Threading.Tasks.Task WriteBeforeCommitAsync_DuringPlay_HasWrittenWhenItCompletes()
        {
            await _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("write"));

            Assert.That(_fileOperations, Is.EqualTo(new[] { "write" }));
        }

        [Test]
        public void WriteBeforeCommitAsync_AppMayBeSuspended_LeavesTheWritesForTheCommitInOrder()
        {
            _scheduler.StopWaitingForFrames();

            UniTask first = _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("first"));
            UniTask second = _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("second"));

            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(second.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(_fileOperations, Is.Empty);
            _fileWork.Commit(() => _fileOperations.Add("commit"));
            Assert.That(_fileOperations, Is.EqualTo(new[] { "first", "second", "commit" }));
        }

        [Test]
        public void WriteBeforeCommitAsync_AppResumesBetweenTwoWrites_KeepsTheirOrder()
        {
            _scheduler.StopWaitingForFrames();
            _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("first")).Forget();
            _scheduler.ResumeWaitingForFrames();

            _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("second")).Forget();
            _fileWork.Commit(() => _fileOperations.Add("commit"));

            Assert.That(_fileOperations, Is.EqualTo(new[] { "first", "second", "commit" }));
        }

        [Test]
        public void CommitOnWorkerAsync_EarlierWriteFails_CommitsNothing()
        {
            _scheduler.HoldForLastWrites(TimeSpan.FromSeconds(30));
            _fileWork.WriteBeforeCommitAsync(() => throw new IOException("Disk full")).Forget();

            UniTask committing = _fileWork.CommitOnWorkerAsync(() => _fileOperations.Add("commit"));

            Assert.That(() => committing.GetAwaiter().GetResult(), Throws.InstanceOf<IOException>().With.Message.EqualTo("Disk full"));
            Assert.That(_fileOperations, Is.Empty);
        }

        [Test]
        public void WriteBeforeCommitAsync_AppMayBeSuspendedWhileItRuns_LetsTheCommitWaitForIt()
        {
            using var mayFinish = new ManualResetEventSlim();
            UniTask first = _fileWork.WriteBeforeCommitAsync(() =>
            {
                mayFinish.Wait();
                _fileOperations.Add("first");
            });

            _scheduler.StopWaitingForFrames();
            _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("second")).Forget();
            UniTask committing = _fileWork.CommitOnWorkerAsync(() => _fileOperations.Add("commit"));

            Assert.That(first.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(committing.Status, Is.EqualTo(UniTaskStatus.Pending));
            mayFinish.Set();
            _scheduler.FinishAllWrites();
            Assert.That(committing.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(_fileOperations, Is.EqualTo(new[] { "first", "second", "commit" }));
        }

        [Test]
        public void CommitOnWorkerAsync_WriteThatWasStillRunningFails_CommitsNothing()
        {
            using var mayFinish = new ManualResetEventSlim();
            _fileWork.WriteBeforeCommitAsync(() =>
            {
                mayFinish.Wait();
                throw new IOException("Disk full");
            }).Forget();
            _scheduler.StopWaitingForFrames();
            _fileWork.WriteBeforeCommitAsync(() => _fileOperations.Add("second")).Forget();
            UniTask committing = _fileWork.CommitOnWorkerAsync(() => _fileOperations.Add("commit"));

            mayFinish.Set();
            _scheduler.FinishAllWrites();

            Assert.That(() => committing.GetAwaiter().GetResult(), Throws.InstanceOf<IOException>().With.Message.EqualTo("Disk full"));
            Assert.That(_fileOperations, Is.Empty);
        }
    }
}
