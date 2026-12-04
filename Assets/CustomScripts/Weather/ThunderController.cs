using UnityEngine;

/// <summary>
/// Plays one of the assigned thunderclap clips at random intervals while
/// Thunderstorm weather is active.
/// </summary>
[DisallowMultipleComponent]
public class ThunderController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private AudioSource thunderSource;

    [Header("Thunder Clips")]
    [SerializeField] private AudioClip thunderClipOne;
    [SerializeField] private AudioClip thunderClipTwo;

    [Header("Timing")]
    [SerializeField, Min(1f)] private float minimumInterval = 9f;
    [SerializeField, Min(1f)] private float maximumInterval = 22f;
    [SerializeField, Min(0f)] private float firstThunderMinimumDelay = 4f;
    [SerializeField, Min(0f)] private float firstThunderMaximumDelay = 10f;
    [Tooltip("Enable this when a LightningController will trigger thunder after each flash.")]
    [SerializeField] private bool useExternalLightningTiming = false;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float thunderVolume = 0.8f;

    private float nextThunderTime;
    private bool thunderstormActive;
    private bool subscribed;

    private void Start()
    {
        if (weatherManager == null || thunderSource == null)
        {
            Debug.LogError("[ThunderController] Assign the Weather Manager and Thunder AudioSource.", this);
            enabled = false;
            return;
        }

        thunderSource.playOnAwake = false;
        thunderSource.loop = false;
        thunderSource.spatialBlend = 0f;
        thunderSource.volume = thunderVolume;

        Subscribe();
        SetThunderstormState(weatherManager.CurrentWeather == WeatherManager.WeatherType.Thunderstorm, true);
    }

    private void Update()
    {
        if (!thunderstormActive || thunderSource == null || useExternalLightningTiming)
            return;

        if (Time.time >= nextThunderTime && !thunderSource.isPlaying)
        {
            PlayRandomThunder();
            ScheduleNextThunder();
        }
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        thunderstormActive = false;

        if (thunderSource != null)
            thunderSource.Stop();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (weatherManager == null || subscribed)
            return;

        weatherManager.OnWeatherChanged += HandleWeatherChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (weatherManager != null && subscribed)
            weatherManager.OnWeatherChanged -= HandleWeatherChanged;

        subscribed = false;
    }

    private void HandleWeatherChanged(WeatherManager.WeatherType weather)
    {
        SetThunderstormState(weather == WeatherManager.WeatherType.Thunderstorm, false);
    }

    private void SetThunderstormState(bool active, bool useInitialDelay)
    {
        thunderstormActive = active;

        if (!active)
        {
            if (thunderSource != null)
                thunderSource.Stop();

            nextThunderTime = 0f;
            return;
        }

        float minDelay = useInitialDelay ? firstThunderMinimumDelay : firstThunderMinimumDelay;
        float maxDelay = useInitialDelay ? firstThunderMaximumDelay : firstThunderMaximumDelay;
        nextThunderTime = Time.time + Random.Range(minDelay, Mathf.Max(minDelay, maxDelay));
    }

    /// <summary>Called by LightningController shortly after a lightning flash.</summary>
    public void TriggerThunder()
    {
        if (!thunderstormActive || thunderSource == null || thunderSource.isPlaying)
            return;

        PlayRandomThunder();
    }

    private void PlayRandomThunder()
    {
        if (thunderClipOne == null && thunderClipTwo == null)
        {
            Debug.LogWarning("[ThunderController] Assign at least one thunder clip.", this);
            nextThunderTime = Time.time + 5f;
            return;
        }

        AudioClip selectedClip;

        if (thunderClipOne != null && thunderClipTwo != null)
            selectedClip = Random.value < 0.5f ? thunderClipOne : thunderClipTwo;
        else
            selectedClip = thunderClipOne != null ? thunderClipOne : thunderClipTwo;

        thunderSource.PlayOneShot(selectedClip, thunderVolume);
    }

    private void ScheduleNextThunder()
    {
        float minInterval = Mathf.Max(1f, minimumInterval);
        float maxInterval = Mathf.Max(minInterval, maximumInterval);
        nextThunderTime = Time.time + Random.Range(minInterval, maxInterval);
    }
}
