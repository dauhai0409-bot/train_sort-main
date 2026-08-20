using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TrainSort.Train
{
    public class NodeVisualController : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Renderer nodeRenderer;
        [SerializeField] private SpriteRenderer[] highlightSpriteRenderers;
        [SerializeField] private ParticleSystem sparkleParticle;

        [Header("Options")]
        [SerializeField] private bool autoCacheChildRenderers = true;

        private readonly Dictionary<SpriteRenderer, Color> highlightOriginalColors = new Dictionary<SpriteRenderer, Color>();
        private int highlightRefCount;
        private Color baseColor = Color.white;
        private Coroutine feedbackRoutine;

        private void Awake()
        {
            if (nodeRenderer == null)
            {
                nodeRenderer = GetComponent<Renderer>();
            }

            if ((highlightSpriteRenderers == null || highlightSpriteRenderers.Length == 0) && autoCacheChildRenderers)
            {
                highlightSpriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            }

            if (sparkleParticle == null)
            {
                sparkleParticle = GetComponentInChildren<ParticleSystem>(true);
            }
        }

        public void SetBaseColor(Color color)
        {
            baseColor = color;
            if (nodeRenderer != null && feedbackRoutine == null)
            {
                Material targetMaterial = GetRendererMaterial();
                if (targetMaterial != null)
                {
                    targetMaterial.color = color;
                }
            }
        }

        public void PlayFeedback(Color color, float duration)
        {
            if (!isActiveAndEnabled)
                return;

            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            feedbackRoutine = StartCoroutine(FeedbackRoutine(color, duration));
        }

        private IEnumerator FeedbackRoutine(Color color, float duration)
        {
            Material targetMaterial = GetRendererMaterial();
            if (targetMaterial != null)
            {
                targetMaterial.color = color;
            }

            yield return new WaitForSeconds(duration);

            targetMaterial = GetRendererMaterial();
            if (targetMaterial != null)
            {
                targetMaterial.color = baseColor;
            }

            feedbackRoutine = null;
        }

        public void PlaySparkle()
        {
            if (sparkleParticle == null)
                return;

            sparkleParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            sparkleParticle.Play(true);
        }

        public bool AddHighlight(Color highlightColor)
        {
            if ((highlightSpriteRenderers == null || highlightSpriteRenderers.Length == 0) && autoCacheChildRenderers)
            {
                highlightSpriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            }

            if (highlightSpriteRenderers == null || highlightSpriteRenderers.Length == 0)
                return false;

            highlightRefCount++;
            if (highlightRefCount == 1)
            {
                CacheHighlightColors();
                foreach (SpriteRenderer renderer in highlightSpriteRenderers)
                {
                    if (renderer == null)
                        continue;

                    renderer.enabled = true; // ensure sprite is visible
                    renderer.color = highlightColor;
                }
            }

            return true;
        }

        public bool RemoveHighlight()
        {
            if (highlightSpriteRenderers == null || highlightSpriteRenderers.Length == 0)
                return false;

            if (highlightRefCount == 0)
                return false;

            highlightRefCount = Mathf.Max(0, highlightRefCount - 1);
            if (highlightRefCount == 0)
            {
                RestoreHighlightColors();
            }

            return true;
        }

        public void ResetHighlight()
        {
            highlightRefCount = 0;
            RestoreHighlightColors();
        }

        private void CacheHighlightColors()
        {
            highlightOriginalColors.Clear();
            if (highlightSpriteRenderers == null)
                return;

            foreach (SpriteRenderer renderer in highlightSpriteRenderers)
            {
                if (renderer == null)
                    continue;

                if (!highlightOriginalColors.ContainsKey(renderer))
                {
                    highlightOriginalColors[renderer] = renderer.color;
                }
            }
        }

        private void RestoreHighlightColors()
        {
            if (highlightSpriteRenderers == null)
                return;

            foreach (SpriteRenderer renderer in highlightSpriteRenderers)
            {
                if (renderer == null)
                    continue;

                if (highlightOriginalColors.TryGetValue(renderer, out Color original))
                {
                    renderer.color = original;
                }
            }

            highlightOriginalColors.Clear();
        }

        private Material GetRendererMaterial()
        {
            if (nodeRenderer == null)
                return null;

            if (Application.isPlaying)
            {
                return nodeRenderer.material;
            }

            return nodeRenderer.sharedMaterial;
        }
    }
}

