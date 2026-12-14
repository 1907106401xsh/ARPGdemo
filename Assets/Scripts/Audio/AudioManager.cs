using UnityEngine;

namespace TinySwordsARPG.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Clips")]
        [SerializeField] private AudioClip bgmLoop;
        [SerializeField] private AudioClip sfxSlash;
        [SerializeField] private AudioClip sfxHeavySlash;
        [SerializeField] private AudioClip sfxHit;
        [SerializeField] private AudioClip sfxParry;
        [SerializeField] private AudioClip sfxDash;
        [SerializeField] private AudioClip sfxArrow;
        [SerializeField] private AudioClip sfxExplosion;
        [SerializeField] private AudioClip sfxHeal;
        [SerializeField] private AudioClip sfxPickupGold;
        [SerializeField] private AudioClip sfxPickupMeat;
        [SerializeField] private AudioClip sfxLevelUp;
        [SerializeField] private AudioClip sfxWaveHorn;
        [SerializeField] private AudioClip sfxVictory;
        [SerializeField] private AudioClip sfxDefeat;
        [SerializeField] private AudioClip sfxUIClick;

        private const string PrefMusicVol = "TinySwords_MusicVol";
        private const string PrefSfxVol = "TinySwords_SfxVol";

        public static float MusicVolume { get; private set; } = 0.65f;
        public static float SfxVolume { get; private set; } = 0.85f;

        private AudioSource _bgmSource;
        private AudioSource[] _sfxPool;
        private int _sfxIndex;
        private bool _isDucked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            MusicVolume = PlayerPrefs.GetFloat(PrefMusicVol, 0.65f);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.85f);

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;

            _sfxPool = new AudioSource[10];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                _sfxPool[i] = src;
            }

            ApplyMusicVolume();
        }

        private void Start()
        {
            if (bgmLoop != null)
            {
                _bgmSource.clip = bgmLoop;
                _bgmSource.Play();
            }
        }

        public void ConfigureClips(
            AudioClip bgm, AudioClip slash, AudioClip heavySlash, AudioClip hit,
            AudioClip parry, AudioClip dash, AudioClip arrow, AudioClip explosion,
            AudioClip heal, AudioClip pickupGold, AudioClip pickupMeat, AudioClip levelUp,
            AudioClip waveHorn, AudioClip victory, AudioClip defeat, AudioClip uiClick)
        {
            bgmLoop = bgm;
            sfxSlash = slash;
            sfxHeavySlash = heavySlash;
            sfxHit = hit;
            sfxParry = parry;
            sfxDash = dash;
            sfxArrow = arrow;
            sfxExplosion = explosion;
            sfxHeal = heal;
            sfxPickupGold = pickupGold;
            sfxPickupMeat = pickupMeat;
            sfxLevelUp = levelUp;
            sfxWaveHorn = waveHorn;
            sfxVictory = victory;
            sfxDefeat = defeat;
            sfxUIClick = uiClick;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMusicVol, MusicVolume);
            ApplyMusicVolume();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        }

        public void SetPausedDucking(bool ducked)
        {
            _isDucked = ducked;
            ApplyMusicVolume();
        }

        private void ApplyMusicVolume()
        {
            if (_bgmSource == null) return;
            float duckFactor = _isDucked ? 0.48f : 1f; // ~ -6 dB when paused
            _bgmSource.volume = MusicVolume * 0.42f * duckFactor;
        }

        public void PlaySlash(float volumeScale = 1f) => PlaySfx(sfxSlash, volumeScale, 0.08f);
        public void PlayHeavySlash(float volumeScale = 1f) => PlaySfx(sfxHeavySlash, volumeScale, 0.07f);
        public void PlayHit(float volumeScale = 1f) => PlaySfx(sfxHit, volumeScale, 0.1f);
        public void PlayParry(float volumeScale = 1f) => PlaySfx(sfxParry, volumeScale, 0.04f);
        public void PlayDash(float volumeScale = 0.85f) => PlaySfx(sfxDash, volumeScale, 0.08f);
        public void PlayArrow(float volumeScale = 0.9f) => PlaySfx(sfxArrow, volumeScale, 0.08f);
        public void PlayExplosion(float volumeScale = 1f) => PlaySfx(sfxExplosion, volumeScale, 0.08f);
        public void PlayHeal(float volumeScale = 0.9f) => PlaySfx(sfxHeal, volumeScale, 0.05f);
        public void PlayPickupGold(float volumeScale = 0.9f) => PlaySfx(sfxPickupGold, volumeScale, 0.08f);
        public void PlayPickupMeat(float volumeScale = 0.95f) => PlaySfx(sfxPickupMeat, volumeScale, 0.06f);
        public void PlayLevelUp() => PlaySfx(sfxLevelUp, 1f, 0f);
        public void PlayWaveHorn() => PlaySfx(sfxWaveHorn, 0.9f, 0.02f);
        public void PlayVictory() => PlaySfx(sfxVictory, 1f, 0f);
        public void PlayDefeat() => PlaySfx(sfxDefeat, 1f, 0f);
        public void PlayUIClick(float volumeScale = 0.8f) => PlaySfx(sfxUIClick, volumeScale, 0.04f);

        private void PlaySfx(AudioClip clip, float volumeScale, float pitchVariance)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0) return;
            AudioSource src = _sfxPool[_sfxIndex];
            _sfxIndex = (_sfxIndex + 1) % _sfxPool.Length;

            src.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
            src.volume = Mathf.Clamp01(SfxVolume * volumeScale);
            src.PlayOneShot(clip);
        }
    }
}
