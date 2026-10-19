using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    /// <summary>Walks the lesson in desktop mode and saves what the player camera sees (Logs/Eom/play/*.png) for visual review.</summary>
    public sealed class EomCapturePlayModeTests
    {
        static void Capture(string name)
        {
            var cam = Camera.main;
            Directory.CreateDirectory("Logs/Eom/play");
            var rt = new RenderTexture(1536, 1024, 24) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            RenderTexture.active = rt;
            var tex = new Texture2D(1536, 1024, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1536, 1024), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes("Logs/Eom/play/" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        [UnityTest]
        public IEnumerator WalkThrough_Captures()
        {
            var p = new EomScenePilot();
            yield return EomScenePilot.Load(p);
            yield return Frames(3);
            Capture("01_intro");
            p.Press(p.Flow.instructions.primaryButton);
            yield return Frames(3);
            p.FillRow(p.RowFor(EomEquationId.VelocityTime), EomEquationDefinition.VelocityTime.Canonical);
            p.Flow.assembly.CheckRow(p.RowFor(EomEquationId.VelocityTime).rowIndex);
            var r2 = p.RowFor(EomEquationId.DisplacementTime);
            p.Place(r2.sockets[0], EomTokenId.S); p.Place(r2.sockets[1], EomTokenId.Equals); p.Place(r2.sockets[2], EomTokenId.U);
            p.Flow.assembly.CheckRow(r2.rowIndex);
            yield return Frames(10);
            Capture("02_assembly");
            p.CompleteAssembly();
            yield return Frames(3);
            Capture("03_level_complete");
            p.Press(p.Flow.levelResult.continueButton);
            yield return Frames(3);
            p.Type(0, 10); p.Flow.escape.Submit(0);
            p.Type(1, 6);
            p.Flow.escape.workbench.ToggleKnown(EomQuantity.U);
            p.Flow.escape.workbench.SetUnknown(EomQuantity.S);
            p.Flow.escape.workbench.SetEquation(EomEquationId.DisplacementTime);
            yield return Frames(5);
            Capture("04_escape");
            p.Type(1, 60); p.Flow.escape.Submit(1);
            p.Type(2, 0); p.Flow.escape.Submit(2);
            yield return Frames(3);
            Capture("05_hatch_open");
            p.Press(p.Flow.levelResult.continueButton);
            yield return Frames(10);
            Capture("06_gallery");
            var g = p.Flow.gallery;
            for (int round = 0; round < 3; round++)
            {
                var c = g.Current;
                g.Select(EomEquationApplicability.DirectEquations(c.knownMask, c.unknown)[0]);
                if (round == 0) { yield return Frames(3); Capture("07_gallery_correct"); }
                g.Next();
                yield return null;
            }
            yield return Frames(3);
            p.Press(p.Flow.levelResult.continueButton);
            yield return Frames(5);
            Capture("08_assessment");
            p.Router.SetPaused(true);
            yield return Frames(3);
            Capture("09_pause");
            p.Router.SetPaused(false);
            Assert.Pass();
        }
    }
}