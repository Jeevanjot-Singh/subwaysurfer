using UnityEngine;

namespace Game.Audio
{
    /// <summary>Audio backend abstraction. The FMOD implementation drives adaptive music params;
    /// gameplay/UI only ever call this interface.</summary>
    public interface IAudioService
    {
        void PlayOneShot(string eventPath, Vector3 worldPos = default);
        void SetMusicIntensity(float intensity01);   // adaptive music tempo/layer param
        void SetBiome(string biome);                  // music transition between environments
        void StartMusic();
        void StopMusic();
    }

    public sealed class NullAudioService : IAudioService
    {
        public static readonly NullAudioService Instance = new();
        public void PlayOneShot(string eventPath, Vector3 worldPos = default) { }
        public void SetMusicIntensity(float intensity01) { }
        public void SetBiome(string biome) { }
        public void StartMusic() { }
        public void StopMusic() { }
    }

    /// <summary>
    /// FMOD Studio implementation SEAM (guarded by the FMOD define). One-shots use FMOD's
    /// 3D attributes for spatial panning (obstacle whooshes pan L/R). Adaptive music is a global
    /// parameter "Intensity" driven by player speed, plus a "Biome" labeled parameter.
    /// </summary>
    public sealed class FmodAudioService : IAudioService
    {
        private const string MusicEvent = "event:/Music/Run";

#if FMOD
        private FMOD.Studio.EventInstance _music;
#endif

        public void StartMusic()
        {
#if FMOD
            _music = FMODUnity.RuntimeManager.CreateInstance(MusicEvent);
            _music.start();
#else
            Debug.Log("[FmodAudioService] (stub) StartMusic. Define FMOD to enable.");
#endif
        }

        public void StopMusic()
        {
#if FMOD
            _music.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            _music.release();
#endif
        }

        public void SetMusicIntensity(float intensity01)
        {
#if FMOD
            _music.setParameterByName("Intensity", Mathf.Clamp01(intensity01));
#endif
        }

        public void SetBiome(string biome)
        {
#if FMOD
            _music.setParameterByNameWithLabel("Biome", biome);
#endif
        }

        public void PlayOneShot(string eventPath, Vector3 worldPos = default)
        {
#if FMOD
            if (worldPos == default) FMODUnity.RuntimeManager.PlayOneShot(eventPath);
            else FMODUnity.RuntimeManager.PlayOneShot(eventPath, worldPos);
#endif
        }
    }
}
