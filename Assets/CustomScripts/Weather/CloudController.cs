using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Connects WeatherManager cloud coverage to the Advanced HDRP Volumetric Clouds
/// layer multipliers. Changes are made on this Volume's runtime profile instance,
/// not the shared Project profile asset.
/// </summary>
[DisallowMultipleComponent]
public class CloudController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private Volume targetVolume;

    [Header("Cloud Layer Control")]
    [SerializeField] private bool controlLowerCumulusLayer = true;
    [SerializeField] private bool controlUpperAltoStratusLayer = true;
    [SerializeField] private bool controlCumulonimbusLayer = true;

    [Tooltip("Layer multiplier when the weather system reports clear skies.")]
    [SerializeField, Range(0f, 1f)] private float clearCoverageMultiplier = 0f;

    [Tooltip("Layer multiplier when the weather system reports maximum cloud coverage.")]
    [SerializeField, Range(0f, 1f)] private float fullCoverageMultiplier = 1f;

    private VolumetricClouds clouds;
    private bool initialized;
    private bool subscribed;

    private float originalCumulusValue;
    private bool originalCumulusOverride;
    private float originalAltoStratusValue;
    private bool originalAltoStratusOverride;
    private float originalCumulonimbusValue;
    private bool originalCumulonimbusOverride;

    private void Start()
    {
        if (weatherManager == null)
        {
            Debug.LogError("[CloudController] Assign the WeatherManager reference in the Inspector.", this);
            enabled = false;
            return;
        }

        if (targetVolume == null)
        {
            Debug.LogError("[CloudController] Assign the scene Volume containing your Volumetric Clouds override.", this);
            enabled = false;
            return;
        }

        // Volume.profile creates/returns this Volume's runtime profile instance.
        // This prevents weather changes from editing the shared Project asset.
        VolumeProfile runtimeProfile = targetVolume.profile;

        if (runtimeProfile == null || !runtimeProfile.TryGet(out clouds))
        {
            Debug.LogError("[CloudController] The assigned Volume does not contain a Volumetric Clouds override.", this);
            enabled = false;
            return;
        }

        if (controlLowerCumulusLayer)
        {
            originalCumulusValue = clouds.cumulusMapMultiplier.value;
            originalCumulusOverride = clouds.cumulusMapMultiplier.overrideState;
        }

        if (controlUpperAltoStratusLayer)
        {
            originalAltoStratusValue = clouds.altoStratusMapMultiplier.value;
            originalAltoStratusOverride = clouds.altoStratusMapMultiplier.overrideState;
        }

        if (controlCumulonimbusLayer)
        {
            originalCumulonimbusValue = clouds.cumulonimbusMapMultiplier.value;
            originalCumulonimbusOverride = clouds.cumulonimbusMapMultiplier.overrideState;
        }

        initialized = true;
        SubscribeToWeather();
        ApplyWeather(weatherManager.CurrentSnapshot);
    }

    private void OnEnable()
    {
        // Start performs initialization. This method intentionally does not access
        // the Volume profile before Start has run.
        if (initialized && weatherManager != null)
            SubscribeToWeather();
    }

    private void OnDisable()
    {
        UnsubscribeFromWeather();
        RestoreOriginalValues();
    }

    private void OnDestroy()
    {
        UnsubscribeFromWeather();
        RestoreOriginalValues();
    }

    private void SubscribeToWeather()
    {
        if (weatherManager == null || subscribed)
            return;

        weatherManager.OnWeatherBlendUpdated += ApplyWeather;
        subscribed = true;
    }

    private void UnsubscribeFromWeather()
    {
        if (weatherManager != null && subscribed)
            weatherManager.OnWeatherBlendUpdated -= ApplyWeather;

        subscribed = false;
    }

    private void RestoreOriginalValues()
    {
        if (!initialized || clouds == null)
            return;

        if (controlLowerCumulusLayer)
        {
            clouds.cumulusMapMultiplier.value = originalCumulusValue;
            clouds.cumulusMapMultiplier.overrideState = originalCumulusOverride;
        }

        if (controlUpperAltoStratusLayer)
        {
            clouds.altoStratusMapMultiplier.value = originalAltoStratusValue;
            clouds.altoStratusMapMultiplier.overrideState = originalAltoStratusOverride;
        }

        if (controlCumulonimbusLayer)
        {
            clouds.cumulonimbusMapMultiplier.value = originalCumulonimbusValue;
            clouds.cumulonimbusMapMultiplier.overrideState = originalCumulonimbusOverride;
        }
    }

    private void ApplyWeather(WeatherManager.WeatherSnapshot snapshot)
    {
        if (!initialized || clouds == null)
            return;

        float coverage = Mathf.Lerp(
            clearCoverageMultiplier,
            fullCoverageMultiplier,
            Mathf.Clamp01(snapshot.cloudCoverage));

        if (controlLowerCumulusLayer)
        {
            clouds.cumulusMapMultiplier.overrideState = true;
            clouds.cumulusMapMultiplier.value = coverage;
        }

        if (controlUpperAltoStratusLayer)
        {
            clouds.altoStratusMapMultiplier.overrideState = true;
            clouds.altoStratusMapMultiplier.value = coverage;
        }

        if (controlCumulonimbusLayer)
        {
            clouds.cumulonimbusMapMultiplier.overrideState = true;
            clouds.cumulonimbusMapMultiplier.value = coverage;
        }
    }
}
