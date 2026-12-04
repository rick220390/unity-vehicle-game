using UnityEngine;

/// <summary>
/// Crossfades gentle and heavy rain loops using WeatherManager's blended rain intensity.
/// Keep the AudioSources on the same GameObject or assign them explicitly in the Inspector.
/// </summary>
[DisallowMultipleComponent]
public class WeatherAudioController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private AudioSource gentleRainSource;
    [SerializeField] private AudioSource heavyRainSource;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float gentleRainMaximumVolume = 0.65f;
    [SerializeField, Range(0f, 1f)] private float heavyRainMaximumVolume = 0.8f;
    [Tooltip("Gentle rain reaches full volume around this intensity.")]
    [SerializeField, Range(0.01f, 1f)] private float gentleRainFullIntensity = 0.45f;
    [Tooltip("Heavy rain begins fading in at this intensity.")]
    [SerializeField, Range(0f, 1f)] private float heavyRainStartIntensity = 0.4f;
    [Tooltip("Heavy rain reaches full volume at this intensity.")]
    [SerializeField, Range(0.01f, 1f)] private float heavyRainFullIntensity = 0.85f;
    [SerializeField, Min(0f)] private float volumeFadeSpeed = 1.5f;

    private float targetGentleVolume;
    private float targetHeavyVolume;
    private bool subscribed;

    private void Start()
    {
        if (weatherManager == null)
        {
            Debug.LogError("[WeatherAudioController] Assign the WeatherManager reference.", this);
            enabled = false;
            return;
        }

        if (gentleRainSource == null || heavyRainSource == null)
        {
            Debug.LogError("[WeatherAudioController] Assign both rain AudioSources.", this);
            enabled = false;
            return;
        }

        ConfigureSource(gentleRainSource);
        ConfigureSource(heavyRainSource);

        Subscribe();
        ApplyWeather(weatherManager.CurrentSnapshot);
    }

    private void Update()
    {
        if (gentleRainSource == null || heavyRainSource == null)
            return;

        float step = volumeFadeSpeed * Time.deltaTime;
        gentleRainSource.volume = Mathf.MoveTowards(gentleRainSource.volume, targetGentleVolume, step);
        heavyRainSource.volume = Mathf.MoveTowards(heavyRainSource.volume, targetHeavyVolume, step);

        UpdatePlayback(gentleRainSource);
        UpdatePlayback(heavyRainSource);
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();

        if (gentleRainSource != null)
        {
            gentleRainSource.volume = 0f;
            gentleRainSource.Stop();
        }

        if (heavyRainSource != null)
        {
            heavyRainSource.volume = 0f;
            heavyRainSource.Stop();
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void ConfigureSource(AudioSource source)
    {
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    private void Subscribe()
    {
        if (weatherManager == null || subscribed)
            return;

        weatherManager.OnWeatherBlendUpdated += ApplyWeather;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (weatherManager != null && subscribed)
            weatherManager.OnWeatherBlendUpdated -= ApplyWeather;

        subscribed = false;
    }

    private void ApplyWeather(WeatherManager.WeatherSnapshot snapshot)
    {
        float intensity = Mathf.Clamp01(snapshot.rainIntensity);

        float gentle = Mathf.Clamp01(intensity / Mathf.Max(0.01f, gentleRainFullIntensity));
        float heavy = Mathf.InverseLerp(heavyRainStartIntensity, Mathf.Max(heavyRainStartIntensity + 0.01f, heavyRainFullIntensity), intensity);

        targetGentleVolume = gentleRainMaximumVolume * gentle * (1f - heavy);
        targetHeavyVolume = heavyRainMaximumVolume * heavy;
    }

    private static void UpdatePlayback(AudioSource source)
    {
        if (source == null)
            return;

        if (source.volume > 0.001f && !source.isPlaying && source.clip != null)
            source.Play();
        else if (source.volume <= 0.001f && source.isPlaying)
            source.Stop();
    }
}