using UnityEngine;
using System;
using System.Collections;
using TrainSort.Data;
using TMPro;

namespace TrainSort.Core
{
    public class TimeManager : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float defaultTimeLimit = 60f;
        [SerializeField] private bool autoStartOnLoad = true;
        [SerializeField] private bool pauseOnStart = false;
        public bool AutoStartOnLoad => autoStartOnLoad;

        public event Action<float> OnTimeChanged;
        public event Action OnTimeUp;
        public event Action<float> OnTimeFreezeChanged;

        public float CurrentTime { get; private set; }
        public float TimeLimit { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsPaused { get; private set; }
        public float RemainingFreezeTime { get; private set; }
        public float TotalFreezeTime { get; private set; }
        public bool IsFreezing { get; private set; }

        private static TimeManager instance;
        public static TimeManager Instance => instance;
        
        private Coroutine activeFreezeRoutine;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            // Freeze và Hammer count được quản lý bởi BoostManager
        }
  
        private void Update()
        {
            if (!IsRunning || IsPaused)
                return;

            CurrentTime -= Time.deltaTime;

            if (CurrentTime <= 0f)
            {
                CurrentTime = 0f;
                IsRunning = false;
                OnTimeChanged?.Invoke(CurrentTime);
                OnTimeUp?.Invoke();
                return;
            }

            OnTimeChanged?.Invoke(CurrentTime);
        }

        public void ApplyLevelTimeSettings(LevelData levelData)
        {
            if (levelData == null)
            {
                SetTimeLimit(defaultTimeLimit);
                return;
            }

            SetTimeLimit(levelData.timeLimit);
        }

        public void SetTimeLimit(float timeLimit)
        {
            TimeLimit = Mathf.Max(0f, timeLimit);
            CurrentTime = TimeLimit;
            OnTimeChanged?.Invoke(CurrentTime);
        }

        public void StartTimer()
        {
            if (TimeLimit <= 0f)
            {
                return;
            }

            IsRunning = true;
            if (IsFreezing)
            {
                IsPaused = true;
            }
            else
            {
                IsPaused = false;
            }
        }

        public void StopTimer()
        {
            IsRunning = false;
            IsPaused = false;
        }

        public void PauseTimer()
        {
            if (IsRunning)
            {
                IsPaused = true;
            }
        }

        public void ResumeTimer()
        {
            if (IsRunning)
            {
                IsPaused = false;
            }
        }

        public void ResetTimer()
        {
            CurrentTime = TimeLimit;
            IsRunning = false;
            IsPaused = false;
            OnTimeChanged?.Invoke(CurrentTime);
        }

        public void AddTime(float additionalTime)
        {
            CurrentTime = Mathf.Max(0f, CurrentTime + additionalTime);
            OnTimeChanged?.Invoke(CurrentTime);
        }

        public float ReadTimeLimit()
        {
            return TimeLimit;
        }

        public void FreezeTimer(int timeFreeze)
        {
            // Kiểm tra freeze count từ BoostManager
            if (BoostManager.Instance == null || !BoostManager.Instance.CanUseFreeze())
                return;

            if (IsFreezing)
                return;

            if (timeFreeze <= 0)
                return;

            if (!BoostManager.Instance.UseFreeze())
                return;

            TotalFreezeTime = timeFreeze;
            RemainingFreezeTime = timeFreeze;
            IsFreezing = true;
            OnTimeFreezeChanged?.Invoke(RemainingFreezeTime);
            
            if (activeFreezeRoutine != null)
            {
                StopCoroutine(activeFreezeRoutine);
            }
            activeFreezeRoutine = StartCoroutine(DelayFreezeTimer(timeFreeze));
        }

        IEnumerator DelayFreezeTimer(int timeFreeze)
        {
            if (IsRunning)
            {
                PauseTimer();
            }
            else
            {
                IsPaused = true;
            }
            
            float elapsed = 0f;
            while (elapsed < timeFreeze)
            {
                elapsed += Time.deltaTime;
                RemainingFreezeTime = Mathf.Max(0f, timeFreeze - elapsed);
                OnTimeFreezeChanged?.Invoke(RemainingFreezeTime);
                yield return null;
            }
            
            RemainingFreezeTime = 0f;
            TotalFreezeTime = 0f;
            IsFreezing = false;
            OnTimeFreezeChanged?.Invoke(RemainingFreezeTime);
            
            ResumeTimer();
            activeFreezeRoutine = null;
        }
        
        public void CancelActiveFreeze(bool resumeTimerAfterCancel = false)
        {
            if (!IsFreezing && RemainingFreezeTime <= 0f && activeFreezeRoutine == null)
            {
                return;
            }
            
            if (activeFreezeRoutine != null)
            {
                StopCoroutine(activeFreezeRoutine);
                activeFreezeRoutine = null;
            }
            
            RemainingFreezeTime = 0f;
            TotalFreezeTime = 0f;
            IsFreezing = false;
            OnTimeFreezeChanged?.Invoke(RemainingFreezeTime);
            
            if (resumeTimerAfterCancel)
            {
                ResumeTimer();
            }
            
            IsPaused = false;
        }
    }
}

