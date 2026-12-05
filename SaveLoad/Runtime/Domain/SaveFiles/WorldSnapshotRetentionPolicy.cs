using System;
using System.Collections.Generic;
using System.Linq;

namespace FakeMG.SaveLoad
{
    public sealed class WorldSnapshotRetentionPolicy
    {
        #region Public Methods

        public IReadOnlyList<WorldSnapshotSummary> SelectExpiredSnapshots(
            IReadOnlyList<WorldSnapshotSummary> snapshots,
            SaveFileKind saveKind,
            int maximumRetainedCount)
        {
            if (maximumRetainedCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumRetainedCount));
            }

            WorldSnapshotSummary[] snapshotsOfKind = snapshots
                .Where(snapshot => snapshot.SaveKind == saveKind)
                .OrderBy(snapshot => snapshot.TimestampUtc)
                .ToArray();
            int removalCount = snapshotsOfKind.Length - maximumRetainedCount;
            if (removalCount <= 0)
            {
                return Array.Empty<WorldSnapshotSummary>();
            }

            return snapshotsOfKind.Take(removalCount).ToArray();
        }

        #endregion
    }
}
