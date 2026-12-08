using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

// #9 Music. One object in the scene plays the right track for each moment:
//   explore (forest ambience + low music) -> enemy appears (stinger)
//   -> chase (quieter while it follows, louder in the final stretch) -> ending.
// Nothing to call from other scripts: it watches the intro, the enemy and the ending.
public class MusicManager : MonoBehaviour
{
    [Header("Tracks (leave any empty to skip it)")]
    [SerializeField] private AudioClip forestAmbience;   // Cursed Forest Soundscape
    [SerializeField] private AudioClip forestMusic;      // Descent
    [SerializeField] private AudioClip enemyStinger;     // Distant Screams (stinger)
    [SerializeField] private AudioClip chaseMusic;       // Distant Screams (track)
    [SerializeField] private AudioClip endingMusic;      // Dark Jazz
    [SerializeField] private AudioClip titleMusic;       // start screen

    [Header("Volumes")]
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float forestMusicVolume = 0.3f;
    [SerializeField, Range(0f, 1f)] private float stingerVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float chaseStalkVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] private float chaseFinalVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float endingVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float titleVolume = 0.5f;
    [SerializeField] private float fadeSeconds = 2f;

    [Header("Links")]
    [Tooltip("The Music group of the Audio Mixer, so the Music slider in Settings controls it.")]
    [SerializeField] private AudioMixerGroup musicGroup;
    [SerializeField] private EnemyAI enemy;

    private enum Mood { Silent, Title, Explore, Chase, Ending }

    private CarClueInteraction clues;
    private CassetteInteraction cassette;
    private Mood mood = Mood.Silent;

    private AudioSource ambience, music, stinger;
    private Coroutine musicFade, ambienceFade;
    private bool wasStaring;

    private void Awake()
    {
        ambience = MakeSource("Ambience", true);
        music = MakeSource("Music", true);
        stinger = MakeSource("Stinger", false);
        if (enemy == null) enemy = FindFirstObjectByType<EnemyAI>();
        clues = FindFirstObjectByType<CarClueInteraction>();
        cassette = FindFirstObjectByType<CassetteInteraction>();
    }

    private AudioSource MakeSource(string name, bool loop)
    {
        AudioSource s = new GameObject(name).AddComponent<AudioSource>();
        s.transform.SetParent(transform, false);
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;   // 2D: same volume everywhere
        s.volume = 0f;
        s.outputAudioMixerGroup = musicGroup;
        return s;
    }

    private void Update()
    {
        Mood next = PickMood();
        if (next != mood) Switch(next);

        // Louder chase in the final stretch.
        if (mood == Mood.Chase && musicFade == null && music.clip == chaseMusic)
        {
            float target = (enemy != null && enemy.IsStalking) ? chaseStalkVolume : chaseFinalVolume;
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.3f);
        }

        // One stinger each time the enemy appears and stares.
        bool staring = enemy != null && enemy.IsStaring;
        if (staring && !wasStaring && enemyStinger != null)
            stinger.PlayOneShot(enemyStinger, stingerVolume);
        wasStaring = staring;
    }

    private Mood PickMood()
    {
        if (StartScreen.Showing) return Mood.Title;
        if (IntroSequence.IsPlaying) return Mood.Silent;
        // Quiet while a recording plays (phone video, cassette tape).
        if (clues != null && clues.RecordingPlaying) return Mood.Silent;
        if (cassette != null && cassette.TapePlaying) return Mood.Silent;
        if (HudStyle.SuppressEnding) return Mood.Ending;
        if (enemy != null && enemy.InEscapeChase && !enemy.IsStaring) return Mood.Chase;
        return Mood.Explore;
    }

    private void Switch(Mood next)
    {
        mood = next;
        switch (next)
        {
            case Mood.Silent:
                FadeMusic(null, 0f);
                FadeAmbience(0f);
                break;
            case Mood.Title:
                FadeMusic(titleMusic, titleVolume);
                break;
            case Mood.Explore:
                FadeMusic(forestMusic, forestMusicVolume);
                FadeAmbience(ambienceVolume);
                break;
            case Mood.Chase:
                FadeMusic(chaseMusic, enemy != null && enemy.IsStalking ? chaseStalkVolume : chaseFinalVolume);
                FadeAmbience(ambienceVolume * 0.5f);
                break;
            case Mood.Ending:
                FadeMusic(endingMusic, endingVolume);
                FadeAmbience(0f);
                break;
        }
    }

    private void FadeMusic(AudioClip clip, float volume)
    {
        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(CrossFade(clip, volume));
    }

    private IEnumerator CrossFade(AudioClip clip, float volume)
    {
        if (music.clip != clip)
        {
            yield return Fade(music, 0f);
            music.Stop();
            music.clip = clip;
            if (clip != null) music.Play();
        }
        if (clip != null) yield return Fade(music, volume);
        musicFade = null;
    }

    private void FadeAmbience(float volume)
    {
        if (forestAmbience == null) return;
        if (ambience.clip != forestAmbience) { ambience.clip = forestAmbience; ambience.Play(); }
        if (ambienceFade != null) StopCoroutine(ambienceFade);
        ambienceFade = StartCoroutine(Fade(ambience, volume));
    }

    // Uses unscaled time so fades still finish on the ending screen.
    private IEnumerator Fade(AudioSource s, float target)
    {
        float start = s.volume, t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            s.volume = Mathf.Lerp(start, target, t / fadeSeconds);
            yield return null;
        }
        s.volume = target;
    }
}
