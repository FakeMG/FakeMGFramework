using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace FakeMG.SaveLoad
{
    /// <summary>
    /// The file work of one save. During play every piece runs on a worker thread and the save goes on in a later frame.
    /// When the operating system may suspend the app, no later frame is guaranteed, so the writes are collected instead and
    /// run together with the commit. The save then needs the main thread only once.
    /// </summary>
    public sealed class SaveFileWork
    {
        private readonly SnapshotWriteScheduler _scheduler;
        private readonly Queue<Action> _writesLeftForCommit = new();
        private Task _writeLeftRunning = Task.CompletedTask;

        public SaveFileWork(SnapshotWriteScheduler scheduler)
        {
            _scheduler = scheduler;
        }

        #region Public Methods

        /// <summary>
        /// Runs <paramref name="write"/> on a worker thread, after the writes before it and before the save commits. It may not
        /// have run yet, or still be running, when this completes, so it must only use data that no longer changes.
        /// </summary>
        public async UniTask WriteBeforeCommitAsync(Action write)
        {
            // Once one write is left for the commit, all later ones must follow it there to keep their order.
            if (_scheduler.CanWaitForFrames && _writesLeftForCommit.Count == 0)
            {
                Task running = await _scheduler.RunStepAsync(write);
                if (running.IsCompleted)
                {
                    running.GetAwaiter().GetResult();
                    return;
                }

                // The app may be suspended before it ends, so the commit waits for it instead of the main thread.
                _writeLeftRunning = running;
                write = () => running.GetAwaiter().GetResult();
            }

            _writesLeftForCommit.Enqueue(write);
        }

        /// <summary>
        /// Completes once no write of this save is running any more. A save that ends without its commit needs this, because
        /// the next save may use the same files.
        /// </summary>
        public UniTask WaitForWriteLeftRunningAsync()
        {
            return _writeLeftRunning.IsCompleted
                ? UniTask.CompletedTask
                : _scheduler.RunLastWriteAsync(() => Task.WaitAny(_writeLeftRunning));
        }

        public void Commit(Action commit)
        {
            // Removing each write lets the memory it holds be reclaimed before the later ones run.
            while (_writesLeftForCommit.Count > 0)
            {
                _writesLeftForCommit.Dequeue()();
            }

            commit();
        }

        /// <summary>Commits on a worker thread. Nothing is committed when one of the writes before it fails.</summary>
        public UniTask CommitOnWorkerAsync(Action commit)
        {
            return _scheduler.RunLastWriteAsync(() => Commit(commit));
        }

        #endregion
    }
}
