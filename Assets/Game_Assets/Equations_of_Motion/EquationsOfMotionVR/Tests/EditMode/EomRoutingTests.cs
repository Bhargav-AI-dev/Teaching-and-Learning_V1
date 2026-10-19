using System;
using System.Linq;
using NUnit.Framework;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    public sealed class EomRoutingTests
    {
        [TestCase(0, EomAssessmentRoute.RestartLevel1)]
        [TestCase(1, EomAssessmentRoute.RestartLevel1)]
        [TestCase(2, EomAssessmentRoute.RestartLevel2)]
        [TestCase(3, EomAssessmentRoute.TopicComplete)]
        public void Score_Routes(int correct, EomAssessmentRoute expected) { Assert.AreEqual(expected, EomAssessmentRoutingPolicy.Route(correct)); }

        [Test] public void OutOfRange_Throws() { Assert.Throws<ArgumentOutOfRangeException>(() => EomAssessmentRoutingPolicy.Route(4)); }

        [Test]
        public void FlowTransitions_AreGuarded()
        {
            Assert.IsTrue(EomGameFlowController.IsAllowed(EomGameState.Assembly, EomGameState.LevelComplete));
            Assert.IsFalse(EomGameFlowController.IsAllowed(EomGameState.Assembly, EomGameState.EscapeTasks), "Level 2 only after LEVEL COMPLETE");
            Assert.IsFalse(EomGameFlowController.IsAllowed(EomGameState.EscapeTasks, EomGameState.Gallery), "hatch first");
            Assert.IsFalse(EomGameFlowController.IsAllowed(EomGameState.Gallery, EomGameState.TopicComplete), "assessment first");
            Assert.IsTrue(EomGameFlowController.IsAllowed(EomGameState.FinalAssessment, EomGameState.Remediation));
            Assert.IsTrue(EomGameFlowController.IsAllowed(EomGameState.Remediation, EomGameState.EscapeTasks));
        }

        [Test]
        public void QuestionBank_CanonicalFirst_ThenEquivalents()
        {
            var qs = EomDefaultContent.Questions();
            var bank = new EomQuestionBank(qs, new EomVariantHistory());
            var first = bank.Draw(0);
            CollectionAssert.AreEqual(new[] { "Q-V-1", "Q-D-1", "Q-N-1" }, first.Select(q => q.id).ToArray());
            var second = bank.Draw(1);
            Assert.AreEqual(3, second.Count);
            for (int i = 0; i < 3; i++) Assert.AreNotEqual(first[i].id, second[i].id);
            CollectionAssert.AreEqual(new[] { EomEquationId.VelocityTime, EomEquationId.DisplacementTime, EomEquationId.VelocityDisplacement }, second.Select(q => q.family).ToArray());
        }

        [Test]
        public void QuestionAnswers_MatchComputedValues()
        {
            var qs = EomDefaultContent.Questions();
            double[][] data = { new double[] { 3, 2, 4 }, new double[] { 2, 3, 5 }, new double[] { 5, 2, 3 } };
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(EomKinematicsMath.FinalVelocity(data[i][0], data[i][1], data[i][2]), double.Parse(qs[i].choices[qs[i].correctIndex].Split(' ')[0]), 1e-9, qs[i].id);
            double[][] d2 = { new double[] { 2, 2, 3 }, new double[] { 3, 2, 2 }, new double[] { 1, 4, 2 } };
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(EomKinematicsMath.Displacement(d2[i][0], d2[i][1], d2[i][2]), double.Parse(qs[3 + i].choices[qs[3 + i].correctIndex].Split(' ')[0]), 1e-9, qs[3 + i].id);
            for (int i = 6; i < 9; i++) Assert.AreEqual(EomEquationDefinition.VelocityDisplacement.Display, qs[i].choices[qs[i].correctIndex]);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, EomFinalAssessmentController.Shuffle(4, 5), "choice shuffle is a permutation");
        }
    }
}