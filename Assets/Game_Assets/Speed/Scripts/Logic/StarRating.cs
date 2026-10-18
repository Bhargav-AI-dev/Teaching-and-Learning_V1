// StarRating: stars from the lives left when the level is passed (5-4 lives = 3 stars, 3-2 = 2, 1 = 1).
namespace SpeedParcelSort
{
    public static class StarRating
    {
        public static int FromLives(bool passed, int livesLeft)
        {
            if (!passed) return 0;
            if (livesLeft >= 4) return 3;
            if (livesLeft >= 2) return 2;
            return 1;
        }
    }
}