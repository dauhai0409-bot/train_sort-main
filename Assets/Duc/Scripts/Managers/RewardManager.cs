using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Duc;

namespace TrainSort.Core
{
    public class RewardManager : MonoBehaviour
    {
        #region Singleton
        private static RewardManager instance;
        public static RewardManager Instance => instance;
        #endregion

        [Header("Reward Settings")]
        [SerializeField] private GameObject[] m_RewardCoins;
        [SerializeField] private RectTransform m_TargetTransform;
        [SerializeField] private float m_FlyDuration = 1.5f;
        [SerializeField] private float m_StaggerDelay = 0.1f;
        [SerializeField] private Ease m_FlyEase = Ease.OutQuad;
        
        [Header("Animation Settings")]
        [SerializeField] private float m_ScaleUpDuration = 0.3f;
        [SerializeField] private float m_ScaleDownDuration = 0.2f;
        [SerializeField] private Vector3 m_ScaleUpSize = Vector3.one * 1.2f;
        [SerializeField] private Vector3 m_ScaleDownSize = Vector3.one * 0.8f;
        
        [Header("Coin Spread Settings")]
        [SerializeField] private float m_CoinSpreadX = 50f;
        [SerializeField] private float m_CoinSpreadY = 30f;
        
        [Header("Test Settings")]
        [Header("Particle Settings")]
        [SerializeField] private ParticleSystem[] m_TargetParticles;
        
        [Header("Coin Reward Settings")]
        [SerializeField] private int m_VictoryCoinReward = 50;
        
        private List<GameObject> m_ActiveCoins = new List<GameObject>();
        private Vector3 m_OriginalTargetPosition;
        private Dictionary<GameObject, Vector3> m_OriginalCoinPositions = new Dictionary<GameObject, Vector3>();
        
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
            
            if (m_TargetTransform != null)
            {
                m_OriginalTargetPosition = m_TargetTransform.position;
            }
            
            if (m_RewardCoins != null)
            {
                foreach (var coin in m_RewardCoins)
                {
                    if (coin != null)
                    {
                        coin.SetActive(false);
                        if (!m_OriginalCoinPositions.ContainsKey(coin))
                        {
                            m_OriginalCoinPositions[coin] = coin.transform.position;
                        }
                    }
                }
            }
        }
        
        public void ShowRewardCoins(int coinCount = 10)
        {
            if (m_RewardCoins == null || m_RewardCoins.Length == 0)
            {
                return;
            }
            
            if (m_TargetTransform == null)
            {
                return;
            }
            
            ClearActiveCoins();
            
            int coinsToShow = Mathf.Min(coinCount, m_RewardCoins.Length);
            
            for (int i = 0; i < coinsToShow; i++)
            {
                if (m_RewardCoins[i] != null)
                {
                    StartCoroutine(AnimateSingleCoin(m_RewardCoins[i], i * m_StaggerDelay, i));
                }
            }
        }

        public void ShowVictoryReward()
        {
            ShowRewardCoins(15);
            StartCoroutine(DelayAddCoinDIrectly(2.5f));
        }

        IEnumerator DelayAddCoinDIrectly(float delay)
        {
            yield return new WaitForSeconds(delay);
            AddCoinsDirectly(m_VictoryCoinReward);
        }
        
        public void ShowDefeatReward()
        {
            return;
        }

        public void AddCoinsDirectly(int coinAmount)
        {
            if (coinAmount > 0 && CoinManager.Instance != null)
            {
                CoinManager.Instance.AddCoins(coinAmount);
            }
        }


        public void ShowRewardCoinsFromPosition(int coinCount, Vector3 startPosition, System.Action onFirstCoinReached = null)
        {
            if (m_RewardCoins == null || m_RewardCoins.Length == 0)
            {
                return;
            }
            
            if (m_TargetTransform == null)
            {
                return;
            }
            
            ClearActiveCoins();
            
            int coinsToShow = Mathf.Min(coinCount, m_RewardCoins.Length);
            
            for (int i = 0; i < coinsToShow; i++)
            {
                if (m_RewardCoins[i] != null)
                {
                    bool isFirstCoin = (i == 0);
                    StartCoroutine(AnimateSingleCoinFromPosition(m_RewardCoins[i], startPosition, i * m_StaggerDelay, i, isFirstCoin ? onFirstCoinReached : null));
                }
            }
        }
        
        private IEnumerator AnimateSingleCoin(GameObject coin, float delay, int index)
        {
            yield return new WaitForSeconds(delay);
            
            m_ActiveCoins.Add(coin);
            
            coin.SetActive(true);
            
            coin.transform.localScale = Vector3.zero;
            
            coin.transform.DOScale(Vector3.one, m_ScaleUpDuration)
                .SetEase(Ease.OutBack);
            
            yield return new WaitForSeconds(0.5f);
            
            Vector3 targetPos = m_TargetTransform.position;
            coin.transform.DOMove(targetPos, m_FlyDuration)
                .SetEase(m_FlyEase)
                .OnComplete(() => {
                    PlayTargetParticle(index, targetPos);
                    VibrationManager.Medium();
                    
                    // Play coin collect sound when coin reaches target
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("coin_collect");
                    }
                    
                    coin.transform.DOScale(Vector3.zero, m_ScaleDownDuration)
                        .SetEase(Ease.InBack)
                        .OnComplete(() => {
                            coin.SetActive(false);
                            m_ActiveCoins.Remove(coin);
                        });
                });
        }
        
        private IEnumerator AnimateSingleCoinFromPosition(GameObject coin, Vector3 startPosition, float delay, int index, System.Action onReachedTarget = null)
        {
            yield return new WaitForSeconds(delay);
            
            m_ActiveCoins.Add(coin);
            
            coin.SetActive(true);

            Vector3 randomOffset = new Vector3(
                Random.Range(-m_CoinSpreadX, m_CoinSpreadX), 
                Random.Range(-m_CoinSpreadY, m_CoinSpreadY),  
                0f                                         
            );
            coin.transform.position = startPosition + randomOffset;
            coin.transform.localScale = Vector3.zero;
            
            
            coin.transform.DOScale(Vector3.one, m_ScaleUpDuration)
                .SetEase(Ease.OutBack);
            
            yield return new WaitForSeconds(0.5f);
            
            Vector3 targetPos = m_TargetTransform.position;
            coin.transform.DOMove(targetPos, m_FlyDuration)
                .SetEase(m_FlyEase)
                .OnComplete(() => {
                    PlayTargetParticle(index, targetPos);
                    VibrationManager.Medium();
                    
                    if (onReachedTarget != null)
                    {
                        onReachedTarget.Invoke();
                    }
                    
                    // Play coin collect sound when coin reaches target
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("coin_collect");
                    }
                    coin.transform.DOScale(Vector3.zero, m_ScaleDownDuration)
                        .SetEase(Ease.InBack)
                        .OnComplete(() => {
                            coin.SetActive(false);
                            m_ActiveCoins.Remove(coin);
                        });
                });
        }

        public void ClearActiveCoins()
        {
            foreach (var coin in m_ActiveCoins)
            {
                if (coin != null)
                {
                    coin.transform.DOKill();
                    coin.SetActive(false);
                }
            }
            m_ActiveCoins.Clear();
        }

        private void PlayTargetParticle(int index, Vector3 position)
        {
            if (m_TargetParticles == null || m_TargetParticles.Length == 0)
            {
                return;
            }

            int safeIndex = index;
            if (safeIndex < 0)
            {
                safeIndex = 0;
            }
            if (safeIndex >= m_TargetParticles.Length)
            {
                safeIndex = safeIndex % m_TargetParticles.Length;
            }

            ParticleSystem ps = m_TargetParticles[safeIndex];
            if (ps == null)
            {
                return;
            }

            Transform t = ps.transform;
            t.position = position;
            ps.gameObject.SetActive(true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play();
        }

        public void SetTargetTransform(RectTransform target)
        {
            m_TargetTransform = target;
            if (target != null)
            {
                m_OriginalTargetPosition = target.position;
            }
        }

        public void UpdateTargetPosition()
        {
            if (m_TargetTransform != null)
            {
                m_OriginalTargetPosition = m_TargetTransform.position;
            }
        }
 
        public int GetActiveCoinCount()
        {
            return m_ActiveCoins.Count;
        }

        public bool IsAnimating()
        {
            return m_ActiveCoins.Count > 0;
        }
        
        public void ResetAllCoins()
        {
            ClearActiveCoins();
            
            if (m_RewardCoins != null)
            {
                foreach (var coin in m_RewardCoins)
                {
                    if (coin != null)
                    {
                        coin.transform.DOKill();
                        
                        if (m_OriginalCoinPositions.ContainsKey(coin))
                        {
                            coin.transform.position = m_OriginalCoinPositions[coin];
                        }
                        
                        coin.transform.localScale = Vector3.one;
                        
                        coin.SetActive(false);
                    }
                }
            }
        }
        
        private void OnDestroy()
        {
            ClearActiveCoins();
            
            if (m_RewardCoins != null)
            {
                foreach (var coin in m_RewardCoins)
                {
                    if (coin != null)
                    {
                        coin.transform.DOKill();
                    }
                }
            }
        }
    }
}
