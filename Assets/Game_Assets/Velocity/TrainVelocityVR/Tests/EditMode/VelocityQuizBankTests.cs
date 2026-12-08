using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.VelocityVR.Tests
{
    /// <summary>The final-check bank: parity with StudentData/velocity/question_bank.json (the agent's copy) and the
    /// retake rules (first check standard or planned, retakes never repeat while unasked questions remain).</summary>
    public sealed class VelocityQuizBankTests
    {
        [Serializable] sealed class BankQuestion { public string id, concept; public List<string> options = new List<string>(); public int correct; }
        [Serializable] sealed class BankFile { public List<BankQuestion> questions = new List<BankQuestion>(); }

        static VelocityQuizQuestion[] Standard()
        {
            var s = new VelocityQuizQuestion[3];
            for (int i = 0; i < 3; i++)
                s[i] = AssetDatabase.LoadAssetAtPath<VelocityQuizQuestion>("Assets/Game_Assets/Velocity/TrainVelocityVR/Data/Quiz/" + VelocityQuizBank.StandardIds[i] + ".asset");
            return s;
        }

        [Test]
        public void BankMatchesTheAgentsQuestionBank()
        {
            var file = JsonUtility.FromJson<BankFile>(File.ReadAllText(StudentDataStore.BankPath(VelocityPlanLoader.ModuleKey)));
            var json = new Dictionary<string, BankQuestion>();
            foreach (var q in file.questions) json[q.id] = q;
            Assert.AreEqual(VelocityQuizBank.StandardIds.Length + VelocityQuizBank.Alternates.Length, json.Count, "same number of questions");
            foreach (var e in VelocityQuizBank.Alternates)
            {
                Assert.IsTrue(json.ContainsKey(e.id), e.id + " is in the json bank");
                var j = json[e.id];
                Assert.AreEqual(e.concept, j.concept, e.id);
                Assert.AreEqual(e.choices[e.correct], j.options[j.correct], e.id + " has the same right answer");
                Assert.AreEqual(3, e.choices.Length, e.id);
                Assert.AreEqual(3, new HashSet<string>(e.choices).Count, e.id + " has distinct choices");
                Assert.IsNotEmpty(e.explanation, e.id);
            }
            for (int i = 0; i < 3; i++) Assert.AreEqual(VelocityPlanLoader.Concepts[i], json[VelocityQuizBank.StandardIds[i]].concept);
        }

        [Test]
        public void FirstCheckIsStandardOrPlanned_RetakesAskNewQuestions()
        {
            var standard = Standard();
            var progress = new VelocitySessionProgress();
            var rng = new System.Random(5);
            var first = VelocityQuizBank.Pick(standard, null, progress.AskedQuestions, progress.LastQuestions, rng);
            CollectionAssert.AreEqual(VelocityQuizBank.StandardIds, Array.ConvertAll(first, q => q.name));
            var planned = VelocityQuizBank.Pick(standard, new List<string> { "V_Opp_Apart", "V_Same_Equal" }, progress.AskedQuestions, progress.LastQuestions, rng);
            Assert.AreEqual("V_Same_Equal", planned[0].name);
            Assert.AreEqual(VelocityQuizBank.StandardIds[1], planned[1].name, "a concept the plan left out keeps its standard question");
            Assert.AreEqual("V_Opp_Apart", planned[2].name);

            progress.RecordQuestions(Array.ConvertAll(first, q => q.name));
            for (int round = 1; round < 4; round++)   // four questions per slot: four checks without a repeat
            {
                var retake = VelocityQuizBank.Pick(standard, null, progress.AskedQuestions, progress.LastQuestions, rng);
                for (int s = 0; s < 3; s++)
                {
                    Assert.AreEqual(VelocityPlanLoader.Concepts[s], VelocityQuizBank.ConceptOf(retake[s].name), "slot keeps its concept");
                    Assert.IsFalse(progress.AskedQuestions.Contains(retake[s].name), "retake " + round + " repeats " + retake[s].name);
                }
                progress.RecordQuestions(Array.ConvertAll(retake, q => q.name));
            }
            var fifth = VelocityQuizBank.Pick(standard, null, progress.AskedQuestions, progress.LastQuestions, rng);
            foreach (var q in fifth) Assert.IsFalse(progress.LastQuestions.Contains(q.name), "once all were asked, never the one just asked");
            progress.ResetSession();
            Assert.AreEqual(0, progress.AskedQuestions.Count, "a new session starts with the standard questions again");
        }
    }
}
