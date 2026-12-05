using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace TeachingAndLearning.StudentData.Tests
{
    public sealed class StudentPromptTests
    {
        string savedRoot, temp;

        [SetUp]
        public void SetUp()
        {
            savedRoot = StudentDataStore.Root;
            temp = Path.Combine(Path.GetTempPath(), "tl_prompt_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            StudentDataStore.Root = temp;
            CurrentStudent.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (StudentPrompt.View != null) UnityEngine.Object.DestroyImmediate(StudentPrompt.View.gameObject);
            CurrentStudent.Clear();
            StudentDataStore.Root = savedRoot;
            try { Directory.Delete(temp, true); } catch (IOException) { }
        }

        void WriteRoster(int n)
        {
            var r = new Roster();
            for (int i = 1; i <= n; i++) r.students.Add(new RosterEntry { id = "s" + i.ToString("00"), name = "Student " + i, grade = 9 });
            r.students.Add(new RosterEntry { id = "bad id!", name = "skipped" });
            File.WriteAllText(Path.Combine(temp, "roster.json"), UnityEngine.JsonUtility.ToJson(r));
        }

        [Test]
        public void AlreadyChosen_RunsAtOnce_WithoutAPanel()
        {
            WriteRoster(3);
            CurrentStudent.Set(new RosterEntry { id = "s02", name = "B" });
            var got = new List<RosterEntry>();
            StudentPrompt.WhenChosen(got.Add);
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual("s02", got[0].id);
            Assert.IsFalse(StudentPrompt.IsOpen);
        }

        [Test]
        public void NoRoster_PlaysAsGuest_AndAsksAgainLater()
        {
            int calls = 0; RosterEntry who = new RosterEntry();
            StudentPrompt.WhenChosen(s => { calls++; who = s; });
            Assert.AreEqual(1, calls);
            Assert.IsNull(who);
            Assert.IsFalse(CurrentStudent.Chosen, "no class list: nothing was chosen, the next scene may ask");
            Assert.IsFalse(StudentPrompt.IsOpen);
        }

        [Test]
        public void Roster_OpensThePanel_AndThePickIsRemembered()
        {
            WriteRoster(10);
            var got = new List<RosterEntry>();
            StudentPrompt.WhenChosen(got.Add);
            Assert.IsTrue(StudentPrompt.IsOpen);
            Assert.AreEqual(0, got.Count, "waits for a choice");
            Assert.AreEqual(StudentPrompt.MaxShown, StudentPrompt.View.Shown.Count);
            StudentPrompt.View.Choose(1);
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual("s02", got[0].id);
            Assert.IsFalse(StudentPrompt.IsOpen);
            Assert.IsTrue(CurrentStudent.Chosen);
            Assert.AreEqual("s02", CurrentStudent.Student.id);

            // The next module scene does not ask again.
            var next = new List<RosterEntry>();
            StudentPrompt.WhenChosen(next.Add);
            Assert.AreEqual("s02", next[0].id);
            Assert.IsFalse(StudentPrompt.IsOpen);
        }

        [Test]
        public void Guest_IsChosen_AndRecordsNothing()
        {
            WriteRoster(2);
            int calls = 0; RosterEntry who = new RosterEntry();
            StudentPrompt.WhenChosen(s => { calls++; who = s; });
            StudentPrompt.View.Choose(-1);
            StudentPrompt.View?.Choose(0);   // closed: ignored
            Assert.AreEqual(1, calls);
            Assert.IsNull(who);
            Assert.IsTrue(CurrentStudent.Chosen);
            Assert.IsTrue(CurrentStudent.IsGuest);
            Assert.IsNull(ModuleSessionLogger.Begin("uniform_motion", CurrentStudent.Student, null, 0));
        }

        [Test]
        public void OutOfRangeChoice_IsIgnored()
        {
            WriteRoster(2);
            int calls = 0;
            StudentPrompt.WhenChosen(_ => calls++);
            StudentPrompt.View.Choose(5);
            Assert.AreEqual(0, calls);
            Assert.IsTrue(StudentPrompt.IsOpen);
        }
    }
}