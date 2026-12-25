namespace DungeonCrawlers.Game
{
    internal static class SimConversions
    {
        public static UnityEngine.Vector2 ToUnity(this System.Numerics.Vector2 value) =>
            new UnityEngine.Vector2(value.X, value.Y);

        public static System.Numerics.Vector2 ToSim(this UnityEngine.Vector2 value) =>
            new System.Numerics.Vector2(value.x, value.y);
    }
}
