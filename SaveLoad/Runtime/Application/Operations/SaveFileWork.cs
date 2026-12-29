using System;
using System.Collections.Generic;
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

        public SaveFileWork(SnapshotWriteScheduler scheduler)
        {
            _scheduler = scheduler;
        }

        #region Public Methods

        /// <summary>Completes on the main thread. Keep the read short, because it blocks when no later frame is guaranteed.</summary>
        public async UniTask<T> ReadAsync<T>(Func<T> read)
        {
            T result = default;
            await _scheduler.RunStepAsync(() => result = read());
            return result;
        }

        /// <summary>
        /// Runs <paramref name="write"/> on a worker thread, after the writes before it and before the save commits. It may not
        /// have run yet when this completes, so it must only use data that no longer changes.
        /// </summary>
        public UniTask WriteBeforeCommitAsync(Action write)
        {
            // Once one write is left for the commit, all later ones must follow it there to keep their order.
            if (_scheduler.CanWaitForFrames && _writesLeftForCommit.Count == 0)
            {
                return _scheduler.RunStepAsync(write);
            }

            _writesLeftForCommit.Enqueue(write);
            return UniTask.CompletedTask;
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
