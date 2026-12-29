using System;
using System.Collections.Generic;
using System.IO;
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
        public void ReadAsync_AppMayBeSuspended_ReturnsTheResultWithoutAnotherFrame()
        {
            _scheduler.StopWaitingForFrames();

            UniTask<int> reading = _fileWork.ReadAsync(() => 7);

            Assert.That(reading.Status, Is.EqualTo(UniTaskStatus.Succeeded));
            Assert.That(reading.GetAwaiter().GetResult(), Is.EqualTo(7));
        }
    }
}
