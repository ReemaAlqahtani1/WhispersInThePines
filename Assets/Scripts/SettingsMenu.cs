
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class SettingsMenu : MonoBehaviour
{
    [Header("Settings UI")]
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle rainToggle;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Rain System")]
    [SerializeField] private GameObject rainObject;

    private const string MusicKey = "MusicVolume";
    private const string SFXKey = "SFXVolume";
    private const string RainKey = "RainEnabled";

    private const string MusicParameter = "MusicVolume";
    private const string SFXParameter = "SFXVolume";

    private void Start()
    {
        LoadSettings();

        settingsWindow.SetActive(false);

        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        rainToggle.onValueChanged.AddListener(SetRain);
    }

    // Used by the styled pause menu (PauseMenu draws its own settings
    // screen and drives these same sliders, so mixer + saving stay here).
    public float MusicVolume01
    {
        get { return musicSlider != null ? musicSlider.value / 100f : 1f; }
        set { if (musicSlider != null) musicSlider.value = Mathf.Clamp01(value) * 100f; }
    }

    public float SfxVolume01
    {
        get { return sfxSlider != null ? sfxSlider.value / 100f : 1f; }
        set { if (sfxSlider != null) sfxSlider.value = Mathf.Clamp01(value) * 100f; }
    }

    public bool RainEnabled
    {
        get { return rainToggle != null && rainToggle.isOn; }
        set { if (rainToggle != null) rainToggle.isOn = value; }
    }

    public void OpenSettings()
    {
        settingsWindow.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsWindow.SetActive(false);
    }

    private void SetMusicVolume(float value)
    {
        SetMixerVolume(MusicParameter, value);
        PlayerPrefs.SetFloat(MusicKey, value);
        PlayerPrefs.Save();
    }

    private void SetSFXVolume(float value)
    {
        SetMixerVolume(SFXParameter, value);
        PlayerPrefs.SetFloat(SFXKey, value);
        PlayerPrefs.Save();
    }

    private void SetMixerVolume(string parameter, float value)
    {
        float normalizedValue = Mathf.Clamp01(value / 100f);

        float decibels = normalizedValue <= 0.0001f
            ? -80f
            : 20f * Mathf.Log10(normalizedValue);

        audioMixer.SetFloat(parameter, decibels);
    }

    private void SetRain(bool enabled)
    {
        if (rainObject != null)
        {
            rainObject.SetActive(enabled);
        }

        PlayerPrefs.SetInt(RainKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        float musicValue = PlayerPrefs.GetFloat(MusicKey, 100f);
        float sfxValue = PlayerPrefs.GetFloat(SFXKey, 100f);

        // Rain is ON by default for new players
        bool rainEnabled = PlayerPrefs.GetInt(RainKey, 1) == 1;

        musicSlider.SetValueWithoutNotify(musicValue);
        sfxSlider.SetValueWithoutNotify(sfxValue);
        rainToggle.SetIsOnWithoutNotify(rainEnabled);

        SetMixerVolume(MusicParameter, musicValue);
        SetMixerVolume(SFXParameter, sfxValue);

        if (rainObject != null)
        {
            rainObject.SetActive(rainEnabled);
        }
    }

    private void OnDestroy()
    {
        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(SetMusicVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(SetSFXVolume);

        if (rainToggle != null)
            rainToggle.onValueChanged.RemoveListener(SetRain);
    }
}
