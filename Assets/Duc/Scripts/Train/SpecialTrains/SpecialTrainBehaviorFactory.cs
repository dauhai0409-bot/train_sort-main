using System;
using System.Collections.Generic;
using TrainSort.Data;

namespace TrainSort.Train.SpecialTrains
{
    public static class SpecialTrainBehaviorFactory
    {
        public static ISpecialTrainBehavior CreateBehavior(TrainSpecialType specialType)
        {
            switch (specialType)
            {
                case TrainSpecialType.Hidden:
                    return new HiddenTrainBehavior();
                case TrainSpecialType.Ice:
                    return new IceTrainBehavior();
                case TrainSpecialType.Lock:
                    return new LockTrainBehavior();
                case TrainSpecialType.Key:
                    return new KeyTrainBehavior();
                case TrainSpecialType.Rock:
                    return new RockTrainBehavior();
                case TrainSpecialType.BombStep:
                    return new BombStepTrainBehavior();
                    
                case TrainSpecialType.Normal:
                default:
                    return null; 
            }
        }

        public static bool HasBehavior(TrainSpecialType specialType)
        {
            return specialType != TrainSpecialType.Normal;
        }

        public static IEnumerable<TrainSpecialType> GetSupportedTypes()
        {
            yield return TrainSpecialType.Hidden;
            yield return TrainSpecialType.Ice;
            yield return TrainSpecialType.Lock;
            yield return TrainSpecialType.Key;
            yield return TrainSpecialType.Rock;
            yield return TrainSpecialType.BombStep;
        }
    }
}

