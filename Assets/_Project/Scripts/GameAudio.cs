using UnityEngine;

namespace CommunityHelpers
{
    /// <summary>
    /// The game's sounds and music, all in one asset: <c>Assets/Resources/GameAudio.asset</c> (swap clips there).
    /// One audio player lives across scene loads, so the music carries on from the menu into the game without
    /// restarting, and a button's click isn't cut off when that button loads the next scene.
    /// Everything follows the Settings volume (GameSettings sets AudioListener.volume).
    /// Who plays what: KidButton3D (button press, volume + / −), RoboHighFive (high five), PlayCard (card pickup),
    /// CardGame (correct, lane done, wrong, fanfare; its own Inspector slots override these when set),
    /// Goldfish (jump and splash, from the bowl's own 3D AudioSource).
    /// </summary>
    [CreateAssetMenu(menuName = "Community Helpers/Game Audio", fileName = "GameAudio")]
    public class GameAudio : ScriptableObject
    {
        private const string ResourcePath = "GameAudio";

        [Header("Music (loops in every scene)")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        [Header("Menu")]
        [Tooltip("Every 3D button, unless the button picks another sound.")]
        public AudioClip buttonPress;
        public AudioClip volumeUp;
        public AudioClip volumeDown;
        public AudioClip highFive;

        [Header("Card game")]
        public AudioClip cardPickup;
        [Range(0f, 1f)] public float cardPickupVolume = 0.8f;
        public AudioClip correct;
        public AudioClip laneDone;
        public AudioClip wrong;
        public AudioClip fanfare;

        [Header("Bubbles the goldfish (made by Tools/make_fish_sounds.py; played from the bowl, in 3D)")]
        public AudioClip fishJump;
        public AudioClip fishSplash;
        [Range(0f, 1f)] public float fishVolume = 0.8f;

        private static GameAudio _clips;
        private static AudioSource _sfx, _music;

        /// <summary>The clips. Never null: if the asset is missing, it's an empty set (nothing plays).</summary>
        public static GameAudio Clips
        {
            get
            {
                if (_clips == null)
                {
                    _clips = Resources.Load<GameAudio>(ResourcePath);
                    if (_clips == null)
                    {
                        Debug.LogWarning($"[GameAudio] No Resources/{ResourcePath}.asset: the game is silent.");
                        _clips = CreateInstance<GameAudio>();
                    }
                }
                return _clips;
            }
        }

        /// <summary>Plays a 2D sound that keeps going through a scene load. Null plays nothing.</summary>
        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            EnsurePlayer();
            _sfx.PlayOneShot(clip, volume);
        }

        // Statics survive play mode when domain reload is off: start clean every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _clips = null;
            _sfx = _music = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartMusic()
        {
            var clips = Clips;
            if (clips.music == null) return;
            EnsurePlayer();
            _music.clip = clips.music;
            _music.volume = clips.musicVolume;
            _music.Play();
        }

        private static void EnsurePlayer()
        {
            if (_sfx != null) return;
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            _sfx = go.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _music = go.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.priority = 0; // never cut the music for a sound effect
        }
    }
}
