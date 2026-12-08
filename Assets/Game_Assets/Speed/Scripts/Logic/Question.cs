// Question: one final-quiz word problem.
namespace SpeedParcelSort
{
    public sealed class Question
    {
        public string text;
        public double distance;   // metres
        public double time;       // seconds
        public double answer;     // m/s, always one of SpeedMath.Speeds

        public string Explain()
        {
            return SpeedMath.Metres(distance) + " m \u00F7 " + SpeedMath.Sec(time) + " s = " + SpeedMath.Mps(answer) + " m/s";
        }
    }
}