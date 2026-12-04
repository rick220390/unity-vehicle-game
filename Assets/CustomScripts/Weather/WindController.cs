using System;
using UnityEngine;

/// <summary>
/// Reads the blended wind strength from WeatherManager and exposes a smoothed
/// wind value for cloud movement, vegetation, rain direction and wind audio.
/// This controller does not modify HDRP settings directly.
/// </summary>
public class WindController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeatherManager weatherManager;

    [Header("Wind Settings")]
    [SerializeField] private Vector3 windDirection = new Vector3(1f, 0f, 0f);
    [SerializeField, Min(0f)] private float minimumWindSpeed = 0f;
    [SerializeField, Min(0f)] private float maximumWindSpeed = 20f;
    [SerializeField, Min(0f)] private float responseSpeed = 1.5f;

    [Header("Runtime")]
    [SerializeField, Range(0f, 1f)] private float currentWindStrength;

    public float CurrentWindStrength => currentWindStrength;
    public float CurrentWindSpeed => Mathf.Lerp(minimumWindSpeed, maximumWindSpeed, currentWindStrength);
    public Vector3 WindDirection => windDirection.sqrMagnitude > 0.001f ? windDirection.normalized : Vector3.forward;
    public Vector3 WindVelocity => WindDirection * CurrentWindSpeed;

    /// <summary>Raised whenever the smoothed wind strength changes.</summary>
    public event Action<float> OnWindStrengthChanged;

    private float targetWindStrength;
    private float lastReportedStrength = -1f;

    private void OnEnable()
    {
        if (weatherManager == null)
            weatherManager = FindFirstObjectByType<WeatherManager>();

        if (weatherManager == null)
        {
            Debug.LogWarning("WindController: No WeatherManager is assigned or found.", this);
            return;
        }

        weatherManager.OnWeatherBlendUpdated += HandleWeatherBlendUpdated;
        targetWindStrength = weatherManager.CurrentSnapshot.windStrength;
        currentWindStrength = targetWindStrength;
        ReportWindStrength();
    }

    private void OnDisable()
    {
        if (weatherManager != null)
            weatherManager.OnWeatherBlendUpdated -= HandleWeatherBlendUpdated;
    }

    private void Update()
    {
        float previousStrength = currentWindStrength;
        currentWindStrength = Mathf.MoveTowards(
            currentWindStrength,
            targetWindStrength,
            responseSpeed * Time.deltaTime);

        if (!Mathf.Approximately(previousStrength, currentWindStrength))
            ReportWindStrength();
    }

    private void HandleWeatherBlendUpdated(WeatherManager.WeatherSnapshot snapshot)
    {
        targetWindStrength = Mathf.Clamp01(snapshot.windStrength);
    }

    private void ReportWindStrength()
    {
        lastReportedStrength = currentWindStrength;
        OnWindStrengthChanged?.Invoke(currentWindStrength);
    }

    /// <summary>Sets the horizontal wind direction at runtime.</summary>
    public void SetWindDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            windDirection = direction.normalized;
    }

    private void OnValidate()
    {
        minimumWindSpeed = Mathf.Max(0f, minimumWindSpeed);
        maximumWindSpeed = Mathf.Max(minimumWindSpeed, maximumWindSpeed);
        responseSpeed = Mathf.Max(0f, responseSpeed);

        if (windDirection.sqrMagnitude > 0.001f)
            windDirection.Normalize();
    }
}
