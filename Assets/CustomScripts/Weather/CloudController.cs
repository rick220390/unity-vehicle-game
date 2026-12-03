using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Connects WeatherManager cloud coverage to an existing HDRP Volumetric Clouds override.
/// It edits only the advanced cloud-layer coverage multipliers on this Volume's
/// runtime profile instance; it does not change the shared profile asset.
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

    [Tooltip("Multiplier applied when cloud coverage is zero.")]
    [SerializeField, Range(0f, 1f)] private float clearCoverageMultiplier = 0f;

    [Tooltip("Multiplier applied when cloud coverage is full.")]
    [SerializeField, Range(0f, 1f)] private float fullCoverageMultiplier = 1f;

    private VolumetricClouds clouds;
    private bool initialized;

    private float originalCumulusValue;
    private bool originalCumulusOverride;
    private float originalAltoStratusValue;
    private bool originalAltoStratusOverride;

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

        // Accessing Volume.profile gives this Volume its own runtime profile instance.
        // This keeps changes made here away from the shared Project profile asset.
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

        initialized = true;
        weatherManager.OnWeatherBlendUpdated += ApplyWeather;
        ApplyWeather(weatherManager.CurrentSnapshot);
    }

    private void OnDestroy()
    {
        if (weatherManager != null)
            weatherManager.OnWeatherBlendUpdated -= ApplyWeather;

        if (!initialized || clouds == null)
            return;

        // Restore only the two parameters this controller owns.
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
    }
}
