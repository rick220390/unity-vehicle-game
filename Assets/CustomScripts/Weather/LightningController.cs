using UnityEngine;

/// <summary>
/// Creates brief random lightning flashes during Thunderstorm weather.
/// It temporarily boosts the assigned Directional Light, restores the intensity
/// that was present immediately before each flash, then triggers thunder.
/// </summary>
[DisallowMultipleComponent]
public class LightningController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private Light directionalLight;
    [SerializeField] private ThunderController thunderController;

    [Header("Flash Timing")]
    [SerializeField, Min(1f)] private float minimumFlashInterval = 7f;
    [SerializeField, Min(1f)] private float maximumFlashInterval = 18f;
    [SerializeField, Min(0f)] private float minimumThunderDelay = 1.5f;
    [SerializeField, Min(0f)] private float maximumThunderDelay = 4f;

    [Header("Flash Strength")]
    [Tooltip("Multiplier applied to the Directional Light's intensity immediately before the flash.")]
    [SerializeField, Min(1f)] private float flashIntensityMultiplier = 4f;
    [SerializeField, Min(0.01f)] private float firstFlashDuration = 0.08f;
    [SerializeField, Min(0.01f)] private float secondFlashDuration = 0.12f;
    [SerializeField, Min(0f)] private float gapBetweenFlashes = 0.06f;

    private float intensityBeforeFlash;
    private float nextFlashTime;
    private float flashEndTime;
    private float thunderTime;
    private bool intensityCaptured;
    private bool thunderstormActive;
    private bool flashing;
    private bool thunderPending;
    private bool subscribed;
    private int flashPhase;
    private bool secondFlashPending;

    private void Start()
    {
        if (weatherManager == null || directionalLight == null || thunderController == null)
        {
            Debug.LogError("[LightningController] Assign Weather Manager, Directional Light and Thunder Controller.", this);
            enabled = false;
            return;
        }

        Subscribe();
        SetThunderstormState(weatherManager.CurrentWeather == WeatherManager.WeatherType.Thunderstorm);
    }

    private void Update()
    {
        if (!thunderstormActive)
            return;

        if (flashing && Time.time >= flashEndTime)
        {
            RestoreLight();

            if (secondFlashPending && flashPhase == 1)
            {
                secondFlashPending = false;
                flashPhase = 2;
                BeginFlash(secondFlashDuration);
            }
            else
            {
                flashing = false;
                flashPhase = 0;
                ScheduleNextFlash();
            }
        }

        if (!flashing && Time.time >= nextFlashTime)
            StartLightningEvent();

        if (thunderPending && Time.time >= thunderTime)
        {
            thunderPending = false;
            thunderController.TriggerThunder();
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
        flashing = false;
        thunderPending = false;
        RestoreLight();
    }

    private void OnDestroy()
    {
        Unsubscribe();
        RestoreLight();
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
        SetThunderstormState(weather == WeatherManager.WeatherType.Thunderstorm);
    }

    private void SetThunderstormState(bool active)
    {
        thunderstormActive = active;
        thunderPending = false;
        flashing = false;
        secondFlashPending = false;
        RestoreLight();

        if (active)
            ScheduleNextFlash();
    }

    private void StartLightningEvent()
    {
        // Most events contain a quick double flash; some contain only one.
        secondFlashPending = Random.value < 0.7f;
        flashPhase = 1;

        float delayMin = Mathf.Max(0f, minimumThunderDelay);
        float delayMax = Mathf.Max(delayMin, maximumThunderDelay);
        thunderTime = Time.time + Random.Range(delayMin, delayMax);
        thunderPending = true;

        BeginFlash(firstFlashDuration);
    }

    private void BeginFlash(float duration)
    {
        if (directionalLight == null)
            return;

        // Read the live value each time so the day/night cycle remains in control.
        intensityBeforeFlash = directionalLight.intensity;
        intensityCaptured = true;
        directionalLight.intensity = intensityBeforeFlash * flashIntensityMultiplier;
        flashing = true;
        flashEndTime = Time.time + duration;
    }

    private void RestoreLight()
    {
        if (directionalLight != null && intensityCaptured)
        {
            directionalLight.intensity = intensityBeforeFlash;
            intensityCaptured = false;
        }
    }

    private void ScheduleNextFlash()
    {
        float minInterval = Mathf.Max(1f, minimumFlashInterval);
        float maxInterval = Mathf.Max(minInterval, maximumFlashInterval);
        nextFlashTime = Time.time + Random.Range(minInterval, maxInterval);
    }
}