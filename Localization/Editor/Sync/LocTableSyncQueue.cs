using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FakeMG.Framework;
using UnityEditor;

namespace FakeMG.Localization.Editor
{
    /// <summary>Queues a table for syncing as soon as its CSV is saved, moved or deleted, and runs the queue.</summary>
    /// <remarks>
    /// The sync creates and saves assets, which Unity does not allow while it is still importing, so the work is queued and run
    /// on the next editor update. That is a one-shot update subscription rather than delayCall, which Unity does not run while
    /// the editor window is in the background. The queue is kept in <see cref="SessionState"/> because a CSV saved together
    /// with a script change is imported right before the domain reload that would otherwise drop it.
    /// </remarks>
    internal sealed class LocTableSyncQueue : AssetPostprocessor
    {
        private const string PENDING_SYNC_PATHS_KEY = "FakeMG.Localization.PendingSyncPaths";
        private const string PENDING_REMOVAL_PATHS_KEY = "FakeMG.Localization.PendingRemovalPaths";
        private const char PATH_SEPARATOR = '|';

        #region Unity Lifecycle

        [InitializeOnLoadMethod]
        private static void ResumeQueueAfterDomainReload()
        {
            if (ReadQueue(PENDING_SYNC_PATHS_KEY).Count > 0 || ReadQueue(PENDING_REMOVAL_PATHS_KEY).Count > 0)
            {
                ScheduleQueuedWork();
            }
        }

        /// <remarks>Clears the table cache on every CSV change, so inspectors re-read the file even when the sync refuses it.</remarks>
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool hasQueuedWork = AddToQueue(PENDING_SYNC_PATHS_KEY, importedAssets.Concat(movedAssets))
                                 | AddToQueue(PENDING_REMOVAL_PATHS_KEY, deletedAssets.Concat(movedFromAssetPaths));
            if (hasQueuedWork)
            {
                LocTableCache.Clear();
                ScheduleQueuedWork();
            }
        }

        #endregion

        #region Private Methods

        private static bool AddToQueue(string queueKey, IEnumerable<string> assetPaths)
        {
            List<string> tablePaths = assetPaths.Where(LocTableFile.IsTablePath).ToList();
            if (tablePaths.Count == 0)
            {
                return false;
            }

            List<string> queue = ReadQueue(queueKey);
            queue.AddRange(tablePaths.Except(queue));
            WriteQueue(queueKey, queue);
            return true;
        }

        private static void ScheduleQueuedWork()
        {
            EditorApplication.update -= RunQueuedWork;
            EditorApplication.update += RunQueuedWork;
        }

        private static void RunQueuedWork()
        {
            EditorApplication.update -= RunQueuedWork;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                // Waits for the domain reload, after which the queue resumes from SessionState.
                ScheduleQueuedWork();
                return;
            }

            RunEachQueuedPath(PENDING_REMOVAL_PATHS_KEY, LocTableSynchronizer.DeleteGeneratedAssets);
            RunEachQueuedPath(PENDING_SYNC_PATHS_KEY, SyncTableIfItExists);
        }

        /// <remarks>
        /// Each path leaves the queue before it runs, and a failure is logged and skipped, so one broken table never stops the
        /// others or loops forever. The queue is re-read for every path, because a sync can import a CSV and queue it again.
        /// </remarks>
        private static void RunEachQueuedPath(string queueKey, Action<string> work)
        {
            while (TryTakeFirstPath(queueKey, out string path))
            {
                try
                {
                    work(path);
                }
                catch (Exception exception)
                {
                    Echo.Error($"Localization sync of {path} failed: {exception}");
                }
            }
        }

        private static bool TryTakeFirstPath(string queueKey, out string path)
        {
            List<string> queue = ReadQueue(queueKey);
            path = queue.FirstOrDefault();
            if (path == null)
            {
                return false;
            }

            queue.RemoveAt(0);
            WriteQueue(queueKey, queue);
            return true;
        }

        private static void SyncTableIfItExists(string csvPath)
        {
            if (File.Exists(csvPath))
            {
                LocTableSynchronizer.SyncTable(LocTableFile.FromPath(csvPath));
            }
        }

        private static List<string> ReadQueue(string queueKey)
        {
            return SessionState.GetString(queueKey, string.Empty).Split(PATH_SEPARATOR).Where(path => path.Length > 0).ToList();
        }

        private static void WriteQueue(string queueKey, List<string> queue)
        {
            SessionState.SetString(queueKey, string.Join(PATH_SEPARATOR, queue));
        }

        #endregion
    }
}
