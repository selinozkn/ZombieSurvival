using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioMixer mainMixer;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    private const string BGM_KEY = "BGMVol";
    private const string SFX_KEY = "SFXVol";
    private const string LAST_BGM_VOL_KEY = "LastNonZeroBGMVol";
    private const string LAST_SFX_VOL_KEY = "LastNonZeroSFXVol";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        float savedBGM = PlayerPrefs.GetFloat(BGM_KEY, 0.75f);
        float savedSFX = PlayerPrefs.GetFloat(SFX_KEY, 0.75f);

        SetBGMVolume(savedBGM);
        SetSFXVolume(savedSFX);

        if (bgmSource != null && !bgmSource.isPlaying && bgmSource.clip != null)
        {
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }

    public float GetSavedBGMVolume() => PlayerPrefs.GetFloat(BGM_KEY, 0.75f);
    public float GetSavedSFXVolume() => PlayerPrefs.GetFloat(SFX_KEY, 0.75f);

    public void SetBGMVolume(float sliderValue)
    {
        float clamped = Mathf.Clamp01(sliderValue);
        float dB = Mathf.Log10(Mathf.Max(clamped, 0.0001f)) * 20f;

        if (mainMixer != null)
        {
            mainMixer.SetFloat(BGM_KEY, dB);
        }

        if (bgmSource != null)
        {
            bgmSource.volume = clamped;
        }

        if (clamped > 0.001f)
        {
            PlayerPrefs.SetFloat(LAST_BGM_VOL_KEY, clamped);
        }

        PlayerPrefs.SetFloat(BGM_KEY, clamped);
        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float sliderValue)
    {
        float clamped = Mathf.Clamp01(sliderValue);
        float dB = Mathf.Log10(Mathf.Max(clamped, 0.0001f)) * 20f;

        if (mainMixer != null)
        {
            mainMixer.SetFloat(SFX_KEY, dB);
        }

        if (sfxSource != null)
        {
            sfxSource.volume = clamped;
        }

        if (clamped > 0.001f)
        {
            PlayerPrefs.SetFloat(LAST_SFX_VOL_KEY, clamped);
        }

        PlayerPrefs.SetFloat(SFX_KEY, clamped);
        PlayerPrefs.Save();
    }

    public void PlaySFX(AudioClip clip)
    {
        PlaySFX(clip, 1f);
    }

    public void PlaySFX(AudioClip clip, float volumeScale)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
    }
}