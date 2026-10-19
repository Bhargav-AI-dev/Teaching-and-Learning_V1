using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeachingAndLearning.EquationsOfMotion.EditorTools
{
    /// <summary>Builds the Level 3 equation gallery (targets, boards, blaster stand, shot pool) and the final exit.</summary>
    public static class EomGalleryBuilder
    {
        static Material M(string k) { return EomEditorKit.M(k); }
        static readonly Color W = EomEditorKit.White;

        public sealed class L3
        {
            public Transform Root, StandMount;
            public EomEquationTarget[] Targets = new EomEquationTarget[3];
            public EomGalleryPresenter Presenter;
            public EomPressButton Next, Hint;
            public EomShotFeedbackPool Shots;
            public GameObject BlasterInstance;
            public Transform Muzzle;
        }

        public const float L3Z = 18.8f, TargetZ = 26.6f;

        static EomEquationTarget Target(Transform parent, int slot, float x)
        {
            var root = EomEditorKit.Node("Target" + (slot + 1), parent, new Vector3(x, 0f, TargetZ)).transform;
            EomEditorKit.Box("Stand", root, new Vector3(1.0f, 0.42f, 0.6f), M("wood"), new Vector3(0f, 0.21f, 0.1f));
            EomEditorKit.Box("StandTop", root, new Vector3(1.1f, 0.06f, 0.7f), M("steelDark"), new Vector3(0f, 0.45f, 0.1f));
            EomEditorKit.Box("Post", root, new Vector3(0.09f, 0.6f, 0.09f), M("steelDark"), new Vector3(0f, 0.75f, 0.1f));
            EomEditorKit.Box("PlaquePost", root, new Vector3(0.07f, 0.5f, 0.07f), M("steelDark"), new Vector3(0f, 1.85f, 0.1f));
            var disc = EomEditorKit.Node("Disc", root, new Vector3(0f, 1.3f, 0f)).transform;
            var back = EomEditorKit.SaveMesh(EomMeshFactory.Cylinder("EomTargetBack", 0.47f, 0.06f, 40, true));
            EomEditorKit.Place("Back", disc, back, M("discRed"), new Vector3(0f, 0f, 0.035f));
            float[] radii = { 0.47f, 0.35f, 0.24f, 0.12f, 0f };
            for (int i = 0; i < 4; i++)
            {
                var ring = EomEditorKit.SaveMesh(EomMeshFactory.Ring("EomTargetRing" + i, radii[i + 1], radii[i], 40));
                EomEditorKit.Place("Ring" + i, disc, ring, M(i % 2 == 0 ? "discRed" : "discWhite"), new Vector3(0f, 0f, -0.006f - i * 0.006f));
            }
            var centre = EomEditorKit.SaveMesh(EomMeshFactory.Ring("EomTargetCentre", 0f, 0.12f, 40));
            EomEditorKit.Place("Centre", disc, centre, M("discWhite"), new Vector3(0f, 0f, -0.03f));
            string[] plaque = { "plaqueOrange", "plaqueBlue", "plaqueGold" };
            var plaqueRoot = EomEditorKit.Node("Plaque", root, new Vector3(0f, 2.18f, 0f)).transform;
            EomEditorKit.Box("Plate", plaqueRoot, new Vector3(1.62f, 0.44f, 0.06f), M(plaque[slot]), Vector3.zero);
            EomEditorKit.Box("Rim", plaqueRoot, new Vector3(1.7f, 0.52f, 0.04f), M("bolt"), new Vector3(0f, 0f, 0.03f));
            var text = EomEditorKit.Text("Equation", plaqueRoot, string.Empty, 0.15f, W, new Vector3(0f, 0f, -0.035f), new Vector2(1.55f, 0.42f), TextAlignmentOptions.Center, true, false);
            text.enableAutoSizing = true; text.fontSizeMin = text.fontSize * 0.5f; text.fontSizeMax = text.fontSize;
            var discCol = disc.gameObject.AddComponent<BoxCollider>();
            discCol.size = new Vector3(0.94f, 0.94f, 0.1f);
            var plaqueCol = plaqueRoot.gameObject.AddComponent<BoxCollider>();
            plaqueCol.size = new Vector3(1.62f, 0.44f, 0.08f);
            var t = root.gameObject.AddComponent<EomEquationTarget>();
            t.slotIndex = slot; t.plaqueText = text; t.disc = disc; t.aimPoint = disc;
            t.selectButton = EomEditorKit.Button("SelectButton", root, "SELECT " + (slot + 1), new Vector2(0.5f, 0.14f), EomEditorKit.LevelBlue, new Vector3(0f, 0.24f, -0.21f), null, 0.06f);
            return t;
        }

        public static L3 Level3(Transform stations)
        {
            var r = new L3();
            r.Root = EomEditorKit.Node("Level3_Gallery", stations, Vector3.zero).transform;
            var header = EomEditorKit.Panel("Header", r.Root, new Vector2(5.4f, 0.62f), new Vector3(0f, 4.45f, 27.6f), Quaternion.identity, "frameBrown", 0.09f);
            EomEditorKit.Badge("LevelTab", header, "LEVEL 3", new Vector2(1.4f, 0.38f), EomEditorKit.LevelGreen, new Vector3(0f, 0.5f, -0.06f), 0.2f);
            EomEditorKit.Text("Title", header, "EQUATION SHOOTING GALLERY", 0.2f, EomEditorKit.Yellow, new Vector3(0f, 0f, -0.035f), new Vector2(5.3f, 0.55f), TextAlignmentOptions.Center, true, false);
            var board = EomEditorKit.Panel("ProblemBoard", r.Root, new Vector2(4.6f, 1.15f), new Vector3(0f, 3.35f, 27.55f), Quaternion.identity, "frameBrown", 0.09f);
            r.Presenter = board.gameObject.AddComponent<EomGalleryPresenter>();
            r.Presenter.problem = EomEditorKit.Text("Problem", board, string.Empty, 0.15f, W, new Vector3(0f, 0f, -0.035f), new Vector2(4.45f, 1.08f), TextAlignmentOptions.Center, false, true);
            r.Presenter.problem.enableAutoSizing = true; r.Presenter.problem.fontSizeMin = r.Presenter.problem.fontSize * 0.6f; r.Presenter.problem.fontSizeMax = r.Presenter.problem.fontSize;
            var round = EomEditorKit.Panel("RoundCounter", r.Root, new Vector2(1.5f, 0.78f), new Vector3(4.05f, 3.35f, 27.4f), Quaternion.identity, "frameBrown", 0.07f);
            r.Presenter.round = EomEditorKit.Text("Round", round, "ROUND 1 / 3", 0.14f, EomEditorKit.Yellow, new Vector3(0f, 0.16f, -0.035f), new Vector2(1.45f, 0.25f), TextAlignmentOptions.Center, true, false);
            EomEditorKit.Text("Help", round, "Aim, then select\nthe equation.", 0.085f, W, new Vector3(0f, -0.15f, -0.035f), new Vector2(1.45f, 0.4f), TextAlignmentOptions.Center, false, true);
            var targets = EomEditorKit.Node("EquationTargets", r.Root, Vector3.zero).transform;
            for (int s = 0; s < 3; s++) r.Targets[s] = Target(targets, s, -2.4f + 2.4f * s);
            // learner lectern: feedback + hint + next
            var lect = EomEditorKit.Node("GalleryLectern", r.Root, new Vector3(-1.05f, 0f, 19.7f), Quaternion.Euler(0f, -25f, 0f)).transform;
            EomEditorKit.Box("Pedestal", lect, new Vector3(0.3f, 0.95f, 0.3f), M("steelDark"), new Vector3(0f, 0.475f, 0.05f));
            var panel = EomEditorKit.Panel("Panel", lect, new Vector2(1.0f, 0.6f), new Vector3(0f, 1.15f, 0f), Quaternion.Euler(35f, 0f, 0f), "frameBrown", 0.045f);
            r.Presenter.feedback = EomEditorKit.Text("Feedback", panel, string.Empty, 0.026f, W, new Vector3(0f, 0.08f, -0.035f), new Vector2(0.92f, 0.4f), TextAlignmentOptions.Center, false, true);
            r.Presenter.feedback.enableAutoSizing = true; r.Presenter.feedback.fontSizeMin = r.Presenter.feedback.fontSize * 0.55f; r.Presenter.feedback.fontSizeMax = r.Presenter.feedback.fontSize;
            r.Hint = EomEditorKit.Button("HintButton", panel, "HINT", new Vector2(0.3f, 0.09f), EomEditorKit.LevelOrange, new Vector3(-0.27f, -0.21f, -0.045f));
            r.Next = EomEditorKit.Button("NextButton", panel, "NEXT ROUND", new Vector2(0.42f, 0.09f), EomEditorKit.ButtonGreen, new Vector3(0.2f, -0.21f, -0.045f));
            r.Next.gameObject.SetActive(false);
            // blaster stand with the supplied blaster
            var stand = EomEditorKit.Node("BlasterStand", r.Root, new Vector3(0.8f, 0f, 19.55f)).transform;
            EomEditorKit.Box("Table", stand, new Vector3(0.45f, 0.9f, 0.35f), M("steelDark"), new Vector3(0f, 0.45f, 0f));
            EomEditorKit.Box("Top", stand, new Vector3(0.5f, 0.04f, 0.4f), M("deckTrim"), new Vector3(0f, 0.92f, 0f));
            r.StandMount = EomEditorKit.Node("StandMount", stand, new Vector3(0f, 1.0f, 0f), Quaternion.Euler(0f, 0f, 90f)).transform;
            var blasterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EomPrefabBuilder.BlasterPrefab);
            r.BlasterInstance = (GameObject)PrefabUtility.InstantiatePrefab(blasterPrefab);
            r.BlasterInstance.name = "Blaster";
            r.BlasterInstance.transform.SetParent(r.StandMount, false);
            r.Muzzle = r.BlasterInstance.transform.Find("MuzzleAnchor");
            // pooled shot lines
            var pool = EomEditorKit.Node("ShotEffectsPool", r.Root, Vector3.zero);
            r.Shots = pool.AddComponent<EomShotFeedbackPool>();
            var lines = new List<LineRenderer>();
            for (int i = 0; i < 6; i++)
            {
                var lg = EomEditorKit.Node("Shot" + i, pool.transform, Vector3.zero);
                var lr = lg.AddComponent<LineRenderer>();
                lr.useWorldSpace = true; lr.positionCount = 2; lr.widthMultiplier = 0.014f; lr.sharedMaterial = M("shot");
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.enabled = false;
                lines.Add(lr);
            }
            r.Shots.lines = lines.ToArray();
            return r;
        }

        public static EomHatchController FinalExit(Transform root)
        {
            var exitRoot = EomEditorKit.Node("FinalExit", root, Vector3.zero).transform;
            return EomStationBuilder.Hatch("ExitDoor", exitRoot, new Vector3(0f, 0f, 39.0f), "EXIT LOCKED", "FINISH THE FINAL CHECK", "EXIT", new Color(0.3f, 1f, 0.4f), false);
        }
    }
}