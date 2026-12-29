using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace FakeMG.SaveLoad
{
    public interface IAsyncSaveParticipant
    {
        string ParticipantId { get; }
        // TODO: Each participant has a fixed set of dependencies, which makes it harder to reuse participants in different contexts.
        // Consider making this a method that takes the context as an argument.
        IReadOnlyCollection<string> RunsAfterParticipantIds { get; }

        /// <summary>
        /// Runs file work only through <see cref="SaveOperationContext.FileWork"/>, and awaits nothing else that needs a later
        /// frame. Otherwise a save that starts when the app is suspended stops here until the player returns.
        /// </summary>
        UniTask PrepareSaveAsync(SaveOperationContext context, CancellationToken cancellationToken);

        /// <summary>
        /// Every state of the save is now copied, so gameplay may change again. The file is not written yet, and
        /// <see cref="CompleteSaveAsync"/> still follows. A save that fails earlier skips this.
        /// </summary>
        void OnStatesCaptured();

        UniTask ApplyLoadedStateAsync(LoadOperationContext context, CancellationToken cancellationToken);

        UniTask RollBackLoadedStateAsync(LoadOperationContext context, CancellationToken cancellationToken);

        UniTask CompleteSaveAsync(SaveOperationContext context, bool didMetadataCommit, CancellationToken cancellationToken);
    }
}
