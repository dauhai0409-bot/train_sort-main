using UnityEngine;
using TrainSort.Data;

namespace TrainSort.Core
{
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }
        [SerializeField] private Camera[] targetCameras;
        [SerializeField] private float defaultSize = 12f;
        [SerializeField] private bool applyOnAwake = true;

        [Header("Shake (Size Pulse)")]
        [Tooltip("Thời gian rung size (giật rồi trả)")]
        [SerializeField] private float defaultShakeDuration = 0.12f;
        [Tooltip("Biên độ rung theo tỉ lệ size/FOV (ví dụ 0.04 = ±4%)")]
        [SerializeField] private float defaultShakePercent = 0.04f;

        public float CurrentSize => currentSize;

        private float currentSize;
        private Coroutine shakeRoutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (targetCameras == null || targetCameras.Length == 0)
            {
                Camera selfCam = GetComponent<Camera>();
                if (selfCam != null)
                {
                    targetCameras = new Camera[] { selfCam };
                }
            }

            currentSize = ReadCameraSize();
            if (applyOnAwake)
            {
                ApplySize(currentSize);
            }
        }

        public void ApplyLevelCameraSettings(LevelData levelData)
        {
            if (levelData == null)
            {
                return;
            }

            SetCameraSize(levelData.cameraSize);
        }

        public void SetCameraSize(float size)
        {
            currentSize = Mathf.Max(0.1f, size);
            ApplySize(currentSize);
        }

        public float ReadCameraSize()
        {
            if (targetCameras == null || targetCameras.Length == 0 || targetCameras[0] == null)
            {
                return defaultSize;
            }

            Camera mainCam = targetCameras[0];
            return mainCam.orthographic ? mainCam.orthographicSize : mainCam.fieldOfView;
        }

        private void ApplySize(float size)
        {
            if (targetCameras == null || targetCameras.Length == 0)
            {
                return;
            }

            for (int i = 0; i < targetCameras.Length; i++)
            {
                Camera cam = targetCameras[i];
                if (cam == null) continue;

                if (cam.orthographic)
                {
                    cam.orthographicSize = size;
                }
                else
                {
                    cam.fieldOfView = size;
                }
            }
        }

        #region Camera Shake (Size Pulse)
        public void ShakeCamera(float duration = -1f, float percent = -1f)
        {
            float shakeDuration = duration > 0f ? duration : defaultShakeDuration;
            float shakePercent = percent > 0f ? percent : defaultShakePercent;

            // Đảm bảo có danh sách camera
            if (targetCameras == null || targetCameras.Length == 0)
            {
                targetCameras = FindObjectsOfType<Camera>(includeInactive: true);
                if (targetCameras == null || targetCameras.Length == 0)
                    return;
            }

            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
            }
            shakeRoutine = StartCoroutine(ShakeSizeRoutine(shakeDuration, shakePercent));
        }

        private System.Collections.IEnumerator ShakeSizeRoutine(float duration, float percent)
        {
            if (targetCameras == null || targetCameras.Length == 0)
                yield break;

            if (percent == 0f)
                yield break;

            float absPercent = Mathf.Abs(percent);
            int camCount = targetCameras.Length;
            float[] originalSizes = new float[camCount];
            bool[] isOrtho = new bool[camCount];

            // Lấy size gốc từ LevelData hiện tại (ưu tiên), nếu không có thì dùng defaultSize
            float levelBaseSize = defaultSize;
            if (GameManager.Instance != null && GameManager.Instance.CurrentLevelData != null)
            {
                levelBaseSize = Mathf.Max(0.1f, GameManager.Instance.CurrentLevelData.cameraSize);
            }

            for (int i = 0; i < camCount; i++)
            {
                Camera cam = targetCameras[i];
                if (cam == null) continue;
                isOrtho[i] = cam.orthographic;

                float currentSizeValue = cam.orthographic ? cam.orthographicSize : cam.fieldOfView;
                if (currentSizeValue <= 0f)
                {
                    currentSizeValue = levelBaseSize; 
                }

                originalSizes[i] = currentSizeValue;
            }

            float halfDuration = Mathf.Max(0.01f, duration * 0.5f);
            float t = 0f;

            while (t < halfDuration)
            {
                t += Time.deltaTime;
                float lerp = Mathf.Clamp01(t / halfDuration);
                float scale = 1f + absPercent * lerp; 
                ApplySizeScale(isOrtho, originalSizes, scale);
                yield return null;
            }

            t = 0f;
            while (t < halfDuration)
            {
                t += Time.deltaTime;
                float lerp = Mathf.Clamp01(t / halfDuration);
                float scale = 1f + absPercent * (1f - lerp); 
                ApplySizeScale(isOrtho, originalSizes, scale);
                yield return null;
            }

            ApplySizeScale(isOrtho, originalSizes, 1f);

            float restoreSize = levelBaseSize;
            if (restoreSize <= 0f)
            {
                restoreSize = defaultSize;
            }
            ApplyConstantSize(isOrtho, restoreSize);
            shakeRoutine = null;
        }

        private void ApplySizeScale(bool[] isOrtho, float[] baseSizes, float scale)
        {
            for (int i = 0; i < baseSizes.Length; i++)
            {
                Camera cam = targetCameras[i];
                if (cam == null) continue;

                float targetSize = baseSizes[i] * scale;
                if (isOrtho[i])
                {
                    cam.orthographicSize = targetSize;
                }
                else
                {
                    cam.fieldOfView = Mathf.Max(1f, targetSize);
                }
            }
        }

        private void ApplyConstantSize(bool[] isOrtho, float size)
        {
            for (int i = 0; i < targetCameras.Length; i++)
            {
                Camera cam = targetCameras[i];
                if (cam == null) continue;

                if (isOrtho[i])
                {
                    cam.orthographicSize = size;
                }
                else
                {
                    cam.fieldOfView = Mathf.Max(1f, size);
                }
            }
        }
        #endregion
    }
}


