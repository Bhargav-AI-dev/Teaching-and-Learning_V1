using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace DistanceDisplacement.NumberSmash.Editor
{
    /// <summary>
    /// Developer hook (companion of NSEditorFileTrigger) for running this feature's tests in an OPEN Editor, where batchmode
    /// cannot run. Every 2 s (Editor idle, not in Play mode) it looks in Temp/NumberSmashShots/ for:
    ///   tests_edit.txt -> runs NumberSmash.Tests.EditMode, writes tests_edit_result.txt
    ///   tests_play.txt -> runs NumberSmash.Tests.PlayMode, writes tests_play_result.txt
    /// The result file lists the pass/fail counts and every failure with its message.
    /// </summary>
    [InitializeOnLoad]
    static class NSEditorTestTrigger
    {
        const string Dir = "Temp/NumberSmashShots";
        static double next;
        static readonly TestRunnerApi Api;
        static readonly Results Callbacks = new Results();

        static NSEditorTestTrigger()
        {
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.RegisterCallbacks(Callbacks);
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 2.0;
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!Directory.Exists(Dir)) return;
            if (Take("tests_edit.txt")) Run(TestMode.EditMode, "NumberSmash.Tests.EditMode", "tests_edit_result.txt");
            else if (Take("tests_play.txt")) Run(TestMode.PlayMode, "NumberSmash.Tests.PlayMode", "tests_play_result.txt");
        }

        static bool Take(string name)
        {
            string p = Path.Combine(Dir, name);
            if (!File.Exists(p)) return false;
            File.Delete(p);
            return true;
        }

        static void Run(TestMode mode, string assembly, string resultFile)
        {
            File.Delete(Path.Combine(Dir, resultFile));
            SessionState.SetString("NS_TestResultFile", resultFile);
            Api.Execute(new ExecutionSettings(new Filter { testMode = mode, assemblyNames = new[] { assembly } }));
        }

        sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                string file = SessionState.GetString("NS_TestResultFile", "");
                if (string.IsNullOrEmpty(file) || !Directory.Exists(Dir)) return;
                SessionState.EraseString("NS_TestResultFile");
                var sb = new StringBuilder();
                sb.AppendLine("passed " + result.PassCount + ", failed " + result.FailCount + ", skipped " + result.SkipCount +
                              ", inconclusive " + result.InconclusiveCount + "  (" + result.TestStatus + ")");
                Append(result, sb);
                sb.AppendLine(DateTime.Now.ToString("s"));
                File.WriteAllText(Path.Combine(Dir, file), sb.ToString());
            }

            static void Append(ITestResultAdaptor r, StringBuilder sb)
            {
                if (!r.HasChildren)
                {
                    sb.AppendLine(r.TestStatus + ": " + r.FullName + (r.TestStatus == TestStatus.Failed ? "\n    " + r.Message + "\n    " + FirstLines(r.StackTrace) : ""));
                    return;
                }
                foreach (var c in r.Children) Append(c, sb);
            }

            static string FirstLines(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                var lines = s.Split('\n');
                return string.Join("\n    ", lines, 0, Math.Min(4, lines.Length));
            }
        }
    }
}
