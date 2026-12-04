using UnityEngine;

/// <summary>
/// Drives layered wind ambience from WindController.
/// Assign separate looping AudioSources for gentle, strong and winter wind,
/// plus a one-shot AudioSource for gusts.
/// </summary>
public class WindAudioController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WindController windController;

    [Header("Looping Wind Sources")]
    [SerializeField] private AudioSource gentleWindSource;
    [SerializeField] private AudioSource strongWindSource;
    [SerializeField] private AudioSource winterWindSource;

    [Header("Wind Gusts")]
    [SerializeField] private AudioSource gustSource;
    [SerializeField] private AudioClip gustClip;
    [SerializeField, Min(0f)] private float minimumGustInterval = 12f;
    [SerializeField, Min(0f)] private float maximumGustInterval = 30f;
    [SerializeField, Range(0f, 1f)] private float gustVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float gustChanceAtFullWind = 0.8f;

    [Header("Audio Levels")]
    [SerializeField, Range(0f, 1f)] private float gentleMaximumVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float strongMaximumVolume = 0.65f;
    [SerializeField, Range(0f, 1f)] private float winterMaximumVolume = 0.8f;
    [SerializeField, Min(0f)] private float volumeFadeSpeed = 0.5f;

    [Header("Winter Mode")]
    [SerializeField] private bool winterMode;

    private float gustTimer;

    private void OnEnable()
    {
        if (windController == null)
            windController = FindFirstObjectByType<WindController>();

        ConfigureLoop(gentleWindSource);
        ConfigureLoop(strongWindSource);
        ConfigureLoop(winterWindSource);

        if (gustSource != null)
            gustSource.playOnAwake = false;

        ResetGustTimer();

        if (windController == null)
            Debug.LogWarning("WindAudioController: No WindController is assigned or found.", this);
    }

    private void Update()
    {
        if (windController == null)
            return;

        float strength = windController.CurrentWindStrength;

        // Gentle ambience fades out as wind becomes stronger.
        float gentleBlend = 1f - Mathf.InverseLerp(0.15f, 0.55f, strength);
        float strongBlend = Mathf.InverseLerp(0.25f, 0.8f, strength);

        float gentleTarget = winterMode ? 0f : gentleBlend * gentleMaximumVolume;
        float strongTarget = winterMode ? 0f : strongBlend * strongMaximumVolume;
        float winterTarget = winterMode ? Mathf.Lerp(0.2f, winterMaximumVolume, strength) : 0f;

        FadeSource(gentleWindSource, gentleTarget);
        FadeSource(strongWindSource, strongTarget);
        FadeSource(winterWindSource, winterTarget);

        UpdateGusts(strength);
    }

    /// <summary>
    /// Enables or disables the winter wind layer.
    /// This can later be called by the snow weather preset.
    /// </summary>
    public void SetWinterMode(bool enabled)
    {
        winterMode = enabled;
    }

    private void UpdateGusts(float windStrength)
    {
        if (gustSource == null || gustClip == null || windStrength < 0.3f)
            return;

        gustTimer -= Time.deltaTime;
        if (gustTimer > 0f)
            return;

        float chance = Mathf.Lerp(0.05f, gustChanceAtFullWind, Mathf.InverseLerp(0.3f, 1f, windStrength));
        if (Random.value <= chance)
        {
            float volume = gustVolume * Mathf.Lerp(0.35f, 1f, windStrength);
            gustSource.PlayOneShot(gustClip, volume);
        }

        ResetGustTimer();
    }

    private void ResetGustTimer()
    {
        float min = Mathf.Max(0f, minimumGustInterval);
        float max = Mathf.Max(min, maximumGustInterval);
        gustTimer = Random.Range(min, max);
    }

    private void ConfigureLoop(AudioSource source)
    {
        if (source == null)
            return;

        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;

        if (!source.isPlaying && source.clip != null)
            source.Play();
    }

    private void FadeSource(AudioSource source, float targetVolume)
    {
        if (source == null)
            return;

        if (source.clip != null && !source.isPlaying)
            source.Play();

        source.volume = Mathf.MoveTowards(
            source.volume,
            targetVolume,
            volumeFadeSpeed * Time.deltaTime);
    }

    private void OnValidate()
    {
        minimumGustInterval = Mathf.Max(0f, minimumGustInterval);
        maximumGustInterval = Mathf.Max(minimumGustInterval, maximumGustInterval);
        volumeFadeSpeed = Mathf.Max(0f, volumeFadeSpeed);
    }
}
