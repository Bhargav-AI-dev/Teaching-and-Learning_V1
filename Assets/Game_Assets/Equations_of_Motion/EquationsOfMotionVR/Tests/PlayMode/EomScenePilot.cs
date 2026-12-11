using System.Collections;
using System.Globalization;
using UnityEngine;
using TeachingAndLearning.StudentData;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.EquationsOfMotion.Tests
{
    /// <summary>Loads the real lesson scene in Play Mode with persistence off and instant fades, and drives it through public APIs.</summary>
    public sealed class EomScenePilot
    {
        public const string ScenePath = "Assets/Scenes/Equations_of_Motion.unity";
        public EomGameFlowController Flow;
        public EomInputRouter Router;
        public EomBlockSnapController Snap;
        public EomBlasterController Blaster;

        public static IEnumerator Load(EomScenePilot p)
        {
            PlayerPrefs.DeleteKey(EomProgressRepository.Key);
            CurrentStudent.Set(null);   // a guest: the student picker never opens and nothing is recorded
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return null;
#endif
            p.Flow = Object.FindAnyObjectByType<EomGameFlowController>();
            p.Router = Object.FindAnyObjectByType<EomInputRouter>();
            p.Snap = Object.FindAnyObjectByType<EomBlockSnapController>();
            p.Blaster = Object.FindAnyObjectByType<EomBlasterController>();
            p.Flow.repository.persist = false;
            var comfort = Object.FindAnyObjectByType<EomComfortSettings>();
            comfort.persist = false;
            var fader = Object.FindAnyObjectByType<EomScreenFader>();
            fader.duration = 0f;
            yield return null;
            yield return null;
        }

        public EomSymbolBlock FreeBlock(EomTokenId t)
        {
            foreach (var b in Flow.assembly.blocks) if (b.token == t && b.CurrentSocket == null && b.HeldBy < 0 && !b.Locked) return b;
            return null;
        }

        /// <summary>Grabs a free block with the token and releases it on the socket (same API the XR hand and the mouse use).</summary>
        public bool Place(EomEquationSocket s, EomTokenId t, int slot = 1)
        {
            var b = FreeBlock(t);
            if (b == null || !Snap.Grab(b, slot)) return false;
            Snap.Move(b, s.transform.position, s.transform.rotation);
            return Snap.Release(b) && s.Occupant == b;
        }

        public void FillRow(EomEquationRow row, EomTokenId[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++) Place(row.sockets[i], tokens[i]);
        }

        public EomEquationRow RowFor(EomEquationId id)
        {
            foreach (var r in Flow.assembly.rows) if (r.Equation == id) return r;
            return null;
        }

        public void CompleteAssembly()
        {
            foreach (var e in EomEquationDefinition.All) FillRow(RowFor(e.Id), e.Canonical);
            Flow.assembly.CheckAll();
        }

        public void Type(int card, double value)
        {
            var esc = Flow.escape;
            esc.SelectCard(card);
            esc.Command(EomCommand.Clear, 0);
            string s = value.ToString("0.###", CultureInfo.InvariantCulture);
            foreach (char c in s)
            {
                if (c == '-') continue;
                if (c == '.') esc.Command(EomCommand.Decimal, 0);
                else esc.Command(EomCommand.Digit, c - '0');
            }
            if (s.StartsWith("-")) esc.Command(EomCommand.Minus, 0);
        }

        public void SolveEscape()
        {
            for (int i = 0; i < 3; i++)
            {
                if (Flow.escape.cards[i].Solved) continue;
                Type(i, EomKinematicsMath.Solve(Flow.escape.cards[i].Variant));
                Flow.escape.Submit(i);
            }
        }

        public void Press(EomPressButton b) { b.TryPress(2, Router.Paused); }
    }
}