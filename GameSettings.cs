using Godot;
using System.Collections.Generic;

namespace PinoyPoly
{
    public static class GameSettings
    {
        public static List<string> PlayerNames { get; set; } = new List<string>();
        public static List<Color> PlayerColors { get; set; } = new List<Color>();
        public static List<bool> PlayerIsAI { get; set; } = new List<bool>();

        public static void Clear()
        {
            PlayerNames.Clear();
            PlayerColors.Clear();
            PlayerIsAI.Clear();
        }

        public static void AddPlayer(string name, Color color, bool isAI = false)
        {
            PlayerNames.Add(name);
            PlayerColors.Add(color);
            PlayerIsAI.Add(isAI);
        }
    }
}