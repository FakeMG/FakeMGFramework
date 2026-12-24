using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace FakeMG.Audio.Tests
{
    public sealed class AudioChannelRegistryTests
    {
        private AudioCueEventChannelSO _pooledChannelSO;
        private AudioCueEventChannelSO _musicChannelSO;
        private AudioChannelRegistry _registry;

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _pooledChannelSO = ScriptableObject.CreateInstance<AudioCueEventChannelSO>();
            _musicChannelSO = ScriptableObject.CreateInstance<AudioCueEventChannelSO>();
            _registry = new AudioChannelRegistry(new List<AudioCueEventChannelSO> { _pooledChannelSO }, _musicChannelSO);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_pooledChannelSO);
            Object.DestroyImmediate(_musicChannelSO);
        }

        [Test]
        public void RegisteringChannels_GivesThemAPlaybackListener()
        {
            RegisterChannels();

            Assert.That(_pooledChannelSO.HasPlaybackListener, Is.True);
            Assert.That(_musicChannelSO.HasPlaybackListener, Is.True);
        }

        // AudioManager follows volume changes from Start, so stopping play mode before then tears down without them.
        [Test]
        public void TearingDownBeforeVolumeChangesAreFollowed_ReleasesTheChannels()
        {
            RegisterChannels();

            _registry.UnsubscribeFromVolumeChanges();
            _registry.UnregisterPooledChannels();
            _registry.UnregisterMusicChannel();

            Assert.That(_pooledChannelSO.HasPlaybackListener, Is.False);
            Assert.That(_musicChannelSO.HasPlaybackListener, Is.False);
        }

        #endregion

        #region Private Methods

        private void RegisterChannels()
        {
            _registry.RegisterPooledChannels((_, _, _, _, _) => AudioCueKey.Invalid, (_, _) => true, _ => true);
            _registry.RegisterMusicChannel((_, _, _, _, _) => AudioCueKey.Invalid, (_, _) => true);
        }

        #endregion
    }
}
