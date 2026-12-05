using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;

namespace TeachingAndLearning.VRLaunch
{
    /// <summary>
    /// Building blocks for the per-scene controller scripts (Runtime/Scenes). Every scene ends up with the Acceleration_Retardation /
    /// Distance_And_Displacement controllers: aim-pose tracking from the XRI Default Input Actions, the XRI Starter Assets model in the
    /// hand (turned 180 degrees, 5 cm back), shown only while tracked, and a ray steadied with the XRI stabilizer rule (20 degrees).
    /// </summary>
    public static class QuestSceneControllers
    {
        public const string ControllerName = "Quest Controller";

        /// <summary>
        /// Scenes built on the XRI rig prefab: they already track the aim pose and steady their rays (stabilized attach, 20 degrees), so
        /// the model is switched on and old hand, glove and Quest 2 models are hidden.
        /// </summary>
        public static int XriRig(Scene scene) { return QuestControllerInstaller.Install(scene); }

        /// <summary>
        /// Scenes with their own grip-pose rig. Each tracked controller the lesson reads becomes the steadied ray pose
        /// (<see cref="QuestRayAim"/>) of a new sibling "Quest Controller (Left/Right)" that is tracked by the aim pose and holds the model.
        /// The lesson's rays, grabs and held tools keep working from the transform they already know. Returns the new controllers, [0] left.
        /// </summary>
        public static Transform[] CustomRig(Scene scene)
        {
            var result = new Transform[2];
            var cfg = QuestControllerInstaller.Config;
            if (cfg == null) { Debug.LogWarning("[VR Launch] Resources/" + QuestControllerConfig.ResourceName + " is missing: Quest controllers not set up in " + scene.name + "."); return result; }
            if (cfg.inputActions != null) cfg.inputActions.Enable();

            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var origin in root.GetComponentsInChildren<XROrigin>(true))
                    for (int i = 0; i < 2; i++)
                    {
                        bool left = i == 0;
                        var c = QuestControllerInstaller.FindController(origin.transform, left ? "{LeftHand}" : "{RightHand}");
                        if (c == null) continue;
                        // already set up: the shallowest tracked transform is now our controller
                        if (c.name.StartsWith(ControllerName)) { if (result[i] == null) result[i] = c; continue; }
                        var done = c.GetComponent<QuestRayAim>();
                        if (done != null) { if (result[i] == null) result[i] = done.target; continue; }
                        var made = Swap(c, cfg, left);
                        if (made == null) continue;
                        if (result[i] == null) result[i] = made;
                        count++;
                    }
            Debug.Log("[VR Launch] " + scene.name + ": " + count + " Quest controller(s) on the aim pose with steadied rays.");
            return result;
        }

        static Transform Swap(Transform lessonController, QuestControllerConfig cfg, bool left)
        {
            var holder = new GameObject(ControllerName + (left ? " (Left)" : " (Right)"));
            holder.SetActive(false);
            holder.transform.SetParent(lessonController.parent, false);
            holder.transform.SetLocalPositionAndRotation(lessonController.localPosition, lessonController.localRotation);
            if (!QuestControllerInstaller.AimDriver(holder, cfg.inputActions, left))
            {
                Object.Destroy(holder);
                Debug.LogWarning("[VR Launch] XRI Default Input Actions missing: " + lessonController.name + " left on its own tracking.");
                return null;
            }
            var prefab = left ? cfg.leftVisual : cfg.rightVisual;
            if (prefab != null)
            {
                var visual = QuestControllerInstaller.Place(prefab, holder.transform);
                visual.gameObject.AddComponent<QuestControllerVisibility>().left = left;
            }
            holder.SetActive(true);

            // The lesson's controller stops tracking the grip pose by itself (destroyed, so a mode switch cannot turn it back on)
            // and follows the new controller as its steadied ray.
            var tpd = lessonController.GetComponent<TrackedPoseDriver>();
            if (tpd != null) { tpd.enabled = false; Object.Destroy(tpd); }
            var aim = lessonController.gameObject.AddComponent<QuestRayAim>();
            aim.target = holder.transform;
            aim.Follow();
            HideModels(lessonController);
            return holder.transform;
        }

        /// <summary>
        /// Hides the old controller look under <paramref name="root"/>: builder placeholders, hand, glove, desktop and Quest 2 models.
        /// Renderers are switched off rather than objects, so lesson mode switches that toggle those objects cannot bring them back.
        /// Rays (line renderers) and everything else, such as held tools, stay.
        /// </summary>
        public static void HideModels(Transform root)
        {
            if (root == null) return;
            foreach (var q2 in root.GetComponentsInChildren<Quest2ControllerAnimator>(true)) q2.gameObject.SetActive(false);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is LineRenderer) continue;
                for (var t = r.transform; t != null; t = t.parent)
                {
                    string n = t.name.ToLowerInvariant();
                    if (QuestControllerInstaller.Placeholders.Contains(t.name) || n.Contains("hand") || n.Contains("glove") || n.Contains("controllermodel") || n.Contains("desktop"))
                    { r.enabled = false; break; }
                    if (t == root) break;
                }
            }
        }

        /// <summary>Switches off every renderer under the transform (an old hand model on a follower, a glove).</summary>
        public static void HideAll(Transform root)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (!(r is LineRenderer)) r.enabled = false;
        }

        /// <summary>
        /// Makes an existing follower of a lesson controller (a smoothed hand that carries the ray) steady itself on the new controller
        /// with the same rule as the rays: its own follow script of the given type is switched off.
        /// </summary>
        public static void Steady(Transform follower, Transform controller, string followScript)
        {
            if (follower == null || controller == null) return;
            foreach (var mb in follower.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == followScript) mb.enabled = false;
            var aim = follower.GetComponent<QuestRayAim>();
            if (aim == null) aim = follower.gameObject.AddComponent<QuestRayAim>();
            aim.target = controller;
            aim.Follow();
        }

        /// <summary>Switches off every component of the named type in the scene (before its Start runs, when called at load).</summary>
        public static int Disable(Scene scene, string typeName)
        {
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Name == typeName) { mb.enabled = false; n++; }
            return n;
        }

        /// <summary>Every transform in the scene with the given name, inactive ones included.</summary>
        public static List<Transform> FindAll(Scene scene, string name)
        {
            var found = new List<Transform>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) found.Add(t);
            return found;
        }
    }
}
