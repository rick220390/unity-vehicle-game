using System;
using UnityEngine;

/// <summary>
/// Central weather state and transition manager.
/// This first version is deliberately independent of HDRP so it cannot
/// accidentally overwrite existing Volume settings.
/// Visual controllers will subscribe to OnWeatherBlendUpdated in later steps.
/// </summary>
public class WeatherManager : MonoBehaviour
{
    public enum WeatherType
    {
        Clear,
        PartlyCloudy,
        Overcast,
        Drizzle,
        Rain,
        HeavyRain,
        Thunderstorm,
        Mist,
        Fog
    }

    [Serializable]
    public struct WeatherSnapshot
    {
        [Range(0f, 1f)] public float cloudCoverage;
        [Range(0f, 1f)] public float rainIntensity;
        [Range(0f, 1f)] public float fogIntensity;
        [Range(0f, 1f)] public float windStrength;

        public WeatherSnapshot(float clouds, float rain, float fog, float wind)
        {
            cloudCoverage = Mathf.Clamp01(clouds);
            rainIntensity = Mathf.Clamp01(rain);
            fogIntensity = Mathf.Clamp01(fog);
            windStrength = Mathf.Clamp01(wind);
        }

        public static WeatherSnapshot Lerp(WeatherSnapshot from, WeatherSnapshot to, float t)
        {
            return new WeatherSnapshot(
                Mathf.Lerp(from.cloudCoverage, to.cloudCoverage, t),
                Mathf.Lerp(from.rainIntensity, to.rainIntensity, t),
                Mathf.Lerp(from.fogIntensity, to.fogIntensity, t),
                Mathf.Lerp(from.windStrength, to.windStrength, t));
        }
    }

    [Header("Starting Weather")]
    [SerializeField] private WeatherType startingWeather = WeatherType.Clear;

    [Header("Transitions")]
    [SerializeField, Min(0f)] private float defaultTransitionSeconds = 20f;
    [SerializeField] private bool useUnscaledTime = false;

    [Header("Debug Panel")]
    [SerializeField] private bool showDebugPanel = true;

    public WeatherType CurrentWeather { get; private set; }
    public WeatherSnapshot CurrentSnapshot { get; private set; }
    public bool IsTransitioning { get; private set; }

    /// <summary>Raised whenever the weather blend values change.</summary>
    public event Action<WeatherSnapshot> OnWeatherBlendUpdated;

    /// <summary>Raised once when a new weather transition is requested.</summary>
    public event Action<WeatherType> OnWeatherChanged;

    private WeatherSnapshot transitionStart;
    private WeatherSnapshot transitionTarget;
    private float transitionElapsed;
    private float transitionDuration;

    private void Awake()
    {
        CurrentWeather = startingWeather;
        CurrentSnapshot = GetPreset(startingWeather);
        transitionStart = CurrentSnapshot;
        transitionTarget = CurrentSnapshot;
    }

    private void Update()
    {
        if (!IsTransitioning)
            return;

        float deltaTime = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        transitionElapsed += deltaTime;

        float t = transitionDuration <= 0f
            ? 1f
            : Mathf.Clamp01(transitionElapsed / transitionDuration);

        // SmoothStep avoids abrupt-looking starts and stops.
        CurrentSnapshot = WeatherSnapshot.Lerp(transitionStart, transitionTarget, Mathf.SmoothStep(0f, 1f, t));
        OnWeatherBlendUpdated?.Invoke(CurrentSnapshot);

        if (t >= 1f)
        {
            CurrentSnapshot = transitionTarget;
            IsTransitioning = false;
            OnWeatherBlendUpdated?.Invoke(CurrentSnapshot);
        }
    }

    /// <summary>Requests a weather preset using the default transition duration.</summary>
    public void SetWeather(WeatherType weather)
    {
        SetWeather(weather, defaultTransitionSeconds);
    }

    /// <summary>Requests a weather preset using a custom transition duration.</summary>
    public void SetWeather(WeatherType weather, float transitionSeconds)
    {
        if (weather == CurrentWeather && !IsTransitioning)
            return;

        // Start from the currently blended values, allowing transitions to be interrupted safely.
        transitionStart = CurrentSnapshot;
        transitionTarget = GetPreset(weather);
        transitionElapsed = 0f;
        transitionDuration = Mathf.Max(0f, transitionSeconds);

        CurrentWeather = weather;
        IsTransitioning = transitionDuration > 0f;
        OnWeatherChanged?.Invoke(weather);

        if (!IsTransitioning)
        {
            CurrentSnapshot = transitionTarget;
            OnWeatherBlendUpdated?.Invoke(CurrentSnapshot);
        }
    }

    private static WeatherSnapshot GetPreset(WeatherType weather)
    {
        switch (weather)
        {
            case WeatherType.PartlyCloudy:
                return new WeatherSnapshot(0.35f, 0f, 0f, 0.15f);

            case WeatherType.Overcast:
                return new WeatherSnapshot(0.9f, 0f, 0.05f, 0.2f);

            case WeatherType.Drizzle:
                return new WeatherSnapshot(0.88f, 0.2f, 0.12f, 0.3f);

            case WeatherType.Rain:
                return new WeatherSnapshot(0.95f, 0.55f, 0.2f, 0.45f);

            case WeatherType.HeavyRain:
                return new WeatherSnapshot(1f, 0.85f, 0.35f, 0.7f);

            case WeatherType.Thunderstorm:
                return new WeatherSnapshot(1f, 1f, 0.4f, 1f);

            case WeatherType.Mist:
                return new WeatherSnapshot(0.45f, 0f, 0.65f, 0.1f);

            case WeatherType.Fog:
                return new WeatherSnapshot(0.65f, 0f, 1f, 0.05f);

            case WeatherType.Clear:
            default:
                return new WeatherSnapshot(0.05f, 0f, 0f, 0.1f);
        }
    }

    private void OnGUI()
    {
        if (!showDebugPanel)
        {
            GUILayout.BeginArea(new Rect(12f, 12f, 120f, 30f), GUI.skin.box);
            if (GUILayout.Button("Show Weather"))
                showDebugPanel = true;
            GUILayout.EndArea();
            return;
        }

        const int panelWidth = 210;
        const int buttonHeight = 28;
        int panelHeight = 42 + Enum.GetValues(typeof(WeatherType)).Length * (buttonHeight + 4);

        GUILayout.BeginArea(new Rect(12f, 12f, panelWidth, panelHeight), GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label("WEATHER DEBUG");
        if (GUILayout.Button("Hide", GUILayout.Width(48f)))
            showDebugPanel = false;
        GUILayout.EndHorizontal();
        GUILayout.Label("Current: " + CurrentWeather);
        GUILayout.Label(IsTransitioning ? "Transitioning..." : "Weather stable");

        foreach (WeatherType weather in Enum.GetValues(typeof(WeatherType)))
        {
            if (GUILayout.Button(weather.ToString(), GUILayout.Height(buttonHeight)))
                SetWeather(weather);
        }

        GUILayout.EndArea();
    }
}
