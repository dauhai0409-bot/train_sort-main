using System.Collections;
using TMPro;
using UnityEngine;
using TrainSort.Data;
using TrainSort.Train.SpecialTrains;
using TrainSort.Core;
using DG.Tweening;
using Duc;

namespace TrainSort.Train
{
    public class TrainCar : MonoBehaviour
    {
        [Header("Train Data")]
        [SerializeField] private TrainTypeData trainTypeData;
        
        [Header("Grid Position")]
        [SerializeField] private Vector2Int currentGridPosition;
        
        [Header("Direction")]
        [SerializeField] private int direction = 0;

        [Header("Visual")]
        [SerializeField] private Renderer trainRenderer;
        [SerializeField] private TrailRenderer trailRenderer;
        [SerializeField] private GameObject questionMarkObject;
        [SerializeField] private GameObject iceOverlayObject;
        [SerializeField] private TMP_Text iceCountLabel;
        [SerializeField] private GameObject lockOverlayObject;
        [SerializeField] private Animator lockAnimator;
        [SerializeField] private GameObject keyObject;
        [SerializeField] private GameObject bombOverlayObject;
        [SerializeField] private TMP_Text bombCountLabel;
        [SerializeField] private Animator bombAnimator;
        [SerializeField] private ParticleSystem bombParticle;
        [SerializeField] private ParticleSystem iceBreakParticle;
        [SerializeField] private ParticleSystem proofParticle;
        [SerializeField] private ParticleSystem hammerParticle;
        [SerializeField] private GameObject hammerAnimObject;
        [SerializeField] private Animation hammerAnimation;
        
        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private float fullTrainAnimationDuration = 0.6f;

        [Header("Rotation")]
        [SerializeField] private float rotationDuration = 0.12f;
        [SerializeField] private AnimationCurve rotationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Coroutine rotationCoroutine;
        private Tween bombBlinkTween;
        private Color originalBombTextColor = Color.white;
        private static readonly int IsTappingHash = Animator.StringToHash("isTapping");
        private static readonly int MovementTriggerHash = Animator.StringToHash("Movement");
        private static readonly int StopMovementTriggerHash = Animator.StringToHash("StopMovement");
        private static readonly int CannotMoveTriggerHash = Animator.StringToHash("CanNotMoveWhenChoosingDestinationNode");
        private static readonly int FullTrainTriggerHash = Animator.StringToHash("FullTrain");
        private static readonly int UnlockTriggerHash = Animator.StringToHash("Unlock");
        private static readonly int HammerAttackTriggerHash = Animator.StringToHash("HammerAttack");
        private static readonly int DieTriggerHash = Animator.StringToHash("Die");

        public TrainTypeData TrainTypeData => trainTypeData;
        public Vector2Int CurrentGridPosition => currentGridPosition;
        public int Direction => direction;
        public int TrainID => trainTypeData != null ? trainTypeData.trainID : -1;
        public GameObject QuestionMarkObject => questionMarkObject;
        public TMP_Text IceCountLabel => iceCountLabel;
        public GameObject LockOverlayObject => lockOverlayObject;

        [Header("Overlay Base Rotation")]
        [SerializeField] private Vector3 questionMarkBaseEuler = new Vector3(90f, -90f, 0f);
        [SerializeField] private Vector3 iceLabelBaseEuler = new Vector3(90f, -90f, 0f);
        [SerializeField] private Vector3 lockOverlayBaseEuler = new Vector3(90f, -90f, 0f);
        [SerializeField] private Vector3 bombLabelBaseEuler = new Vector3(90f, -90f, 0f);
        public Vector3 QuestionMarkBaseEuler => questionMarkBaseEuler;
        public Vector3 IceLabelBaseEuler => iceLabelBaseEuler;
        public Vector3 LockOverlayBaseEuler => lockOverlayBaseEuler;
        public Vector3 BombLabelBaseEuler => bombLabelBaseEuler;
        public GameObject BombOverlayObject => bombOverlayObject;
        public TMP_Text BombCountLabel => bombCountLabel;
        public bool IsMoving { get; private set; }
        
        public bool ShouldDisablePathfinding
        {
            get
            {
                if (SpecialTrainBehaviorManager.Instance == null)
                    return false;
                
                return SpecialTrainBehaviorManager.Instance.ShouldDisablePathfinding(this);
            }
        }

        private void Awake()
        {
            if (trainRenderer == null)
            {
                trainRenderer = GetComponent<Renderer>();
            }
            
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (hammerAnimObject == null)
            {
                Transform hammerTransform = transform.Find("HammerAnim");
                if (hammerTransform != null)
                {
                    hammerAnimObject = hammerTransform.gameObject;
                }
            }

            if (hammerAnimation == null && hammerAnimObject != null)
            {
                hammerAnimation = hammerAnimObject.GetComponent<Animation>();
            }
            
            if (bombCountLabel != null)
            {
                originalBombTextColor = bombCountLabel.color;
            }
        }
        
        private void OnDestroy()
        {
            if (bombBlinkTween != null)
            {
                bombBlinkTween.Kill();
            }
            
            if (SpecialTrainBehaviorManager.Instance != null)
            {
                SpecialTrainBehaviorManager.Instance.UnregisterTrain(this);
            }
        }
        
        private void Update()
        {
            UpdateMaterial();
        }

        public void Initialize(TrainTypeData data, Vector2Int gridPos, int dir, TrainSpecialType specialType = TrainSpecialType.Normal)
        {
            trainTypeData = data;
            currentGridPosition = gridPos;
            direction = dir;

            if (bombBlinkTween != null)
            {
                bombBlinkTween.Kill();
                bombBlinkTween = null;
                if (bombCountLabel != null)
                    bombCountLabel.color = originalBombTextColor;
            }

            if (SpecialTrainBehaviorManager.Instance != null)
            {
                SpecialTrainBehaviorManager.Instance.RegisterTrain(this, trainTypeData, specialType);
            }

            UpdateMaterial();

            ApplyRotationInstant();
        }
        
        private void UpdateMaterial()
        {
            if (trainRenderer == null)
                return;
            
            Material materialToUse = trainTypeData?.trainMaterial;
            
            if (SpecialTrainBehaviorManager.Instance != null)
            {
                materialToUse = SpecialTrainBehaviorManager.Instance.GetCurrentMaterial(this, materialToUse);
            }
            
            if (materialToUse != null)
            {
                trainRenderer.material = materialToUse;
                
                if (trailRenderer != null && materialToUse.HasProperty("_Color"))
                {
                    Color trainColor = materialToUse.color;
                    trailRenderer.startColor = trainColor;
                }
            }
        }

        public void MoveToGridPosition(Vector2Int newGridPos, Vector3 worldPosition, bool instant = false)
        {
            currentGridPosition = newGridPos;
            
            if (SpecialTrainBehaviorManager.Instance != null)
            {
                SpecialTrainBehaviorManager.Instance.OnTrainMoved(this, newGridPos);
            }
            
            bool hasManager = TrainAnimationManager.Instance != null;
            bool shouldAnimate = Application.isPlaying && !instant && hasManager;

            if (shouldAnimate)
            {
                TrainAnimationManager.Instance.PlayMoveAnimation(this, worldPosition);
            }
            else
            {
                if (hasManager)
                {
                    TrainAnimationManager.Instance.StopMoveAnimation(this, true, worldPosition);
                }
                transform.position = worldPosition;
            }
            
            UpdateMaterial();
        }

        public void PlayShuffleAnimation(Vector2Int newGridPos, Vector3 worldPosition, float duration = 0.8f)
        {
            currentGridPosition = newGridPos;
            
            if (SpecialTrainBehaviorManager.Instance != null)
            {
                SpecialTrainBehaviorManager.Instance.OnTrainMoved(this, newGridPos);
            }

            if (TrainAnimationManager.Instance != null)
            {
                TrainAnimationManager.Instance.StopMoveAnimation(this, false);
            }

            transform.DOKill();
            transform.DOMove(worldPosition, duration).SetEase(Ease.InOutQuad);
            
            UpdateMaterial();
        }

        public void SetDirection(int newDirection, bool smooth = true)
        {
            newDirection = ((newDirection % 4) + 4) % 4;
            if (direction == newDirection)
                return;

            int oldDirection = direction;
            direction = newDirection;

            int diff = direction - oldDirection;
            if (diff > 2) diff -= 4;
            if (diff < -2) diff += 4;
            float textRotationZ = diff * 90f;

            bool isOldHorizontal = (oldDirection == 0 || oldDirection == 2);
            bool isNewHorizontal = (newDirection == 0 || newDirection == 2);
            bool needsSmoothRotation = isOldHorizontal != isNewHorizontal;

            if (!Application.isPlaying || !smooth || rotationDuration <= 0f || !needsSmoothRotation)
            {
                ApplyRotationInstant(textRotationZ);
                return;
            }

            if (!isActiveAndEnabled)
            {
                ApplyRotationInstant(textRotationZ);
                return;
            }

            Quaternion targetRotation = GetRotationForDirection(direction);
            if (rotationCoroutine != null)
            {
                StopCoroutine(rotationCoroutine);
            }
            rotationCoroutine = StartCoroutine(SmoothRotate(targetRotation, textRotationZ));
        }

        private void ApplyRotationInstant(float textRotationZ = 0f)
        {
            transform.rotation = GetRotationForDirection(direction);
            if (textRotationZ != 0f && bombCountLabel != null)
            {
                bombCountLabel.transform.localRotation *= Quaternion.Euler(0f, 0f, textRotationZ);
            }
        }

        private Quaternion GetRotationForDirection(int dir)
        {
            float angle = dir * 90f;
            return Quaternion.Euler(0f, angle, 0f);
        }

        private IEnumerator SmoothRotate(Quaternion targetRotation, float textRotationZ = 0f)
        {
            Quaternion startRotation = transform.rotation;
            
            Quaternion bombStartRot = Quaternion.identity;
            Quaternion bombTargetRot = Quaternion.identity;
            
            if (textRotationZ != 0f && bombCountLabel != null)
            {
                bombStartRot = bombCountLabel.transform.localRotation;
                bombTargetRot = bombStartRot * Quaternion.Euler(0f, 0f, textRotationZ);
            }

            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, rotationDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = rotationCurve != null ? rotationCurve.Evaluate(t) : t;
                
                transform.rotation = Quaternion.Slerp(startRotation, targetRotation, eased);
                
                if (textRotationZ != 0f && bombCountLabel != null)
                {
                    bombCountLabel.transform.localRotation = Quaternion.Slerp(bombStartRot, bombTargetRot, eased);
                }
                
                yield return null;
            }

            transform.rotation = targetRotation;
            if (textRotationZ != 0f && bombCountLabel != null)
            {
                bombCountLabel.transform.localRotation = bombTargetRot;
            }
            rotationCoroutine = null;
        }

        public Vector2Int GetDirectionVector()
        {
            switch (direction)
            {
                case 0: return Vector2Int.right;  
                case 1: return Vector2Int.down;     
                case 2: return Vector2Int.left;    
                case 3: return Vector2Int.up;      
                default: return Vector2Int.right;
            }
        }

        public void SetQuestionMarkActive(bool active)
        {
            if (questionMarkObject != null)
            {
                questionMarkObject.SetActive(active);
            }
        }

        public void SetIceOverlayActive(bool active)
        {
            if (iceOverlayObject != null)
            {
                iceOverlayObject.SetActive(active);
            }

            if (iceCountLabel != null)
            {
                iceCountLabel.gameObject.SetActive(active);
            }
        }

        public void SetIceCountText(int count)
        {
            if (iceCountLabel == null)
                return;

            if (count > 0)
            {
                iceCountLabel.text = count.ToString();
                iceCountLabel.gameObject.SetActive(true);
            }
            else
            {
                iceCountLabel.text = string.Empty;
                iceCountLabel.gameObject.SetActive(false);
            }
        }

        public void SetLockOverlayActive(bool active)
        {
            if (lockOverlayObject != null)
            {
                lockOverlayObject.SetActive(active);
            }
        }

        public void SetKeyObjectActive(bool active)
        {
            if (keyObject != null)
            {
                keyObject.SetActive(active);
            }
        }

        public void SetBombOverlayActive(bool active)
        {
            if (bombOverlayObject != null)
            {
                bombOverlayObject.SetActive(active);
            }

            if (bombCountLabel != null)
            {
                bombCountLabel.gameObject.SetActive(active);
            }
        }

        public void SetBombCountText(int count)
        {
            if (bombCountLabel != null)
            {
                if (count > 0)
                {
                    bombCountLabel.text = count.ToString();
                    bombCountLabel.gameObject.SetActive(true);
                    
                    if (count <= 1)
                    {
                        bombCountLabel.color = Color.red;
                    }
                    else
                    {
                        bombCountLabel.color = originalBombTextColor;
                    }
                }
                else
                {
                    bombCountLabel.text = string.Empty;
                    bombCountLabel.gameObject.SetActive(false);
                    bombCountLabel.color = originalBombTextColor;
                }
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBombWarningPopup(count == 1);
            }
        }

        public void TriggerBombExplodeWarning()
        {
            if (bombAnimator != null)
            {
                bombAnimator.SetTrigger("Explode");
            }
        }

        public void TriggerBombExplosionSequence(System.Action onComplete)
        {
            StartCoroutine(BombExplosionRoutine(onComplete));
        }

        private IEnumerator BombExplosionRoutine(System.Action onComplete)
        {
            animator.SetTrigger(DieTriggerHash);
            yield return new WaitForSeconds(0.4f);

            if (bombParticle != null)
            {
                bombParticle.Stop();
                bombParticle.Play();
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("hammer_destroy");
            }
            
            yield return new WaitForSeconds(0.2f);
            
            if (bombOverlayObject != null)
            {
                bombOverlayObject.SetActive(false);
            }
            
            yield return new WaitForSeconds(1f);
            
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBombWarningPopup(false);
            }
            
            onComplete?.Invoke();
        }

        public void PlayIceBreakParticle()
        {
            if (iceBreakParticle != null)
            {
                iceBreakParticle.Stop();
                iceBreakParticle.Play();
            }
        }

        public void PlayProofParticle()
        {
            if (proofParticle != null)
            {
                proofParticle.Stop();
                proofParticle.Play();
            }
        }

        public Coroutine PlayUnlockAnimation(System.Action onComplete = null)
        {
            Animator targetAnimator = lockAnimator != null ? lockAnimator : animator;
            
            if (targetAnimator != null)
            {
                targetAnimator.SetTrigger(UnlockTriggerHash);
                
                return StartCoroutine(WaitForUnlockAnimation(targetAnimator, onComplete));
            }
            
            onComplete?.Invoke();
            return null;
        }

        private IEnumerator WaitForUnlockAnimation(Animator targetAnimator, System.Action onComplete)
        {
            if (targetAnimator == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            yield return null;

            AnimatorStateInfo stateInfo = targetAnimator.GetCurrentAnimatorStateInfo(0);
            
            while (targetAnimator != null && targetAnimator.isActiveAndEnabled)
            {
                stateInfo = targetAnimator.GetCurrentAnimatorStateInfo(0);
                
                if (stateInfo.IsName("Unlock") || stateInfo.IsName("Base Layer.Unlock"))
                {
                    yield return new WaitForSeconds(stateInfo.length);
                    break;
                }
                
                yield return null;
            }

            onComplete?.Invoke();
        }

        public void SetColliderEnabled(bool enabled)
        {
            Collider col = GetComponentInChildren<Collider>();
            if (col != null)
            {
                col.enabled = enabled;
            }
        }
        
        public void StartTapAnimation()
        {
            SetTapAnimation(true);
        }
        
        public void StopTapAnimation()
        {
            SetTapAnimation(false);
        }
        
        public void PlayMovementAnimation()
        {
            if (animator == null)
                return;

            SetColliderEnabled(false);
            animator.ResetTrigger(StopMovementTriggerHash);
            animator.ResetTrigger(CannotMoveTriggerHash);
            animator.SetBool(IsTappingHash, false);
            animator.SetTrigger(MovementTriggerHash);
        }
        
        public void PlayStopMovementAnimation()
        {
            if (animator == null)
                return;
            
            animator.ResetTrigger(MovementTriggerHash);
            animator.SetTrigger(StopMovementTriggerHash);
            SetColliderEnabled(true);
        }
        
        public void PlayCannotMoveAnimation()
        {
            if (animator == null)
                return;
            
            animator.SetBool(IsTappingHash, false);
            animator.ResetTrigger(MovementTriggerHash);
            animator.SetTrigger(CannotMoveTriggerHash);
        }
        
        public float PlayFullTrainAnimation()
        {
            if (animator == null)
                return 0f;

            animator.SetBool(IsTappingHash, false);
            animator.ResetTrigger(MovementTriggerHash);
            animator.ResetTrigger(StopMovementTriggerHash);
            animator.ResetTrigger(CannotMoveTriggerHash);
            animator.SetTrigger(FullTrainTriggerHash);

            return Mathf.Max(0f, fullTrainAnimationDuration);
        }

        public Coroutine PlayHammerAnimation(System.Action onComplete = null)
        {
            if (hammerAnimObject != null && !hammerAnimObject.activeSelf)
            {
                hammerAnimObject.SetActive(true);
            }

            return StartCoroutine(PlayHammerAnimationSequence(onComplete));
        }

        private IEnumerator PlayHammerAnimationSequence(System.Action onComplete)
        {
            bool particleStarted = false;
            ParticleSystem particleToPlay = hammerParticle != null ? hammerParticle : proofParticle;
            
            if (hammerAnimation != null)
            {
                hammerAnimation.Play();
                yield return null;
                yield return new WaitForSeconds(0.7f);
                
                if (particleToPlay != null)
                {
                    if (animator != null)
                    {
                        animator.SetTrigger(HammerAttackTriggerHash);
                    }

                    particleToPlay.Stop();
                    particleToPlay.Play();
                    particleStarted = true;
                    
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("hammer_destroy");
                    }

                    if (CameraController.Instance != null)
                    {
                        CameraController.Instance.ShakeCamera();
                    }
                    VibrationManager.Strong();
                }

                while (hammerAnimation != null && hammerAnimation.isPlaying)
                {
                    yield return null;
                }

                if (hammerAnimObject != null && hammerAnimObject.activeSelf)
                {
                    hammerAnimObject.SetActive(false);
                }
            }
            else
            {
                if (particleToPlay != null)
                {
                    if (animator != null)
                    {
                        animator.SetTrigger(HammerAttackTriggerHash);
                    }

                    if (hammerAnimObject != null && hammerAnimObject.activeSelf)
                    {
                        hammerAnimObject.SetActive(false);
                    }

                    particleToPlay.Stop();
                    particleToPlay.Play();
                    particleStarted = true;
                    
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("hammer_destroy");
                    }

                    if (CameraController.Instance != null)
                    {
                        CameraController.Instance.ShakeCamera();
                    }
                    VibrationManager.Strong();
                }
            }

            if (particleStarted && particleToPlay != null)
            {
                yield return StartCoroutine(WaitForParticleComplete(particleToPlay));
            }

            onComplete?.Invoke();
        }

        private IEnumerator WaitForParticleComplete(ParticleSystem particle)
        {
            if (particle == null)
                yield break;

            yield return null;
            while (particle != null && particle.isPlaying)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.1f);
        }
        
        private void SetTapAnimation(bool active)
        {
            if (animator == null)
                return;
            
            animator.SetBool(IsTappingHash, active);
        }

        public void BeginMove()
        {
            IsMoving = true;
            SetColliderEnabled(false);
        }

        public void EndMove()
        {
            IsMoving = false;
            SetColliderEnabled(true);
        }
    }
}