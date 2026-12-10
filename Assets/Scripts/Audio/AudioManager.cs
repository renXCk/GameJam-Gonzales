using UnityEngine;

namespace RudolphGame
{
    public enum SfxId
    {
        Jump,
        Land,
        Bell,
        Checkpoint,
        Caught,
        Win,
        Click,
        Countdown,
        Go,
        Stumble,
        Splash,
        SantaLaugh,
        SnowFall,
        Slide,
        Steam,
        Throw,
        Thud,
        Whip
    }

    public enum MusicTrack
    {
        None,
        Menu,
        Chase
    }

    /// <summary>
    /// Persistent (DontDestroyOnLoad) audio service. Creates itself on first use, generates the
    /// procedural clips once, and applies the music / SFX volume settings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        private static bool applicationQuitting;

        private const int SfxVoices = 6;
        private const float MusicBaseVolume = 0.55f;
        private const float HeartbeatBaseVolume = 0.9f;

        private AudioSource musicSource;
        private AudioSource heartbeatSource;
        private AudioSource[] sfxSources;
        private int nextSfxVoice;

        private AudioClip[] sfxClips;
        private AudioClip menuMusic;
        private AudioClip chaseMusic;
        private MusicTrack currentTrack = MusicTrack.None;
        private float dangerLevel;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null && !applicationQuitting)
                {
                    var go = new GameObject("AudioManager");
                    instance = go.AddComponent<AudioManager>();
                }
                return instance;
            }
        }

        /// <summary>Safe shortcut: plays a sound effect if audio is available.</summary>
        public static void Play(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            if (applicationQuitting) return;
            Instance.PlaySfx(id, volumeScale, pitch);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            Application.quitting += HandleQuitting;

            musicSource = CreateSource("Music", true);
            heartbeatSource = CreateSource("Heartbeat", true);
            sfxSources = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++) sfxSources[i] = CreateSource("Sfx" + i, false);

            GenerateClips();
            heartbeatSource.clip = ProceduralAudio.CreateHeartbeatLoop();
            heartbeatSource.volume = 0f;

            SettingsManager.EnsureLoaded();
            SettingsManager.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                SettingsManager.Changed -= ApplyVolumes;
                Application.quitting -= HandleQuitting;
                instance = null;
            }
        }

        private static void HandleQuitting() => applicationQuitting = true;

        // Supports "Enter Play Mode" without a domain reload: static state is reset explicitly.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            applicationQuitting = false;
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            return source;
        }

        private void GenerateClips()
        {
            var ids = (SfxId[])System.Enum.GetValues(typeof(SfxId));
            sfxClips = new AudioClip[ids.Length];
            foreach (SfxId id in ids) sfxClips[(int)id] = ProceduralAudio.CreateSfx(id);
            menuMusic = ProceduralAudio.CreateMenuMusic();
            chaseMusic = ProceduralAudio.CreateChaseMusic();
        }

        public void PlayMusic(MusicTrack track)
        {
            if (track == currentTrack && musicSource.isPlaying) return;
            currentTrack = track;
            SetDanger(0f);
            musicSource.Stop();
            musicSource.pitch = 1f;
            musicSource.clip = track == MusicTrack.Menu ? menuMusic : track == MusicTrack.Chase ? chaseMusic : null;
            if (musicSource.clip != null) musicSource.Play();
        }

        public void PlaySfx(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            int index = (int)id;
            if (sfxClips == null || index < 0 || index >= sfxClips.Length || sfxClips[index] == null) return;
            AudioSource source = sfxSources[nextSfxVoice];
            nextSfxVoice = (nextSfxVoice + 1) % sfxSources.Length;
            source.pitch = pitch;
            source.volume = SettingsManager.SfxVolume * Mathf.Clamp01(volumeScale);
            source.clip = sfxClips[index];
            source.Play();
        }

        /// <summary>0 = Santa far away, 1 = about to be caught. Drives the heartbeat layer and music pitch.</summary>
        public void SetDanger(float danger01)
        {
            dangerLevel = Mathf.Clamp01(danger01);
            if (heartbeatSource == null) return;
            float heartbeatAmount = Mathf.InverseLerp(0.35f, 1f, dangerLevel);
            heartbeatSource.volume = heartbeatAmount * HeartbeatBaseVolume * SettingsManager.SfxVolume;
            heartbeatSource.pitch = Mathf.Lerp(0.9f, 1.45f, heartbeatAmount);
            if (heartbeatAmount > 0.001f)
            {
                if (!heartbeatSource.isPlaying) heartbeatSource.Play();
            }
            else if (heartbeatSource.isPlaying)
            {
                heartbeatSource.Stop();
            }
            if (currentTrack == MusicTrack.Chase)
                musicSource.pitch = 1f + heartbeatAmount * 0.06f;
        }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = MusicBaseVolume * SettingsManager.MusicVolume;
            SetDanger(dangerLevel);
        }
    }
}
