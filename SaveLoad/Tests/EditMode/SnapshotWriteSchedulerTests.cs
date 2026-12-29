using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;

namespace FakeMG.SaveLoad.Tests
{
    /// <summary>The synchronous tests run no frame, exactly like an app that the operating system has suspended.</summary>
    public sealed class SnapshotWriteSchedulerTests
    {
        private static readonly TimeSpan _generousLimit = TimeSpan.FromSeconds(30);

        private SnapshotWriteScheduler _scheduler;
        private ManualResetEventSlim _writeMayFinish;

        [SetUp]
        public void SetUp()
        {
            _scheduler = new SnapshotWriteScheduler();
            _writeMayFinish = new ManualResetEventSlim();
        }

        [TearDown]
        public void TearDown()
        {
            _writeMayFinish.Set();
            _scheduler.FinishAllWrites();
            _writeMayFinish.Dispose();
        }

        [TestCase(false)]
        [TestCase(true)]
        public async System.Threading.Tasks.Task DuringPlay_WorkRunsOnAWorkerAndCompletesOnTheCallingThread(bool isLastWrite)
        {
            int callingThreadId = Thread.CurrentThread.ManagedThreadId;
            int workingThreadId = 0;

            await Run(isLastWrite, () => workingThreadId = Thread.CurrentThread.ManagedThreadId);

            Assert.That(workingThreadId, Is.Not.Zero.And.Not.EqualTo(callingThreadId));
            Assert.That(Thread.CurrentThread.ManagedThreadId, Is.EqualTo(callingThreadId));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async System.Threading.Tasks.Task DuringPlay_WorkFails_ThrowsTheOriginalException(bool isLastWrite)
        {
            Exception failure = null;
            try
            {
                await Run(isLastWrite, () => throw new IOException("Disk full"));
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            Assert.That(failure, Is.InstanceOf<IOException>().With.Message.EqualTo("Disk full"));
        }

        /// <remarks>Regression: leaving the app blocked it for as long as a running step took, which was 7 seconds on a phone.</remarks>
        [Test]
        public void StopWaitingForFrames_StepStillRunning_BringsTheSaveToItsLastWriteWithoutWaitingForTheStep()
        {
            System.Threading.Tasks.Task step = null;
            bool didReachLastWrite = false;
            SaveAsync().Forget();
            async UniTaskVoid SaveAsync()
            {
                step = await _scheduler.RunStepAsync(() => _writeMayFinish.Wait());
                await _scheduler.RunStepAsync(() => { });
                didReachLastWrite = true;
            }

            _scheduler.StopWaitingForFrames();

            Assert.That(didReachLastWrite, Is.True);
            Assert.That(step.IsCompleted, Is.False);
        }

        [Test]
        public void StopWaitingForFrames_LastWriteStillRunning_DoesNotBlock()
        {
            UniTask writing = _scheduler.RunLastWriteAsync(() => _writeMayFinish.Wait());

            _scheduler.StopWaitingForFrames();

            Assert.That(writing.Status, Is.EqualTo(UniTaskStatus.Pending));
        }

        [Test]
        public void RunLastWriteAsync_FramesStopped_FinishesWithoutAnotherFrame()
        {
            using var didWrite = new ManualResetEventSlim();
            _scheduler.StopWaitingForFrames();

            _scheduler.RunLastWriteAsync(didWrite.Set).Forget();

            Assert.That(didWrite.Wait(_generousLimit), Is.True);
        }

        [Test]
        public void HoldForLastWrites_WriteWithinTheLimit_FinishesItAndWhatFollowsBeforeReturning()
        {
            bool didFinishSave = false;
            SaveAsync().Forget();
            async UniTaskVoid SaveAsync()
            {
                await _scheduler.RunLastWriteAsync(() => _writeMayFinish.Wait());
                didFinishSave = true;
            }

            ThreadPool.QueueUserWorkItem(_ => _writeMayFinish.Set());

            _scheduler.HoldForLastWrites(_generousLimit);

            Assert.That(didFinishSave, Is.True);
        }

        [Test]
        public async System.Threading.Tasks.Task HoldForLastWrites_WriteTakesLonger_ReturnsAndLetsItFinishLater()
        {
            UniTask writing = _scheduler.RunLastWriteAsync(() => _writeMayFinish.Wait());

            _scheduler.HoldForLastWrites(TimeSpan.FromMilliseconds(50));

            Assert.That(writing.Status, Is.EqualTo(UniTaskStatus.Pending));
            _writeMayFinish.Set();
            _scheduler.ResumeWaitingForFrames();
            await writing;
        }

        [Test]
        public void FinishAllWrites_AfterTheHoldLimitPassed_StillWaitsForTheWrite()
        {
            UniTask writing = _scheduler.RunLastWriteAsync(() => _writeMayFinish.Wait());
            _scheduler.HoldForLastWrites(TimeSpan.Zero);
            ThreadPool.QueueUserWorkItem(_ => _writeMayFinish.Set());

            _scheduler.FinishAllWrites();

            Assert.That(writing.Status, Is.EqualTo(UniTaskStatus.Succeeded));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResumeWaitingForFrames_LaterWork_DoesNotBlock(bool isLastWrite)
        {
            _scheduler.HoldForLastWrites(_generousLimit);
            _scheduler.ResumeWaitingForFrames();

            UniTask working = Run(isLastWrite, () => _writeMayFinish.Wait());

            Assert.That(working.Status, Is.EqualTo(UniTaskStatus.Pending));
        }

        private async UniTask Run(bool isLastWrite, Action work)
        {
            if (isLastWrite)
            {
                await _scheduler.RunLastWriteAsync(work);
                return;
            }

            System.Threading.Tasks.Task step = await _scheduler.RunStepAsync(work);
            step.GetAwaiter().GetResult();
        }
    }
}
