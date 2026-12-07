using System.Collections.Generic;
using NUnit.Framework;

namespace DistanceDisplacement.NumberSmash.Tests
{
    /// <summary>Multiple-choice questions (hint and retry), the question bank, the score, and the state machine.</summary>
    public class NSAnswerAndFlowTests
    {
        [Test]
        public void WrongAnswerGivesItsHintAndTheQuestionStays()
        {
            var a = new NSAssessment(NSQuestionBank.Defaults(), NSLevelData.Level(1).QuestionIds());
            Assert.AreEqual(2, a.Count);
            Assert.IsTrue(a.IsCurrent("l1_q_distance"));
            var wrong = a.SubmitChoice(1);   // 10 m
            Assert.IsFalse(wrong.Correct);
            Assert.AreEqual("That's only the walk back. Add the walk out too.", wrong.Feedback);
            Assert.IsTrue(a.IsCurrent("l1_q_distance"), "retry: a wrong answer does not move on");
            var again = a.SubmitChoice(2);   // 15 m
            StringAssert.Contains("walked back 10 m", again.Feedback);
            Assert.IsTrue(a.SubmitChoice(3).Correct, "25 m");
            Assert.IsTrue(a.IsCurrent("l1_q_back"));
            Assert.IsTrue(a.SubmitChoice(1).Correct, "No - distance only adds up");
            Assert.IsTrue(a.IsComplete);
            Assert.AreEqual(1, a.FirstTryCount, "score = questions right first try");
            CollectionAssert.AreEqual(new[] { 1, 1 }, a.FirstAnswers, "the FIRST answers are logged");
            Assert.AreEqual(2, a.TotalWrong);
        }

        [Test]
        public void TheOriginalLessonQuestionsAndAnswers()
        {
            var bank = NSQuestionBank.Defaults();
            var expect = new Dictionary<string, string>
            {
                { "l1_q_distance", "25 m" }, { "l1_q_back", "No — distance only adds up" },
                { "l2_q_displacement", "10 m West" }, { "l2_q_lap", "0 m" },
                { "l3_q_far_distance", "40 m" }, { "l3_q_far_displacement", "about 28 m" },
                { "l3_q_lap_distance", "80 m" }, { "l3_q_lap_displacement", "0 m" }, { "l3_q_rule", "Distance ≥ displacement" }
            };
            Assert.AreEqual(23, bank.Questions.Count, "3 levels x (3 tiers of measurement questions + 3 concept questions)");
            foreach (var kv in expect)
            {
                var q = bank.Get(kv.Key);
                Assert.IsNotNull(q, kv.Key);
                Assert.AreEqual(kv.Value, q.options[q.correct], kv.Key);
            }
            CollectionAssert.AreEqual(new[] { "5 m", "10 m", "15 m", "25 m" }, bank.Get("l1_q_distance").options);
            CollectionAssert.AreEqual(new[] { "10 m East", "10 m West", "20 m West", "30 m West" }, bank.Get("l2_q_displacement").options);
            Assert.AreEqual("Right size, wrong direction — window 10 is West of START.", bank.Get("l2_q_displacement").Feedback(0));
        }

        [Test]
        public void Bank_DefaultsAreValidAndEveryWrongOptionHasAHint()
        {
            var list = NSQuestionBankDefaults.Create();
            Assert.AreEqual(list.Count, NSQuestionBank.Defaults().Questions.Count, "every built-in question passes the checks");
            foreach (var q in list)
            {
                Assert.IsEmpty(NSQuestionBank.Errors(q), q.id);
                Assert.AreEqual("choice", q.kind, q.id);
                Assert.AreEqual(q.options.Count, q.optionFeedback.Count, q.id);
                for (int i = 0; i < q.options.Count; i++)
                    Assert.AreEqual(i == q.correct, q.optionFeedback[i].Length == 0, q.id + " option " + i + " has its own hint");
            }
        }

        [Test]
        public void Bank_FileFallsBackToDefaults()
        {
            var file = new NSBankFile();
            file.questions.Add(new NSBankQuestion { id = "old_question", prompt = "?", options = new List<string> { "a", "b" }, challenge = "l1_warmup" });
            var bank = NSQuestionBank.FromFile(file, "test");
            Assert.IsFalse(bank.Has("old_question"), "an id from the old lesson is dropped");
            Assert.AreEqual(NSQuestionBankDefaults.Create().Count, bank.Questions.Count, "the built-in questions fill in");
        }

        [Test]
        public void Progress_ScorePerLevel()
        {
            var p = new NSSessionProgress();
            Assert.AreEqual("-", p.ScoreText(1));
            Assert.IsFalse(p.AllLevelsComplete);
            p.MarkLevelComplete(1, 2, 2);
            p.MarkLevelComplete(2, 1, 2);
            p.MarkLevelComplete(3, 4, 5);
            Assert.IsTrue(p.AllLevelsComplete);
            Assert.AreEqual("1 / 2", p.ScoreText(2));
            Assert.AreEqual(4, p.FirstTry(3));
        }

        [Test]
        public void StateMachine_LevelFlow()
        {
            var sm = new NSStateMachine();
            foreach (var s in new[] { NSGameState.Instructions, NSGameState.TravelAndSmash, NSGameState.Answer, NSGameState.Result,
                                      NSGameState.Instructions, NSGameState.TravelAndSmash, NSGameState.Answer, NSGameState.Result,
                                      NSGameState.Answer, NSGameState.NextLevel, NSGameState.Completed })
                Assert.IsTrue(sm.TryTransition(s), "-> " + s);
            Assert.IsFalse(sm.TryTransition(NSGameState.TravelAndSmash), "no walking after the lesson without a new level");
        }

        [Test]
        public void StateMachine_PauseRestoresExactPriorState()
        {
            var sm = new NSStateMachine();
            Assert.IsTrue(sm.TryTransition(NSGameState.Instructions));
            Assert.IsTrue(sm.TryTransition(NSGameState.TravelAndSmash));
            Assert.IsTrue(sm.AcceptsGameplayInput);
            Assert.IsTrue(sm.Pause());
            Assert.IsFalse(sm.AcceptsGameplayInput, "no movement or strikes while paused");
            Assert.IsFalse(sm.Pause(), "double pause ignored");
            Assert.IsTrue(sm.Resume());
            Assert.AreEqual(NSGameState.TravelAndSmash, sm.Current);
        }

        [Test]
        public void StateMachine_GuardsTransitions()
        {
            var sm = new NSStateMachine();
            Assert.IsFalse(sm.TryTransition(NSGameState.Completed), "cannot jump from Intro to Completed");
            Assert.IsFalse(sm.TryTransition(NSGameState.TravelAndSmash), "the intro pop-up first");
            Assert.IsTrue(sm.TryTransition(NSGameState.Instructions));
            sm.Pause();
            Assert.IsTrue(sm.TryTransition(NSGameState.TravelAndSmash), "flow may advance underneath the pause overlay");
            Assert.AreEqual(NSGameState.Paused, sm.Current, "but the overlay stays until Resume");
            sm.Resume();
            Assert.AreEqual(NSGameState.TravelAndSmash, sm.Current);
        }
    }
}
