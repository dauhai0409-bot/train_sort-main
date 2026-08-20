using UnityEngine;

namespace TrainSort.Data
{
    [CreateAssetMenu(fileName = "TrainTypeData", menuName = "TrainSort/Data/TrainTypeData", order = 1)]
    public class TrainTypeData : ScriptableObject
    {
        [Header("Train Identification")]
        public int trainID = 1;

        [Header("Visual")]
        public Material trainMaterial;

        [Header("Display")]
        public string trainName = "Train Car";
        
        [Header("Hidden Train Settings")]
        public Material hiddenMaterial;

        [Header("Rock Train Settings")]
        public Material rockMaterial;

    }
}
