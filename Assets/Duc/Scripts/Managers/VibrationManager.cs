using UnityEngine;
using UnityEngine.UI;

namespace Duc
{
    public class VibrationManager : MonoBehaviour
    {
        #region Singleton
        private static VibrationManager m_Instance;
        public static VibrationManager Instance
        {
            get
            {
                if (m_Instance == null)
                {
                    m_Instance = FindObjectOfType<VibrationManager>();
                    if (m_Instance == null)
                    {
                        GameObject go = new GameObject("VibrationManager");
                        m_Instance = go.AddComponent<VibrationManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return m_Instance;
            }
        }
        #endregion

        private const string PREF_VIBRATION_ENABLED = "VibrateEnabled";
        public System.Action<bool> OnVibrationEnabledChanged;

        [Header("Settings")]
        [SerializeField] private bool m_EnableVibration = true;

        // [Header("UI")]
        // [SerializeField] private Image imageOn;
        // [SerializeField] private Image imageOff;

        [Header("Anti Spam")]
        [SerializeField] private float vibrateCooldown = 0.1f;
        private float lastVibrateTime;

        private void Awake()
        {
            if (m_Instance == null)
            {
                m_Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadSettings();
                // UpdateUI();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        #region Settings
        private void LoadSettings()
        {
            m_EnableVibration = PlayerPrefs.GetInt(PREF_VIBRATION_ENABLED, 1) == 1;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetInt(PREF_VIBRATION_ENABLED, m_EnableVibration ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void ToggleVibration()
        {
            m_EnableVibration = !m_EnableVibration;
            SaveSettings();
            OnVibrationEnabledChanged?.Invoke(m_EnableVibration);
            // UpdateUI();
        }

        public bool IsEnabled => m_EnableVibration;
        #endregion

        #region Public API (STATIC CALL)
        public static void Light()  => Instance.InternalVibrate(15, 30);
        public static void Medium() => Instance.InternalVibrate(35, 200);
        public static void Strong() => Instance.InternalVibrate(60, 255);

        public static void Vibrate(long ms = 20)
        {
            Instance.InternalVibrate(ms, 60);
        }
        #endregion

        #region Core
        private void InternalVibrate(long ms, int amplitude)
        {
            if (!m_EnableVibration) return;
            if (Time.time - lastVibrateTime < vibrateCooldown) return;

            lastVibrateTime = Time.time;

#if UNITY_ANDROID && !UNITY_EDITOR
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            {
                if (vibrator == null) return;

                try
                {
                    using (AndroidJavaClass vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect"))
                    {
                        AndroidJavaObject effect =
                            vibrationEffect.CallStatic<AndroidJavaObject>(
                                "createOneShot",
                                ms,
                                Mathf.Clamp(amplitude, 1, 255)
                            );

                        vibrator.Call("vibrate", effect);
                    }
                }
                catch
                {
                    // Fallback cho máy Android cũ
                    vibrator.Call("vibrate", ms);
                }
            }
#elif UNITY_IOS && !UNITY_EDITOR
            HapticFeedback.Generate(HapticFeedback.HapticFeedbackType.LightImpact);
#endif
        }
        #endregion

        // private void UpdateUI()
        // {
        //     if (imageOn != null)
        //         imageOn.gameObject.SetActive(m_EnableVibration);

        //     if (imageOff != null)
        //         imageOff.gameObject.SetActive(!m_EnableVibration);
        // }
    }
}
