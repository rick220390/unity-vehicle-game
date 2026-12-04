using UnityEngine;

/// <summary>
/// Drives an assigned Particle System using the rain intensity from WeatherManager.
/// It deliberately changes only emission rate, particle speed and particle size.
/// Configure the Particle System shape, renderer and material in the Inspector.
/// </summary>
[DisallowMultipleComponent]
public class RainController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;
    [SerializeField] private ParticleSystem rainParticles;

    [Header("Optional Follow Target")]
    [Tooltip("Usually the player or main camera. Leave empty to keep the rain emitter stationary.")]
    [SerializeField] private Transform followTarget;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 8f, 0f);

    [Header("Rain Settings")]
    [Tooltip("Maximum number of particles emitted per second at full rain intensity.")]
    [SerializeField, Min(0f)] private float maximumEmissionRate = 1800f;
    [Tooltip("Particle travel speed at full rain intensity, in metres per second.")]
    [SerializeField, Min(0f)] private float maximumFallSpeed = 18f;
    [Tooltip("Particle size at full rain intensity.")]
    [SerializeField, Min(0.001f)] private float maximumParticleSize = 0.045f;

    private ParticleSystem.EmissionModule emission;
    private ParticleSystem.MainModule main;
    private ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime;
    private bool initialized;
    private bool subscribed;

    private void Start()
    {
        if (weatherManager == null)
        {
            Debug.LogError("[RainController] Assign the WeatherManager reference in the Inspector.", this);
            enabled = false;
            return;
        }

        if (rainParticles == null)
        {
            Debug.LogError("[RainController] Assign the Rain Particle System in the Inspector.", this);
            enabled = false;
            return;
        }

        emission = rainParticles.emission;
        main = rainParticles.main;
        velocityOverLifetime = rainParticles.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(-maximumFallSpeed);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
        initialized = true;

        // Start with no rain until WeatherManager supplies its current intensity.
        ApplyRainIntensity(0f);
        SubscribeToWeather();
        ApplyWeather(weatherManager.CurrentSnapshot);
    }

    private void LateUpdate()
    {
        if (followTarget != null)
            transform.position = followTarget.position + followOffset;
    }

    private void OnEnable()
    {
        if (initialized)
            SubscribeToWeather();
    }

    private void OnDisable()
    {
        UnsubscribeFromWeather();

        if (initialized)
            ApplyRainIntensity(0f);
    }

    private void OnDestroy()
    {
        UnsubscribeFromWeather();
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

    private void ApplyWeather(WeatherManager.WeatherSnapshot snapshot)
    {
        ApplyRainIntensity(snapshot.rainIntensity);
    }

    private void ApplyRainIntensity(float intensity)
    {
        if (!initialized || rainParticles == null)
            return;

        intensity = Mathf.Clamp01(intensity);

        emission.rateOverTime = maximumEmissionRate * intensity;
        // Use world-space downward velocity so every raindrop falls vertically,
        // regardless of the emitter's orientation or the box shape normals.
        main.startSpeed = 0f;
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(-maximumFallSpeed);
        main.startSize = maximumParticleSize;

        if (intensity > 0.001f && !rainParticles.isPlaying)
            rainParticles.Play();
        else if (intensity <= 0.001f && rainParticles.isPlaying)
            rainParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }
}
