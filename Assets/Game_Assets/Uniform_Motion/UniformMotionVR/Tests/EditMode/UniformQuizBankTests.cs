using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TeachingAndLearning.StudentData;
using UnityEditor;
using UnityEngine;

namespace TeachingAndLearning.UniformMotionVR.Tests
{
    /// <summary>The final-check bank: parity with StudentData/uniform_motion/question_bank.json (the agent's copy) and the
    /// retake rules (first check standard or planned, retakes never repeat while unasked questions remain).</summary>
    public sealed class UniformQuizBankTests
    {
        [Serializable] sealed class BankQuestion { public string id, concept; public List<string> options = new List<string>(); public int correct; }
        [Serializable] sealed class BankFile { public List<BankQuestion> questions = new List<BankQuestion>(); }

        static UniformQuizQuestion[] Standard()
        {
            var s = new UniformQuizQuestion[3];
            for (int i = 0; i < 3; i++)
                s[i] = AssetDatabase.LoadAssetAtPath<UniformQuizQuestion>("Assets/Game_Assets/Uniform_Motion/UniformMotionVR/Data/Quiz/" + UniformQuizBank.StandardIds[i] + ".asset");
            return s;
        }

        [Test]
        public void BankMatchesTheAgentsQuestionBank()
        {
            var file = JsonUtility.FromJson<BankFile>(File.ReadAllText(StudentDataStore.BankPath(UniformMotionPlanLoader.ModuleKey)));
            var json = new Dictionary<string, BankQuestion>();
            foreach (var q in file.questions) json[q.id] = q;
            Assert.AreEqual(UniformQuizBank.StandardIds.Length + UniformQuizBank.Alternates.Length, json.Count, "same number of questions");
            foreach (var e in UniformQuizBank.Alternates)
            {
                Assert.IsTrue(json.ContainsKey(e.id), e.id + " is in the json bank");
                var j = json[e.id];
                Assert.AreEqual(e.concept, j.concept, e.id);
                Assert.AreEqual(e.options[e.correct], j.options[j.correct], e.id + " has the same right answer");
                Assert.AreEqual(3, e.options.Length, e.id);
                Assert.AreEqual(e.options.Length, e.misconceptions.Length, e.id);
                Assert.AreEqual(3, new HashSet<string>(e.options).Count, e.id + " has distinct options");
            }
            for (int i = 0; i < 3; i++) Assert.AreEqual(UniformQuizBank.SlotConcepts[i], json[UniformQuizBank.StandardIds[i]].concept);
        }

        [Test]
        public void FirstCheckIsStandardOrPlanned_RetakesAskNewQuestions()
        {
            var standard = Standard();
            var asked = new List<string>();
            var last = new List<string>();
            var rng = new System.Random(3);
            var first = UniformQuizBank.Pick(standard, null, asked, last, rng);
            CollectionAssert.AreEqual(UniformQuizBank.StandardIds, Array.ConvertAll(first, q => q.name));
            var planned = UniformQuizBank.Pick(standard, new List<string> { "UM_Quiz_FP_Reach", "UM_Quiz_CV_Circle" }, asked, last, rng);
            Assert.AreEqual("UM_Quiz_CV_Circle", planned[0].name);
            Assert.AreEqual(UniformQuizBank.StandardIds[1], planned[1].name, "a concept the plan left out keeps its standard question");
            Assert.AreEqual("UM_Quiz_FP_Reach", planned[2].name);

            Record(first, asked, last);
            for (int round = 1; round < 4; round++)   // four questions per slot: four checks without a repeat
            {
                var retake = UniformQuizBank.Pick(standard, null, asked, last, rng);
                for (int s = 0; s < 3; s++)
                {
                    Assert.AreEqual(UniformQuizBank.SlotConcepts[s], UniformQuizBank.ConceptOf(retake[s].name), "slot keeps its concept");
                    Assert.IsFalse(asked.Contains(retake[s].name), "retake " + round + " repeats " + retake[s].name);
                }
                Record(retake, asked, last);
            }
            var fifth = UniformQuizBank.Pick(standard, null, asked, last, rng);
            foreach (var q in fifth) Assert.IsFalse(last.Contains(q.name), "once all were asked, never the one just asked");
        }

        static void Record(UniformQuizQuestion[] qs, List<string> asked, List<string> last)
        {
            last.Clear();
            foreach (var q in qs) { last.Add(q.name); if (!asked.Contains(q.name)) asked.Add(q.name); }
        }
    }
}
