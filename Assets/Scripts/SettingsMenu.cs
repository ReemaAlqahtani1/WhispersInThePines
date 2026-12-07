
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

public class SettingsMenu : MonoBehaviour
{
    [Header("Settings UI")]
    [SerializeField] private GameObject settingsWindow;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle rainToggle;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Rain System (Optional)")]
    [SerializeField] private GameObject rainObject;

    private const string MusicKey = "MusicVolume";
    private const string SFXKey = "SFXVolume";
    private const string RainKey = "RainEnabled";

    private const string MusicParameter = "MusicVolume";
    private const string SFXParameter = "SFXVolume";

    private bool isSettingsOpen;

    private void Start()
    {
        LoadSettings();

        settingsWindow.SetActive(false);
        isSettingsOpen = false;

        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        rainToggle.onValueChanged.AddListener(SetRain);
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ToggleSettings();
        }
    }

    private void ToggleSettings()
    {
        isSettingsOpen = !isSettingsOpen;
        settingsWindow.SetActive(isSettingsOpen);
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
