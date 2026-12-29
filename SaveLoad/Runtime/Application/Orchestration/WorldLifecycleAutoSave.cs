using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using FakeMG.Framework;

namespace FakeMG.SaveLoad
{
    public sealed class WorldLifecycleAutoSave
    {
        // Android reports the app as not responding when a pause blocks for about 5 seconds.
        private static readonly TimeSpan _pauseHoldLimit = TimeSpan.FromSeconds(2);

        private readonly IWorldAutoSaveRequester _requester;
        private readonly WorldSaveConfiguration _configuration;
        private readonly AutoSaveGate _gate;
        private readonly SnapshotWriteScheduler _writeScheduler;
        private bool _isFocused = true;
        private bool _isPaused;

        /// <summary>Whether focus loss or quit would save: only with autosave on, a world open, and autosave not suspended.</summary>
        public bool CanFlush => _configuration.IsAutoSaveEnabled && _requester.HasActiveWorld && !_gate.IsSuspended;

        #region Public Methods

        public WorldLifecycleAutoSave(IWorldAutoSaveRequester requester, WorldSaveConfiguration configuration, AutoSaveGate gate,
            SnapshotWriteScheduler writeScheduler)
        {
            _requester = requester;
            _configuration = configuration;
            _gate = gate;
            _writeScheduler = writeScheduler;
        }

        public UniTask FocusChangedAsync(bool isFocused, CancellationToken cancellationToken)
        {
            _isFocused = isFocused;
            UpdateWriteScheduling();
            return isFocused || !CanFlush ? UniTask.CompletedTask : FlushAsync("application focus loss", cancellationToken);
        }

        /// <remarks>Platforms differ in whether they report the pause or the focus loss first, so either one counts.</remarks>
        public void PauseChanged(bool isPaused)
        {
            _isPaused = isPaused;
            UpdateWriteScheduling();
        }

        /// <summary>Finishes any snapshot that is still being written. The app is closing and will not run another frame.</summary>
        public void FinishBeforeQuit()
        {
            _writeScheduler.FinishAllWrites();
        }

        public async UniTask FlushAsync(string lifecycleReason, CancellationToken cancellationToken)
        {
            using var flushLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                UniTask<WorldSaveResult> saveTask = _requester.TriggerAutoSaveAsync(flushLifetime.Token).Preserve();
                UniTask timeoutTask = UniTask.Delay(TimeSpan.FromSeconds(_configuration.FlushTimeoutSeconds),
                    DelayType.UnscaledDeltaTime, PlayerLoopTiming.Update, flushLifetime.Token);
                (bool didSaveComplete, WorldSaveResult result) = await UniTask.WhenAny(saveTask, timeoutTask);
                if (!didSaveComplete)
                {
                    Echo.Error($"World autosave exceeded {_configuration.FlushTimeoutSeconds} seconds during {lifecycleReason}.");
                }
                else if (!result.Succeeded)
                {
                    Echo.Error($"World autosave failed during {lifecycleReason}: {result.FailureReason}");
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                Echo.Log($"World autosave during {lifecycleReason} was cancelled during teardown.");
            }
            catch (Exception exception)
            {
                Echo.Error($"World autosave failed during {lifecycleReason}: {exception}");
            }
            finally
            {
                flushLifetime.Cancel();
            }
        }

        #endregion

        #region Private Methods

        private void UpdateWriteScheduling()
        {
            if (_isFocused && !_isPaused)
            {
                _writeScheduler.ResumeWaitingForFrames();
            }
            else if (_isPaused)
            {
                // The app may be closed at any moment from here on, so get the save on the disk first if it is quick enough.
                _writeScheduler.HoldForLastWrites(_pauseHoldLimit);
            }
            else
            {
                _writeScheduler.StopWaitingForFrames();
            }
        }

        #endregion
    }
}
