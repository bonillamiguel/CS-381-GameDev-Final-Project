namespace Game.Tools.EditorTools
{
    /// <summary>Order in Layer used by the builders, back to front. Everything is on the Default sorting layer.</summary>
    public static class SortingOrders
    {
        public const int Floor = 0;
        public const int Walls = 1;
        public const int Doors = 2;
        public const int Telegraphs = 3;
        public const int Enemies = 10;
        public const int Player = 15;
        public const int Projectiles = 18;
        public const int Effects = 20;
        public const int WorldUI = 25;
    }
}
