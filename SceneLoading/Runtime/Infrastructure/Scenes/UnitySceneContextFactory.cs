using UnityEngine.SceneManagement;

namespace FakeMG.SceneLoading
{
    internal static class UnitySceneContextFactory
    {
        #region Public Methods

        public static LoadedSceneContext Create(Scene scene)
        {
            if (!scene.IsValid())
                return default;

#if UNITY_6000_6_OR_NEWER
            return new LoadedSceneContext(scene.handle.GetRawData(), scene.name);
#else
            return new LoadedSceneContext((int)scene.handle, scene.name);
#endif
        }

        #endregion
    }
}
