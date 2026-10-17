using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.NonUniformMotionVR.Tests
{
    /// <summary>Saves runtime screenshots of the seat view (Logs/NonUniformMotionVR/renders/runtime_*.png) for review.</summary>
    [Category("Capture")]
    public sealed class NumCaptureTests
    {
        static void Shot(string name)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(1536, 1024, 24) { antiAliasing = 1 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1536, 1024, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1536, 1024), 0, 0); tex.Apply();
            cam.targetTexture = prev; RenderTexture.active = null;
            Directory.CreateDirectory("Logs/NonUniformMotionVR/renders");
            File.WriteAllBytes("Logs/NonUniformMotionVR/renders/runtime_" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
        }

        [UnityTest]
        public IEnumerator CaptureTheLesson()
        {
            var pilot = new NumTestPilot();
            yield return pilot.Load(31);
            yield return pilot.WaitFadeDone();
            yield return null;
            Shot("01_L1_intro");
            pilot.flow.HandleCommand(NumInteractionCommand.StartConfirm);
            yield return pilot.WaitUntil(() => pilot.flow.console.AwaitingAnswer, 5f, "choice");
            yield return null;
            Shot("02_L1_choose_distance");
            pilot.flow.console.Select(1);
            yield return null;
            pilot.flow.HandleCommand(NumInteractionCommand.StartConfirm);
            yield return pilot.WaitUntil(() => pilot.flow.State == NumGameState.Ride, 5f, "ride");
            Time.timeScale = 3f;
            foreach (var (t, name) in new[] { (3.2f, "03_L1_bridge_gates"), (6.0f, "04_L1_top_of_rise"), (9.5f, "05_L1_drop") })
            {
                yield return pilot.WaitUntil(() => pilot.coaster.SimTime >= t || pilot.flow.State != NumGameState.Ride, 60f, "time " + t);
                Time.timeScale = 0f; yield return null; yield return null;
                Shot(name);
                Time.timeScale = 3f;
            }
            yield return pilot.RideToResults();
            Time.timeScale = 1f;
            for (int k = 0; k < 4; k++) yield return null;
            Shot("06_L1A_results");
            pilot.flow.popup.PressPrimary();
            Time.timeScale = 8f;
            yield return pilot.PlaySubLevel(0);
            yield return pilot.StartRide(0);
            Time.timeScale = 3f;
            yield return pilot.WaitUntil(() => pilot.coaster.SimTime >= 12f, 60f, "L2 drop");
            Time.timeScale = 0f; yield return null; yield return null;
            Shot("07_L2_ride");
            Time.timeScale = 8f;
            yield return pilot.RideToResults();
            pilot.flow.popup.PressPrimary();
            yield return pilot.PlaySubLevel(1);
            yield return pilot.StartRide(0);
            Time.timeScale = 3f;
            yield return pilot.WaitUntil(() => pilot.coaster.SimTime >= 6.5f, 60f, "L3 top");
            Time.timeScale = 0f; yield return null; yield return null;
            Shot("08_L3_very_top");
            Time.timeScale = 8f;
            yield return pilot.RideToResults();
            pilot.flow.popup.PressPrimary();
            Time.timeScale = 8f;
            yield return pilot.PlaySubLevel(0);
            Time.timeScale = 1f;
            yield return pilot.WaitUntil(() => pilot.flow.quiz.AwaitingAnswer, 10f, "quiz");
            for (int k = 0; k < 4; k++) yield return null;
            Shot("09_final_question");
            Assert.AreEqual(NumGameState.FinalQuiz, pilot.flow.State);
        }
    }
}