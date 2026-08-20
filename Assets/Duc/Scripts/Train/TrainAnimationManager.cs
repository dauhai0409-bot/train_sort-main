using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TrainSort.Train
{
    public class TrainAnimationManager : MonoBehaviour
    {
        public static TrainAnimationManager Instance { get; private set; }

        [SerializeField] private float movementDuration = 0.15f;
        [SerializeField] [Range(0.2f, 1f)] private float stepDelayFactor = 0.85f;
        private readonly Dictionary<TrainCar, TrainAnimationState> animationStates = new Dictionary<TrainCar, TrainAnimationState>();

        public float MovementDuration => Mathf.Max(0.01f, movementDuration);
        public float StepDelay => MovementDuration * Mathf.Clamp(stepDelayFactor, 0.2f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
            }
            else
            {
                Instance = this;
            }
        }

        public void PlayMoveAnimation(TrainCar trainCar, Vector3 targetPosition)
        {
            if (trainCar == null)
                return;

            TrainAnimationState state = GetOrCreateState(trainCar);
            state.Targets.Enqueue(targetPosition);

            if (state.Routine == null)
            {
                state.Routine = StartCoroutine(AnimateQueuedTargets(trainCar, state));
            }
        }

        public void StopMoveAnimation(TrainCar trainCar, bool snapToEnd = false, Vector3? forcedPosition = null)
        {
            if (trainCar == null)
                return;

            if (animationStates.TryGetValue(trainCar, out TrainAnimationState state))
            {
                if (state.Routine != null)
                {
                    StopCoroutine(state.Routine);
                }

                state.Targets.Clear();
                animationStates.Remove(trainCar);
            }

            if (snapToEnd)
            {
                Vector3 finalPosition = forcedPosition ?? trainCar.transform.position;
                trainCar.transform.position = finalPosition;
            }
        }

        private TrainAnimationState GetOrCreateState(TrainCar trainCar)
        {
            if (!animationStates.TryGetValue(trainCar, out TrainAnimationState state))
            {
                state = new TrainAnimationState();
                animationStates[trainCar] = state;
            }

            return state;
        }

        private IEnumerator AnimateQueuedTargets(TrainCar trainCar, TrainAnimationState state)
        {
            Transform targetTransform = trainCar.transform;

            while (state.Targets.Count > 0)
            {
                Vector3 nextTarget = state.Targets.Peek();
                yield return MoveTowardsTarget(trainCar, targetTransform, nextTarget);
                targetTransform.position = nextTarget;
                state.Targets.Dequeue();
            }

            state.Routine = null;
            animationStates.Remove(trainCar);
        }

        private IEnumerator MoveTowardsTarget(TrainCar trainCar, Transform targetTransform, Vector3 targetPosition)
        {
            float sqrThreshold = 0.0001f;
            Vector3 startPos = targetTransform.position;
            float distance = Vector3.Distance(startPos, targetPosition);
            float duration = MovementDuration;

            if (duration <= 0.0001f || distance <= sqrThreshold)
            {
                targetTransform.position = targetPosition;
                yield break;
            }

            float speed = distance / duration;

            while ((targetTransform.position - targetPosition).sqrMagnitude > sqrThreshold)
            {
                Vector3 prevPos = targetTransform.position;
                Vector3 newPos = Vector3.MoveTowards(prevPos, targetPosition, speed * Time.deltaTime);
                targetTransform.position = newPos;

                yield return null;
            }
        }

        private class TrainAnimationState
        {
            public Coroutine Routine;
            public readonly Queue<Vector3> Targets = new Queue<Vector3>();
        }

        public bool IsTrainMoving(TrainCar trainCar)
        {
            if (trainCar == null)
                return false;

            return animationStates.ContainsKey(trainCar);
        }
    }
}

