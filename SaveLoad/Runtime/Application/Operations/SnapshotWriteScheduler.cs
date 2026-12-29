using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// Runs the file work of world snapshots on worker threads. A save normally continues in a later frame, but once the
    /// operating system may suspend the app nothing guarantees another frame, so a save must then reach its last write
    /// within the current call, without waiting for the work before it. Worker threads keep running after the frames stop.
    /// Use this from the main thread.
    /// </summary>
    public sealed class SnapshotWriteScheduler
    {
        private readonly List<BackgroundWork> _runningWork = new();
        private readonly Stopwatch _timeSinceHoldStarted = new();
        private TimeSpan _holdLimit;

        public bool CanWaitForFrames { get; private set; } = true;

        #region Public Methods

        /// <summary>
        /// Runs work that the save still has to follow up on the main thread. Completes there once the work is done, or as
        /// soon as nothing guarantees another frame. The result is the work itself, which may still be running then. It
        /// holds the exception that <paramref name="step"/> threw, if any.
        /// </summary>
        public UniTask<Task> RunStepAsync(Action step)
        {
            return StartOnWorker(step, isLastWrite: false);
        }

        /// <summary>
        /// Runs the write that makes the save valid on disk. It always runs on a worker, so it finishes even when the app
        /// stops running frames. Completes on the main thread once the write is done, with the exception that it threw, if any.
        /// </summary>
        public async UniTask RunLastWriteAsync(Action write)
        {
            Task worker = await StartOnWorker(write, isLastWrite: true);
            worker.GetAwaiter().GetResult();
        }

        /// <summary>Brings a running save to its last write before returning, and makes later saves do the same.</summary>
        public void StopWaitingForFrames()
        {
            CanWaitForFrames = false;
            CompleteWhatCannotWait();
        }

        /// <summary>
        /// Like <see cref="StopWaitingForFrames"/>, and also blocks until the last writes are done, for at most
        /// <paramref name="limit"/> in total until <see cref="ResumeWaitingForFrames"/>. A write that takes longer goes on.
        /// </summary>
        public void HoldForLastWrites(TimeSpan limit)
        {
            if (!_timeSinceHoldStarted.IsRunning)
            {
                _holdLimit = limit;
                _timeSinceHoldStarted.Start();
            }

            StopWaitingForFrames();
        }

        /// <summary>Blocks until every write is done, however long it takes.</summary>
        public void FinishAllWrites()
        {
            _holdLimit = Timeout.InfiniteTimeSpan;
            _timeSinceHoldStarted.Start();
            StopWaitingForFrames();
        }

        public void ResumeWaitingForFrames()
        {
            CanWaitForFrames = true;
            _timeSinceHoldStarted.Reset();
        }

        #endregion

        #region Private Methods

        private UniTask<Task> StartOnWorker(Action action, bool isLastWrite)
        {
            var work = new BackgroundWork(Task.Run(action), isLastWrite);
            _runningWork.Add(work);
            CompleteInLaterFrameAsync(work).Forget();
            if (!CanWaitForFrames)
            {
                CompleteWhatCannotWait();
            }

            return work.Completion.Task;
        }

        private async UniTaskVoid CompleteInLaterFrameAsync(BackgroundWork work)
        {
            await UniTask.WaitUntil(() => work.Worker.IsCompleted);
            Complete(work);
        }

        private void CompleteWhatCannotWait()
        {
            int index = 0;
            while (index < _runningWork.Count)
            {
                BackgroundWork work = _runningWork[index];
                if (!work.IsLastWrite || WaitForWorker(work))
                {
                    // Lets the save behind it go on right here, which can start and finish other work.
                    Complete(work);
                    index = 0;
                }
                else
                {
                    index++;
                }
            }
        }

        private bool WaitForWorker(BackgroundWork work)
        {
            // Unlike Wait, this does not throw. The save that is waiting for the work gets a failure from its result.
            return Task.WaitAny(new[] { work.Worker }, GetRemainingHold()) >= 0;
        }

        private TimeSpan GetRemainingHold()
        {
            if (!_timeSinceHoldStarted.IsRunning)
            {
                return TimeSpan.Zero;
            }

            if (_holdLimit == Timeout.InfiniteTimeSpan)
            {
                return Timeout.InfiniteTimeSpan;
            }

            TimeSpan remaining = _holdLimit - _timeSinceHoldStarted.Elapsed;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        private void Complete(BackgroundWork work)
        {
            if (_runningWork.Remove(work))
            {
                work.Completion.TrySetResult(work.Worker);
            }
        }

        private sealed class BackgroundWork
        {
            public Task Worker { get; }
            public bool IsLastWrite { get; }
            public UniTaskCompletionSource<Task> Completion { get; } = new();

            public BackgroundWork(Task worker, bool isLastWrite)
            {
                Worker = worker;
                IsLastWrite = isLastWrite;
            }
        }

        #endregion
    }
}
