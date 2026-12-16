using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>
    /// Bữa ăn + khát nước của bé (Dat 16/12: "bé ăn từ từ, menu đa dạng... bé khát nước thì đến bờ hồ uống nước").
    /// Lưu trong PetData (bản 15); bé mất thì mất theo. null = file cũ, MealService tự tạo.
    /// </summary>
    public sealed class MealData
    {
        /// <summary>0..1: khát tới đâu (≥ ngưỡng thì bé tự ra bờ hồ uống nước).</summary>
        public float Thirst;
        public DateTime UpdatedUtc;

        /// <summary>Lần cuối bé uống nước ở hồ / uống sữa.</summary>
        public DateTime LastDrinkUtc;

        /// <summary>Số bữa đã ăn theo từng món (chỉ số = FoodKind).</summary>
        public List<int> Counts = new List<int>();

        /// <summary>Món ăn gần nhất (FoodKind), -1 = chưa ăn bữa nào.</summary>
        public int LastFood = -1;

        /// <summary>Số lần bé ra hồ uống nước.</summary>
        public int PondDrinks;
    }
}
