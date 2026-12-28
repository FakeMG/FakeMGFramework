using System;
using Cysharp.Threading.Tasks;

namespace FakeMG.SceneTransition
{
    public interface ISceneTransition
    {
        UniTask PlayTransitionAsync(Action process);

        UniTask PlayTransitionAsync(Func<UniTask> processTask);

        /// <param name="processTask">Gets the progress to report, from 0 to 1, for transitions that show it.</param>
        UniTask PlayTransitionAsync(Func<IProgress<float>, UniTask> processTask);
    }
}
