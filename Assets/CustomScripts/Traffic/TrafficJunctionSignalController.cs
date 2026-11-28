using System;
using System.Collections.Generic;
using UnityEngine;

namespace CustomTraffic
{
    /// <summary>
    /// Runs a sequence of traffic-signal phases for one physical junction.
    /// Each phase grants green to its assigned movements and signal heads.
    /// Amber and all-red clearance periods are inserted automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public class TrafficJunctionSignalController : MonoBehaviour
    {
        [Serializable]
        public class SignalPhase
        {
            [Tooltip("Name shown in the Inspector, e.g. North-South traffic.")]
            public string phaseName = "New Phase";

            [Tooltip("Turning movements allowed to proceed during this phase.")]
            public List<TrafficJunctionMovement> permittedMovements =
                new List<TrafficJunctionMovement>();

            [Tooltip("Physical traffic-light heads that show green/amber for this phase.")]
            public List<TrafficLightHead> signalHeads =
                new List<TrafficLightHead>();

            [Min(1f)] public float greenDuration = 12f;
        }

        private enum PhaseStage
        {
            Green,
            Amber,
            AllRed
        }

        [Header("Junction")]
        [SerializeField] private TrafficJunction junction;

        [Header("Signal Timing")]
        [SerializeField, Min(1f)] private float amberDuration = 3f;
        [SerializeField, Min(0f)] private float allRedDuration = 1.5f;

        [Header("Phase Sequence")]
        [SerializeField] private List<SignalPhase> phases =
            new List<SignalPhase>();

        [Header("Runtime")]
        [SerializeField] private bool runOnStart = true;

        private int currentPhaseIndex;
        private PhaseStage currentStage = PhaseStage.AllRed;
        private float stageTimer;
        private bool isRunning;

        public TrafficJunction Junction => junction;
        public int CurrentPhaseIndex => currentPhaseIndex;
        public string CurrentPhaseName =>
            phases.Count > 0 && currentPhaseIndex < phases.Count
                ? phases[currentPhaseIndex].phaseName
                : "No phases configured";

        private void Start()
        {
            if (runOnStart)
                StartSequence();
        }

        private void Update()
        {
            if (!isRunning || phases.Count == 0)
                return;

            stageTimer -= Time.deltaTime;

            if (stageTimer > 0f)
                return;

            AdvanceStage();
        }

        /// <summary>
        /// Starts the sequence at the first phase.
        /// </summary>
        public void StartSequence()
        {
            if (phases.Count == 0)
            {
                Debug.LogWarning(
                    "[Traffic Signals] No signal phases have been configured.",
                    this);
                SetAllHeads(TrafficSignalState.Red);
                isRunning = false;
                return;
            }

            currentPhaseIndex = 0;
            currentStage = PhaseStage.Green;
            stageTimer = phases[currentPhaseIndex].greenDuration;
            isRunning = true;
            RefreshSignalHeads();
        }

        /// <summary>
        /// Stops the sequence and makes every assigned signal head red.
        /// </summary>
        public void StopSequence()
        {
            isRunning = false;
            SetAllHeads(TrafficSignalState.Red);
        }

        /// <summary>
        /// Returns true only while the supplied movement has a green signal.
        /// Traffic AI can use this before entering the junction.
        /// </summary>
        public bool IsMovementGreen(TrafficJunctionMovement movement)
        {
            return GetMovementSignalState(movement) == TrafficSignalState.Green;
        }

        public TrafficSignalState GetMovementSignalState(
            TrafficJunctionMovement movement)
        {
            if (movement == null || !isRunning || phases.Count == 0)
                return TrafficSignalState.Red;

            for (int i = 0; i < phases.Count; i++)
            {
                SignalPhase phase = phases[i];

                if (phase == null || phase.permittedMovements == null ||
                    !phase.permittedMovements.Contains(movement))
                    continue;

                if (i != currentPhaseIndex)
                    return TrafficSignalState.Red;

                switch (currentStage)
                {
                    case PhaseStage.Green:
                        return TrafficSignalState.Green;

                    case PhaseStage.Amber:
                        return TrafficSignalState.Amber;

                    default:
                        return TrafficSignalState.Red;
                }
            }

            // A movement not assigned to a phase must not enter on a guess.
            return TrafficSignalState.Red;
        }

        private void AdvanceStage()
        {
            switch (currentStage)
            {
                case PhaseStage.Green:
                    currentStage = PhaseStage.Amber;
                    stageTimer = amberDuration;
                    break;

                case PhaseStage.Amber:
                    currentStage = PhaseStage.AllRed;
                    stageTimer = allRedDuration;
                    break;

                case PhaseStage.AllRed:
                    currentPhaseIndex =
                        (currentPhaseIndex + 1) % phases.Count;
                    currentStage = PhaseStage.Green;
                    stageTimer = phases[currentPhaseIndex].greenDuration;
                    break;
            }

            RefreshSignalHeads();
        }

        private void RefreshSignalHeads()
        {
            SetAllHeads(TrafficSignalState.Red);

            if (phases.Count == 0)
                return;

            SignalPhase phase = phases[currentPhaseIndex];
            if (phase == null || phase.signalHeads == null)
                return;

            TrafficSignalState state = TrafficSignalState.Red;

            if (currentStage == PhaseStage.Green)
                state = TrafficSignalState.Green;
            else if (currentStage == PhaseStage.Amber)
                state = TrafficSignalState.Amber;

            foreach (TrafficLightHead head in phase.signalHeads)
            {
                if (head != null)
                    head.SetState(state);
            }
        }

        private void SetAllHeads(TrafficSignalState state)
        {
            foreach (SignalPhase phase in phases)
            {
                if (phase == null || phase.signalHeads == null)
                    continue;

                foreach (TrafficLightHead head in phase.signalHeads)
                {
                    if (head != null)
                        head.SetState(state);
                }
            }
        }

        private void OnValidate()
        {
            amberDuration = Mathf.Max(1f, amberDuration);
            allRedDuration = Mathf.Max(0f, allRedDuration);

            if (phases == null)
                return;

            foreach (SignalPhase phase in phases)
            {
                if (phase != null)
                    phase.greenDuration = Mathf.Max(1f, phase.greenDuration);
            }
        }
    }
}