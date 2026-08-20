using System.Collections.Generic;
using UnityEngine;

namespace TrainSort.Train
{
    [RequireComponent(typeof(Collider))]
    public class TunnelArrivalEffect : MonoBehaviour
    {
        private static readonly Dictionary<int, TunnelArrivalEffect> Registry = new Dictionary<int, TunnelArrivalEffect>();

        [SerializeField] private TrainGrid grid;
        [SerializeField] private ParticleSystem arrivalParticle;

        private Collider triggerCollider;
        private Vector2Int gridIndex = new Vector2Int(int.MinValue, int.MinValue);
        private int registryKey;
        private bool isRegistered;

        private void Awake()
        {
            if (arrivalParticle == null)
            {
                arrivalParticle = GetComponentInChildren<ParticleSystem>(true);
            }

            if (grid == null)
            {
                grid = GetComponentInParent<TrainGrid>();
            }

            if (grid == null)
            {
                grid = FindObjectOfType<TrainGrid>();
            }

            triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            Unregister();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            TrainCar train = other.GetComponentInParent<TrainCar>();
            if (train == null)
                return;

            Play();
        }

        private void Register()
        {
            if (grid == null)
                return;

            if (grid == null)
                return;

            gridIndex = grid.WorldToGridPosition(transform.position);
            registryKey = GetRegistryKey(grid, gridIndex);
            Registry[registryKey] = this;
            isRegistered = true;
        }

        private void Unregister()
        {
            if (!isRegistered)
                return;

            Registry.Remove(registryKey);
            registryKey = 0;
            isRegistered = false;
        }

        public void Play()
        {
            if (arrivalParticle == null)
                return;

            arrivalParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            arrivalParticle.Play(true);
        }

        public static TunnelArrivalEffect Find(TrainGrid grid, Vector2Int index)
        {
            if (grid == null)
                return null;

            Registry.TryGetValue(GetRegistryKey(grid, index), out TunnelArrivalEffect effect);
            return effect;
        }

        public static void PlayAt(TrainGrid grid, Vector2Int index)
        {
            Find(grid, index)?.Play();
        }

        private static int GetRegistryKey(TrainGrid grid, Vector2Int index)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + grid.GetHashCode();
                hash = hash * 23 + index.x;
                hash = hash * 23 + index.y;
                return hash;
            }
        }
    }
}

