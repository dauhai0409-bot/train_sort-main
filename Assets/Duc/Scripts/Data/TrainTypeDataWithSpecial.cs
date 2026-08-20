using UnityEngine;
using TrainSort.Train.SpecialTrains;

namespace TrainSort.Data
{
    [System.Obsolete("TrainTypeDataWithSpecial is deprecated. Use TrainTypeData directly with specialType and hiddenMaterial fields.")]
    [CreateAssetMenu(fileName = "TrainTypeDataWithSpecial", menuName = "TrainSort/Data/TrainTypeDataWithSpecial", order = 2)]
    public class TrainTypeDataWithSpecial : TrainTypeData
    {
        // Giữ lại để backward compatibility với code cũ
    }
}

