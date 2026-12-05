using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeachingAndLearning.VRLaunch.EditorTools
{
    /// <summary>
    /// Builds white Quest 2 Touch controller models (handle, black face plate, thumbstick, A/B or X/Y, trigger, grip, tracking ring)
    /// as prefabs, and puts them on a scene's tracked controllers. The models are laid out for the OpenXR grip pose
    /// (devicePosition / deviceRotation): +Z runs up the handle toward the thumb, +X leaves the right palm.
    /// </summary>
    public static class Quest2ControllerBuilder
    {
        public const string Folder = "Assets/Game_Assets/VRLaunch/Quest2";
        public const string LeftPrefab = Folder + "/Quest 2 Controller Left.prefab";
        public const string RightPrefab = Folder + "/Quest 2 Controller Right.prefab";
        public const string AccelerationRetardation = "Assets/Scenes/Acceleration_Retardation.unity";

        static Material Mat(string name, Color c, float smooth)
        {
            string path = Folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh Torus(float radius, float tube, int seg, int sides)
        {
            string path = Folder + "/Quest2_Ring.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "Quest2_Ring" }; AssetDatabase.CreateAsset(mesh, path); }
            var v = new Vector3[(seg + 1) * (sides + 1)];
            var n = new Vector3[v.Length];
            var tris = new int[seg * sides * 6];
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                var centre = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j <= sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    var normal = centre * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v[i * (sides + 1) + j] = centre * radius + normal * tube;
                    n[i * (sides + 1) + j] = normal;
                }
            }
            int k = 0;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * (sides + 1) + j, b = a + sides + 1;
                    tris[k++] = a; tris[k++] = a + 1; tris[k++] = b;
                    tris[k++] = b; tris[k++] = a + 1; tris[k++] = b + 1;
                }
            mesh.Clear(); mesh.vertices = v; mesh.normals = n; mesh.triangles = tris; mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localEulerAngles = euler; g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        static Transform Pivot(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.localPosition = pos;
            return t;
        }

        /// <summary>
        /// One controller. Parts are placed in a "held" frame (Y up the handle toward the thumb, Z forward toward the trigger, X right),
        /// which the root's child rotates into the grip pose.
        /// </summary>
        static GameObject Build(bool left, Material white, Material black, Material grey)
        {
            var root = new GameObject(left ? "Quest 2 Controller Left" : "Quest 2 Controller Right");
            var held = new GameObject("Model").transform;
            held.SetParent(root.transform, false);
            held.localRotation = Quaternion.Euler(90f, 0f, 0f);   // held Y -> grip +Z, held Z -> grip -Y
            float inner = left ? 1f : -1f;                          // thumb / thumbstick side

            Part(PrimitiveType.Capsule, "Grip Body", held, new Vector3(0f, -0.025f, -0.004f), new Vector3(-8f, 0f, 0f), new Vector3(0.036f, 0.05f, 0.04f), white);
            var head = Pivot("Head", held, new Vector3(0f, 0.032f, 0.004f));
            head.localEulerAngles = new Vector3(-22f, 0f, 0f);       // the face tilts back toward the player
            Part(PrimitiveType.Cylinder, "Head Shell", head, Vector3.zero, Vector3.zero, new Vector3(0.056f, 0.012f, 0.06f), white);
            Part(PrimitiveType.Cylinder, "Face Plate", head, new Vector3(0f, 0.0125f, 0f), Vector3.zero, new Vector3(0.048f, 0.0006f, 0.052f), black);

            var stick = Pivot("Thumbstick", head, new Vector3(inner * 0.011f, 0.013f, 0.008f));
            Part(PrimitiveType.Cylinder, "Stick Shaft", stick, new Vector3(0f, 0.0025f, 0f), Vector3.zero, new Vector3(0.006f, 0.0025f, 0.006f), black);
            Part(PrimitiveType.Cylinder, "Stick Cap", stick, new Vector3(0f, 0.0055f, 0f), Vector3.zero, new Vector3(0.016f, 0.0018f, 0.016f), grey);

            var primary = Part(PrimitiveType.Cylinder, left ? "Button X" : "Button A", head, new Vector3(-inner * 0.011f, 0.0135f, -0.004f), Vector3.zero, new Vector3(0.0095f, 0.0015f, 0.0095f), grey);
            var secondary = Part(PrimitiveType.Cylinder, left ? "Button Y" : "Button B", head, new Vector3(-inner * 0.006f, 0.0135f, 0.012f), Vector3.zero, new Vector3(0.0095f, 0.0015f, 0.0095f), grey);
            Part(PrimitiveType.Cylinder, left ? "Menu Button" : "Oculus Button", head, new Vector3(-inner * 0.002f, 0.0132f, -0.017f), Vector3.zero, new Vector3(0.006f, 0.001f, 0.006f), grey);

            // tracking ring: joined to the back of the head, it sweeps forward and up over the thumb
            var ring = new GameObject("Tracking Ring").transform;
            ring.SetParent(head, false);
            ring.localPosition = new Vector3(-inner * 0.004f, 0.02f, 0.024f);
            ring.localEulerAngles = new Vector3(28f, 0f, inner * 8f);
            ring.gameObject.AddComponent<MeshFilter>().sharedMesh = Torus(0.037f, 0.0055f, 40, 10);
            var rr = ring.gameObject.AddComponent<MeshRenderer>();
            rr.sharedMaterial = white; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var trigger = Pivot("Trigger", held, new Vector3(0f, 0.022f, 0.022f));
            Part(PrimitiveType.Capsule, "Trigger Paddle", trigger, new Vector3(0f, -0.012f, 0.006f), new Vector3(-20f, 0f, 0f), new Vector3(0.014f, 0.013f, 0.01f), black);
            var grip = Part(PrimitiveType.Cube, "Grip Button", held, new Vector3(inner * 0.016f, -0.022f, 0.008f), new Vector3(-8f, 0f, 0f), new Vector3(0.006f, 0.034f, 0.022f), black);

            var anim = root.AddComponent<Quest2ControllerAnimator>();
            anim.left = left; anim.trigger = trigger; anim.thumbstick = stick; anim.grip = grip;
            anim.buttonPrimary = primary; anim.buttonSecondary = secondary;
            return root;
        }

        [MenuItem("Tools/Teaching & Learning/VR Launch/Build Quest 2 Controller Models")]
        public static void BuildPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Game_Assets/VRLaunch", "Quest2");
            var white = Mat("Quest2_White", new Color(0.93f, 0.93f, 0.92f), 0.45f);
            var black = Mat("Quest2_Black", new Color(0.05f, 0.05f, 0.06f), 0.6f);
            var grey = Mat("Quest2_Grey", new Color(0.22f, 0.23f, 0.25f), 0.5f);
            foreach (bool left in new[] { true, false })
            {
                var go = Build(left, white, black, grey);
                PrefabUtility.SaveAsPrefabAsset(go, left ? LeftPrefab : RightPrefab);
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Puts the Quest 2 models on every XR Origin's tracked controllers in the scene (replacing earlier copies) and saves it.</summary>
        public static string InstallInScene(string scenePath)
        {
            BuildPrefabs();
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int n = 0;
            foreach (var origin in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<XROrigin>(true)))
                foreach (bool left in new[] { true, false })
                {
                    var c = QuestControllerInstaller.FindController(origin.transform, left ? "{LeftHand}" : "{RightHand}");
                    if (c == null) continue;
                    foreach (var old in c.GetComponentsInChildren<Quest2ControllerAnimator>(true)) Object.DestroyImmediate(old.gameObject);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(left ? LeftPrefab : RightPrefab);
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, c);
                    inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
                    n++;
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return scene.name + ": Quest 2 controller models on " + n + " controller(s)";
        }

        [MenuItem("Tools/Teaching & Learning/VR Launch/Quest 2 Controllers in Acceleration_Retardation")]
        public static void InstallAccelerationRetardation() { Debug.Log("[VR Launch] " + InstallInScene(AccelerationRetardation)); }
    }
}
