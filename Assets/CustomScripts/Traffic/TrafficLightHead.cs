using UnityEngine;

namespace CustomTraffic
{
    public enum TrafficSignalState
    {
        Red,
        RedAmber,
        Amber,
        Green
    }

    /// <summary>
    /// Controls the three actual Light components on one traffic-light head.
    /// Supports the UK red-and-amber preparation stage.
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

            SetLight(redLight, state == TrafficSignalState.Red ||
                               state == TrafficSignalState.RedAmber);
            SetLight(amberLight, state == TrafficSignalState.Amber ||
                                 state == TrafficSignalState.RedAmber);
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