using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace TeachingAndLearning.RestAndMotion.Tests
{
    /// <summary>
    /// Developer hook for running this game's EditMode tests in an OPEN Editor, where batchmode cannot run. Every 2 s
    /// (Editor idle, not in Play mode) it looks for Temp/RestAndMotionTests/tests_edit.txt; when found it deletes it, runs
    /// RestAndMotion.Tests.EditMode and writes Temp/RestAndMotionTests/tests_edit_result.txt (counts and every failure).
    /// </summary>
    [InitializeOnLoad]
    static class RestMotionTestTrigger
    {
        const string Dir = "Temp/RestAndMotionTests";
        const string Key = "RAM_TestResultFile";
        static double next;
        static readonly TestRunnerApi Api;

        static RestMotionTestTrigger()
        {
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.RegisterCallbacks(new Results());
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 2.0;
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string trigger = Path.Combine(Dir, "tests_edit.txt");
            if (!File.Exists(trigger)) return;
            File.Delete(trigger);
            File.Delete(Path.Combine(Dir, "tests_edit_result.txt"));
            SessionState.SetString(Key, "tests_edit_result.txt");
            Api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "RestAndMotion.Tests.EditMode" } }));
        }

        sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                string file = SessionState.GetString(Key, "");
                if (string.IsNullOrEmpty(file) || !Directory.Exists(Dir)) return;
                SessionState.EraseString(Key);
                var sb = new StringBuilder();
                sb.AppendLine("passed " + result.PassCount + ", failed " + result.FailCount + ", skipped " + result.SkipCount + "  (" + result.TestStatus + ")");
                Append(result, sb);
                sb.AppendLine(DateTime.Now.ToString("s"));
                File.WriteAllText(Path.Combine(Dir, file), sb.ToString());
            }

            static void Append(ITestResultAdaptor r, StringBuilder sb)
            {
                if (!r.HasChildren)
                {
                    sb.AppendLine(r.TestStatus + "  " + r.FullName + (r.TestStatus == TestStatus.Failed ? "\n    " + r.Message : ""));
                    return;
                }
                foreach (var c in r.Children) Append(c, sb);
            }
        }
    }
}
