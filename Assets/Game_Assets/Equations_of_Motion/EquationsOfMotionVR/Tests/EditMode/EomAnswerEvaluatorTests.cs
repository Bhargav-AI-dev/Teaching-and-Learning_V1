using NUnit.Framework;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomAnswerEvaluatorTests
    {
        [TestCase("0", 0.0)] [TestCase("-2.5", -2.5)] [TestCase(".5", 0.5)] [TestCase("+3", 3.0)] [TestCase(" 60 ", 60.0)] [TestCase("\u221210", -10.0)]
        public void Parses_ValidNumbers(string s, double expected)
        {
            double v; string err;
            Assert.IsTrue(EomAnswerEvaluator.TryParse(s, out v, out err), err);
            Assert.AreEqual(expected, v, 1e-12);
        }

        [TestCase("")] [TestCase("   ")] [TestCase("abc")] [TestCase("1.2.3")] [TestCase("-")] [TestCase(".")] [TestCase("NaN")] [TestCase("Infinity")] [TestCase("1e5")] [TestCase("5-")]
        public void Rejects_InvalidInput(string s)
        {
            double v; string err;
            Assert.IsFalse(EomAnswerEvaluator.TryParse(s, out v, out err));
            Assert.IsNotNull(err);
        }

        [Test]
        public void Tolerance_Boundaries()
        {
            Assert.IsTrue(EomAnswerEvaluator.IsCorrect(10.05, 10, 0.05, 0.005));
            Assert.IsFalse(EomAnswerEvaluator.IsCorrect(10.06, 10, 0.05, 0.005));
            Assert.IsTrue(EomAnswerEvaluator.IsCorrect(100.5, 100, 0.05, 0.005), "relative part 0.5 at 100");
            Assert.IsFalse(EomAnswerEvaluator.IsCorrect(100.6, 100, 0.05, 0.005));
            Assert.IsTrue(EomAnswerEvaluator.IsCorrect(0.04, 0, 0.05, 0.005), "zero is a valid answer");
            Assert.IsFalse(EomAnswerEvaluator.IsCorrect(double.NaN, 0, 0.05, 0.005));
        }

        [Test]
        public void NumericEntry_BuildsSignedDecimals()
        {
            var e = new EomNumericEntry();
            e.Digit(1); e.Decimal(); e.Digit(5); e.ToggleSign();
            Assert.AreEqual("-1.5", e.Text);
            Assert.IsFalse(e.Decimal(), "only one decimal point");
            e.Backspace(); Assert.AreEqual("-1.", e.Text);
            e.Clear(); e.Decimal(); Assert.AreEqual("0.", e.Text);
            e.Clear(); e.Digit(0); e.Digit(7); Assert.AreEqual("7", e.Text, "leading zero replaced");
        }

        [Test]
        public void Format_IsDisplayOnly()
        {
            Assert.AreEqual("\u22122.5", EomAnswerEvaluator.Format(-2.5));
            Assert.AreEqual("0", EomAnswerEvaluator.Format(-0.001));
        }
    }
}