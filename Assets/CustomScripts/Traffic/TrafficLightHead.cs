using UnityEngine;

namespace CustomTraffic
{
    public enum TrafficSignalState
    {
        Red,
        Amber,
        Green
    }

    /// <summary>
    /// Controls the three actual Light components on one traffic-light head.
    /// Place this on the traffic-light head and assign its red, amber and green
    /// point lights in the Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public class TrafficLightHead : MonoBehaviour
    {
        [Header("Point Lights")]
        [SerializeField] private Light redLight;
        [SerializeField] private Light amberLight;
        [SerializeField] private Light greenLight;

        [Header("Optional Brightness")]
        [SerializeField, Min(0f)] private float activeIntensity = 3f;

        public TrafficSignalState CurrentState { get; private set; } =
            TrafficSignalState.Red;

        private void Awake()
        {
            SetState(TrafficSignalState.Red);
        }

        public void SetState(TrafficSignalState state)
        {
            CurrentState = state;

            SetLight(redLight, state == TrafficSignalState.Red);
            SetLight(amberLight, state == TrafficSignalState.Amber);
            SetLight(greenLight, state == TrafficSignalState.Green);
        }

        private void SetLight(Light target, bool isOn)
        {
            if (target == null)
                return;

            target.enabled = isOn;

            if (isOn)
                target.intensity = activeIntensity;
        }

        private void OnValidate()
        {
            activeIntensity = Mathf.Max(0f, activeIntensity);
        }
    }
}