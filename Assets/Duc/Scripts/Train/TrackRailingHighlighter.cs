using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TrainSort.Train
{
    public enum RailDirection
    {
        Right = 0,      
        Down = 1,       
        Left = 2,       
        Up = 3,        
        UpLeft = 4,     
        UpRight = 5,    
        DownLeft = 6,  
        DownRight = 7,  
        LeftUp = 10,    
        LeftDown = 11,  
        RightUp = 12,   
        RightDown = 13, 
        Horizontal = 8, 
        Vertical = 9   
    }

    public class TrackRailingHighlighter : MonoBehaviour
    {
        [System.Serializable]
        public class RailDirectionData
        {
            public RailDirection direction;
            public List<Renderer> renderers = new List<Renderer>();
        }

        [Header("Rail Directions")]
        [SerializeField] private List<RailDirectionData> railDirections = new List<RailDirectionData>();

        [Header("Materials")]
        [SerializeField] private Material defaultMaterial;
        [SerializeField] private Material highlightMaterial;
        
        [Header("Highlight Settings")]
        [SerializeField] private bool useMaterialPropertyBlock = false;
        [SerializeField] private Color highlightColor = Color.yellow;
        [SerializeField] private float highlightEmission = 1.0f;

        private HashSet<RailDirection> highlightedDirections = new HashSet<RailDirection>();
        private Dictionary<Renderer, Material> originalMaterials = new Dictionary<Renderer, Material>();
        private Dictionary<Renderer, MaterialPropertyBlock> propertyBlocks = new Dictionary<Renderer, MaterialPropertyBlock>();

        private void Reset()
        {
            InitializeDefaultDirections();
        }

        private void OnValidate()
        {
            if (railDirections == null || railDirections.Count == 0)
            {
                InitializeDefaultDirections();
            }
            ApplyMaterials();
        }

        private void InitializeDefaultDirections()
        {
            if (railDirections == null)
            {
                railDirections = new List<RailDirectionData>();
            }

            RailDirection[] defaultDirs = new RailDirection[]
            {
                RailDirection.Right,
                RailDirection.Down,
                RailDirection.Left,
                RailDirection.Up
            };

            foreach (RailDirection dir in defaultDirs)
            {
                bool exists = false;
                foreach (var data in railDirections)
                {
                    if (data.direction == dir)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    railDirections.Add(new RailDirectionData { direction = dir });
                }
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (highlighted)
            {
                HighlightAllDirections();
            }
            else
            {
                ClearAllHighlights();
            }
        }

        public void HighlightAllDirections()
        {
            highlightedDirections.Clear();
            foreach (RailDirection dir in System.Enum.GetValues(typeof(RailDirection)))
            {
                highlightedDirections.Add(dir);
            }
            ApplyMaterials();
        }

        public void ClearAllHighlights()
        {
            highlightedDirections.Clear();
            ApplyMaterials();
        }

        public void HighlightDirection(RailDirection direction, bool highlight = true)
        {
            if (highlight)
            {
                highlightedDirections.Add(direction);
            }
            else
            {
                highlightedDirections.Remove(direction);
            }
            ApplyMaterials();
        }

        public void HighlightDirections(IEnumerable<RailDirection> directions, bool highlight = true)
        {
            if (directions == null)
                return;

            foreach (RailDirection dir in directions)
            {
                if (highlight)
                {
                    highlightedDirections.Add(dir);
                }
                else
                {
                    highlightedDirections.Remove(dir);
                }
            }
            ApplyMaterials();
        }

        public void HighlightDirectionFromTo(Vector2Int from, Vector2Int to)
        {
            Vector2Int delta = to - from;
            RailDirection? direction = GetDirectionFromDelta(delta);
            
            if (direction.HasValue)
            {
                ClearAllHighlights();
                HighlightDirection(direction.Value, true);
            }
        }

        private List<RailDirection> GetDirectionsFromDelta(Vector2Int delta)
        {
            List<RailDirection> directions = new List<RailDirection>();
            
            if (delta.x > 0)
            {
                directions.Add(RailDirection.Right);
            }
            else if (delta.x < 0)
            {
                directions.Add(RailDirection.Left);
            }
            
            if (delta.y > 0)
            {
                directions.Add(RailDirection.Up);
            }
            else if (delta.y < 0)
            {
                directions.Add(RailDirection.Down);
            }
            
            return directions;
        }

        private RailDirection? GetDirectionFromDelta(Vector2Int delta)
        {
            if (delta.x > 0) return RailDirection.Right;
            if (delta.x < 0) return RailDirection.Left;
            if (delta.y > 0) return RailDirection.Up;
            if (delta.y < 0) return RailDirection.Down;
            
            return null;
        }

        private void ApplyMaterials()
        {
            if (defaultMaterial == null || highlightMaterial == null)
                return;

            HashSet<Renderer> renderersToHighlight = new HashSet<Renderer>();
            
            foreach (var railData in railDirections)
            {
                if (railData == null)
                    continue;

                bool shouldHighlight = highlightedDirections.Contains(railData.direction);
                if (shouldHighlight)
                {
                    List<Renderer> renderers = railData.renderers ?? new List<Renderer>();
                    foreach (Renderer renderer in renderers)
                    {
                        if (renderer != null)
                        {
                            renderersToHighlight.Add(renderer);
                        }
                    }
                }
            }

            foreach (var railData in railDirections)
            {
                if (railData == null)
                    continue;

                List<Renderer> renderers = railData.renderers ?? new List<Renderer>();

                foreach (Renderer renderer in renderers)
                {
                    if (renderer == null)
                        continue;

                    bool shouldHighlight = renderersToHighlight.Contains(renderer);
                    Material targetMaterial = shouldHighlight ? highlightMaterial : defaultMaterial;

                    renderer.enabled = true;

                    if (Application.isPlaying)
                    {
                        if (useMaterialPropertyBlock)
                        {
                            if (!propertyBlocks.ContainsKey(renderer))
                            {
                                propertyBlocks[renderer] = new MaterialPropertyBlock();
                            }
                            
                            MaterialPropertyBlock block = propertyBlocks[renderer];
                            renderer.GetPropertyBlock(block);
                            
                            if (shouldHighlight)
                            {
                                block.SetColor("_Color", highlightColor);
                                block.SetColor("_EmissionColor", highlightColor * highlightEmission);
                                block.SetFloat("_EmissionIntensity", highlightEmission);
                            }
                            else
                            {
                                block.SetColor("_Color", Color.white);
                                block.SetColor("_EmissionColor", Color.black);
                                block.SetFloat("_EmissionIntensity", 0f);
                            }
                            
                            renderer.SetPropertyBlock(block);
                        }
                        else
                        {
                            if (targetMaterial != null)
                            {
                                if (!originalMaterials.ContainsKey(renderer))
                                {
                                    originalMaterials[renderer] = renderer.sharedMaterial;
                                }
                                
                                renderer.material = targetMaterial;
                                renderer.enabled = true;
                            }
                        }
                    }
                    else
                    {
                        renderer.sharedMaterial = targetMaterial;
                    }
                }
            }
        }
    }
}
