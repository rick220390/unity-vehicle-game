using System.Collections.Generic;
using UnityEngine;

namespace CustomTraffic
{
    /// <summary>
    /// Holds AI vehicles before a junction stop line while their approach
    /// signal is not green.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TrafficLightStopZone : MonoBehaviour
    {
        [Header("Signal")]
        [SerializeField] private TrafficJunctionSignalController signalController;
        [SerializeField, Min(0)] private int phaseIndex;

        // A vehicle can have several child colliders. Track each one so that
        // leaving with one collider does not release the vehicle too early.
        private readonly Dictionary<CarAIController, HashSet<Collider>>
            vehiclesInZone = new Dictionary<CarAIController, HashSet<Collider>>();

        private void Awake()
        {
            Collider zoneCollider = GetComponent<Collider>();

            if (!zoneCollider.isTrigger)
            {
                Debug.LogError(
                    "[Traffic Light Stop Zone] Its Collider must have Is Trigger enabled.",
                    this);
            }

            if (signalController == null)
            {
                Debug.LogError(
                    "[Traffic Light Stop Zone] No signal controller has been assigned.",
                    this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            RegisterVehicleCollider(other);
            UpdateVehicleSignal(other);
        }

        private void OnTriggerStay(Collider other)
        {
            RegisterVehicleCollider(other);
            UpdateVehicleSignal(other);
        }

        private void OnTriggerExit(Collider other)
        {
            CarAIController vehicle = other.GetComponentInParent<CarAIController>();

            if (vehicle == null ||
                !vehiclesInZone.TryGetValue(vehicle, out HashSet<Collider> colliders))
                return;

            colliders.Remove(other);

            if (colliders.Count == 0)
            {
                vehicle.signalStop = false;
                vehiclesInZone.Remove(vehicle);
            }
        }

        private void RegisterVehicleCollider(Collider other)
        {
            CarAIController vehicle = other.GetComponentInParent<CarAIController>();

            if (vehicle == null)
                return;

            if (!vehiclesInZone.TryGetValue(vehicle, out HashSet<Collider> colliders))
            {
                colliders = new HashSet<Collider>();
                vehiclesInZone.Add(vehicle, colliders);
            }

            colliders.Add(other);
        }

        private void UpdateVehicleSignal(Collider other)
        {
            if (signalController == null)
                return;

            CarAIController vehicle = other.GetComponentInParent<CarAIController>();

            if (vehicle == null)
                return;

            vehicle.signalStop = !signalController.IsPhaseGreen(phaseIndex);
        }

        private void OnDisable()
        {
            foreach (CarAIController vehicle in vehiclesInZone.Keys)
            {
                if (vehicle != null)
                    vehicle.signalStop = false;
            }

            vehiclesInZone.Clear();
        }

        private void OnValidate()
        {
            phaseIndex = Mathf.Max(0, phaseIndex);
        }
    }
}
