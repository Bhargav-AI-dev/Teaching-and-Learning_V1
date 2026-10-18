using System.IO;
// SpeedSceneBuilder.Station: the station that the LevelDirector re-configures per level: three belts (centre, left,
// right) built from the straightened conveyor module + scrolling chevron surface + hazard rails + rollers + under-belt
// missed chute, the A/B markers (2.00 m), the divider, Level 2/3 bins, the tutorial table and practice bin, the
// yellow-black pedestal console, the parcel prefab + pool and the feedback FX.
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace SpeedParcelSort.Editor
{
    public static partial class SpeedSceneBuilder
    {
        static readonly string[] ColorNames = { "Blue", "Red", "Yellow", "Green" };
        static readonly string[] ShapeSprites = { "Shape_Square", "Shape_Triangle", "Shape_Circle", "Shape_Plus" };

        static void BuildStation(SceneRefs r)
        {
            var station = GO("Station", null, Vector3.zero).transform;
            r.station = station;

            // conveyor module prefab (straightened copy of the supplied FBX, textured with Conveyor_Belt.png)
            var modPrefab = BuildConveyorModule();

            r.pool = BuildPool();

            var beltSurface = SpeedProceduralMeshes.BeltSurface(0.58f, 8.0f, 0.6f);
            var rail = SpeedProceduralMeshes.StripedBox("Rail", new Vector3(0.04f, 0.06f, 8.0f), 0.08f);
            r.beltCenter = BuildBelt("Belt_Center", station, 0f, 0, modPrefab, beltSurface, rail, r.pool, out r.beltCenterRoot);
            r.beltLeft = BuildBelt("Belt_Left", station, -0.38f, 0, modPrefab, beltSurface, rail, r.pool, out r.beltLeftRoot);
            r.beltRight = BuildBelt("Belt_Right", station, 0.38f, 1, modPrefab, beltSurface, rail, r.pool, out r.beltRightRoot);

            r.divider = GO("Divider", station, Vector3.zero);
            Box("Body", r.divider.transform, new Vector3(0f, 0.85f, 4.25f), new Vector3(0.09f, 0.10f, 8.0f), M("Divider"), true);
            MeshGO("Top", r.divider.transform, SpeedProceduralMeshes.StripedBox("DividerTop", new Vector3(0.045f, 0.012f, 8.0f), 0.08f), new[] { M("Hazard") }, new Vector3(0f, 0.906f, 4.25f), Quaternion.identity, Vector3.one, false);

            BuildMarkers(r, station);

            r.binsL1 = GO("Bins_Level1", station, Vector3.zero);
            BuildBin("Bin_Collect", r.binsL1.transform, ParcelColor.Blue, new Vector3(1.05f, 1.00f, 1.70f), false, "COLLECT", true);
            r.binsL2 = GO("Bins_Level2", station, Vector3.zero);
            BuildBin("Bin_Blue", r.binsL2.transform, ParcelColor.Blue, new Vector3(-1.05f, 1.00f, 2.10f), false);
            BuildBin("Bin_Red", r.binsL2.transform, ParcelColor.Red, new Vector3(1.05f, 1.00f, 2.10f), false);
            r.binsL3 = GO("Bins_Level3", station, Vector3.zero);
            BuildBin("Bin_Blue", r.binsL3.transform, ParcelColor.Blue, new Vector3(-1.05f, 1.10f, 2.90f), false);
            BuildBin("Bin_Yellow", r.binsL3.transform, ParcelColor.Yellow, new Vector3(-1.00f, 0.90f, 1.75f), false);
            BuildBin("Bin_Red", r.binsL3.transform, ParcelColor.Red, new Vector3(1.05f, 1.10f, 2.90f), false);
            BuildBin("Bin_Green", r.binsL3.transform, ParcelColor.Green, new Vector3(1.00f, 0.90f, 1.75f), false);

            r.practice = GO("Tutorial_Practice", station, Vector3.zero);
            Box("Table", r.practice.transform, new Vector3(0.55f, 0.40f, 0.45f), new Vector3(0.40f, 0.80f, 0.40f), M("Table"), true, true, 0.02f);
            r.practiceSpot = GO("PracticeSpot", r.practice.transform, new Vector3(0.55f, 0.95f, 0.45f)).transform;
            r.practiceBin = BuildBin("PracticeBin", r.practice.transform, ParcelColor.Blue, new Vector3(-0.85f, 0.95f, 0.80f), true);

            BuildPedestal(r, station);
            BuildFX(r);
            Note("station built");
        }

        /// <summary>
        /// ConveyorModule.prefab = the supplied Conveyor Belt.fbx as a nested model instance (import untouched), rotated so
        /// its long axis runs along +Z and its 9.9 deg incline is levelled, scaled uniformly to a 0.66 m frame width (and along
        /// Z only to cover exactly 8.00 m), belt top at local y = 0, start at local z = 0. Textured with Conveyor_Belt.png.
        /// </summary>
        static GameObject BuildConveyorModule()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Conveyor FBX report - " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Source: " + FbxPath + " used as-is (nested model instance; import settings untouched).");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var root = new GameObject("ConveyorModule");
            var scaler = new GameObject("Scale").transform;
            scaler.SetParent(root.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset, scaler);
            inst.transform.localPosition = Vector3.zero;
            var mf = inst.GetComponentInChildren<MeshFilter>();
            var mesh = mf.sharedMesh;
            var verts = mesh.vertices;
            System.Func<Vector3[]> world = () => { var m = mf.transform.localToWorldMatrix; var o = new Vector3[verts.Length]; for (int i = 0; i < verts.Length; i++) o[i] = m.MultiplyPoint3x4(verts[i]); return o; };
            System.Func<Vector3[], Bounds> bounds = w => { var b = new Bounds(w[0], Vector3.zero); foreach (var v in w) b.Encapsulate(v); return b; };
            var w0 = world(); var b0 = bounds(w0);
            sb.AppendLine("Measured bounds as imported (m): size " + b0.size.ToString("F3"));
            int L = 0; for (int i = 1; i < 3; i++) if (b0.size[i] > b0.size[L]) L = i;
            int a1 = (L + 1) % 3, a2 = (L + 2) % 3;
            int H = b0.size[a1] >= b0.size[a2] ? a1 : a2;
            Vector3 eL = Vector3.zero; eL[L] = 1f; Vector3 eH = Vector3.zero; eH[H] = 1f;
            // 1) long axis -> Z, height axis -> Y
            Quaternion q = Quaternion.Inverse(Quaternion.LookRotation(eL, eH));
            inst.transform.localRotation = q * inst.transform.localRotation;
            // 2) level the incline by a rotation about X (no shear: the asset stays exact)
            System.Func<float> slope = () => { var w = world(); double mz = 0, my = 0; foreach (var v in w) { mz += v.z; my += v.y; } mz /= w.Length; my /= w.Length; double c = 0, s = 0; foreach (var v in w) { c += (v.z - mz) * (v.y - my); s += (v.z - mz) * (v.z - mz); } return (float)(c / s); };
            float s0 = slope();
            float ang = Mathf.Atan(s0) * Mathf.Rad2Deg;
            Quaternion before = inst.transform.localRotation;
            inst.transform.localRotation = Quaternion.AngleAxis(ang, Vector3.right) * before;
            if (Mathf.Abs(slope()) > Mathf.Abs(s0) * 0.5f) inst.transform.localRotation = Quaternion.AngleAxis(-ang, Vector3.right) * before;
            sb.AppendLine("Incline " + ang.ToString("F2") + " deg levelled by rotation; residual slope " + slope().ToString("F4"));
            // 3) rods/legs must point down
            var w1 = world(); var ys = new float[w1.Length]; for (int i = 0; i < ys.Length; i++) ys[i] = w1[i].y; System.Array.Sort(ys);
            float med = ys[ys.Length / 2];
            if (ys[ys.Length - 1] - med > med - ys[0]) { inst.transform.localRotation = Quaternion.AngleAxis(180f, Vector3.forward) * inst.transform.localRotation; sb.AppendLine("Rods pointed up -> turned 180 deg about the belt axis (legs down)."); }
            else sb.AppendLine("Rods point down (legs) -> kept.");
            var b1 = bounds(world());
            inst.transform.localPosition = -new Vector3(b1.center.x, b1.max.y, b1.min.z);
            float u = 0.66f / b1.size.x, zs = 8.0f / (b1.size.z * u);
            scaler.localScale = new Vector3(u, u, u * zs);
            sb.AppendLine("Uniform scale to 0.66 m width: " + u.ToString("F4") + " (module length " + (b1.size.z * u).ToString("F3") + " m), Z-only " + zs.ToString("F4") + " -> 8.00 m.");
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = M("ConveyorFrame");
            sb.AppendLine("Material: M_ConveyorFrame.mat with Conveyor_Belt.png (the FBX asks for 'Conveyor Belt.png'; file not renamed).");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "ConveyorModule.prefab");
            Object.DestroyImmediate(root);
            File.WriteAllText(Path.Combine(WorkDir, "conveyor-fbx-report.txt"), sb.ToString());
            Note(sb.ToString());
            return prefab;
        }

        static ParcelPool BuildPool()
        {
            var mesh = SpeedProceduralMeshes.Parcel();
            var go = new GameObject("Parcel");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterials = ParcelMats(0);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = Vector3.one * 0.28f;
            var pm = new PhysicsMaterial("ParcelPhysics") { dynamicFriction = 0.6f, staticFriction = 0.7f, bounciness = 0.05f };
            AssetDatabase.CreateAsset(pm, GenDir + "/ParcelPhysics.asset");
            bc.sharedMaterial = pm;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.isKinematic = true;
            var outline = MeshGO("Outline", go.transform, Rounded(Vector3.one * 0.31f, 0.025f), new[] { M("Outline") }, Vector3.zero, Quaternion.identity, Vector3.one, false);
            outline.gameObject.SetActive(false);
            var p = go.AddComponent<Parcel>();
            p.rb = rb; p.body = rend; p.outline = outline.gameObject;
            go.AddComponent<ParcelGrabInteractable>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "Parcel.prefab");
            Object.DestroyImmediate(go);

            var poolGo = GO("ParcelPool", null, new Vector3(0f, -5f, 0f));
            var pool = poolGo.AddComponent<ParcelPool>();
            pool.prefab = prefab.GetComponent<Parcel>();
            pool.size = 48;
            pool.colorSets = new ColorMaterials[4];
            for (int i = 0; i < 4; i++) pool.colorSets[i] = new ColorMaterials { materials = ParcelMats(i) };
            return pool;
        }

        static Material[] ParcelMats(int i)
        {
            return new[] { M("Parcel" + ColorNames[i]), M("Tape" + ColorNames[i]), M("Barcode"), M("Icon" + ColorNames[i]) };
        }

        static ConveyorBelt BuildBelt(string name, Transform parent, float x, int id, GameObject modPrefab, Mesh surfaceMesh, Mesh railMesh, ParcelPool pool, out GameObject root)
        {
            root = GO(name, parent, new Vector3(x, 0f, 0f));
            var belt = root.AddComponent<ConveyorBelt>();
            belt.beltId = id;
            belt.pool = pool;

            var frame = (GameObject)PrefabUtility.InstantiatePrefab(modPrefab, root.transform);
            frame.transform.localPosition = new Vector3(0f, 0.898f, 0.25f);
            foreach (var fr in frame.GetComponentsInChildren<MeshRenderer>()) fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var fc = GO("FrameCollider", root.transform, new Vector3(0f, 0.80f, 4.25f)).AddComponent<BoxCollider>();
            fc.size = new Vector3(0.62f, 0.18f, 8.0f);

            var surf = MeshGO("BeltSurface", root.transform, surfaceMesh, new[] { M("BeltSurface") }, new Vector3(0f, 0.900f, 0.25f), Quaternion.identity, Vector3.one, false);
            var sc = surf.gameObject.AddComponent<BoxCollider>();
            sc.center = new Vector3(0f, -0.01f, 4.0f);
            sc.size = new Vector3(0.58f, 0.02f, 8.0f);
            var scroller = surf.gameObject.AddComponent<BeltSurfaceScroller>();
            scroller.belt = belt; scroller.surfaceRenderer = surf; scroller.tileLength = 0.6f;
            belt.surface = scroller;

            var rl = MeshGO("Rail_L", root.transform, railMesh, new[] { M("Hazard") }, new Vector3(-0.31f, 0.93f, 4.25f), Quaternion.identity, Vector3.one, true);
            var rr = MeshGO("Rail_R", root.transform, railMesh, new[] { M("Hazard") }, new Vector3(0.31f, 0.93f, 4.25f), Quaternion.identity, Vector3.one, true);
            rl.gameObject.AddComponent<BoxCollider>(); rr.gameObject.AddComponent<BoxCollider>();
            belt.rails = new Renderer[] { rl, rr };

            var rollers = new RollerSpinner[2];
            float[] rz = { 0.25f, 8.25f };
            for (int i = 0; i < 2; i++)
            {
                var ro = MeshGO("Roller_" + i, root.transform, Cylinder, new[] { M("Steel") }, new Vector3(0f, 0.85f, rz[i]), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.1f, 0.30f, 0.1f), true);
                rollers[i] = ro.gameObject.AddComponent<RollerSpinner>();
                rollers[i].radius = 0.05f;
                rollers[i].localAxis = Vector3.up;
            }
            belt.rollers = rollers;

            var chute = GO("MissedChute", root.transform, Vector3.zero).transform;
            Box("Floor", chute, new Vector3(0f, 0.36f, 0.16f), new Vector3(0.62f, 0.04f, 0.32f), M("Chute"), true, false, 0f, Quaternion.Euler(-12f, 0f, 0f));
            Box("Lip", chute, new Vector3(0f, 0.48f, 0.0f), new Vector3(0.62f, 0.26f, 0.04f), M("Chute"), true);
            Box("SideL", chute, new Vector3(-0.31f, 0.48f, 0.16f), new Vector3(0.03f, 0.26f, 0.32f), M("Chute"), true);
            Box("SideR", chute, new Vector3(0.31f, 0.48f, 0.16f), new Vector3(0.03f, 0.26f, 0.32f), M("Chute"), true);
            var strip = Box("LightStrip", chute, new Vector3(0f, 0.62f, 0.0f), new Vector3(0.62f, 0.025f, 0.05f), M("MissedRed"));
            Label3D("MissedText", chute, new Vector3(0f, 0.49f, -0.025f), Quaternion.identity, "MISSED", 1.1f, SpeedTheme.Hex(0xFF4040), 0.6f, 0.15f);
            var mz = chute.gameObject.AddComponent<MissedZone>();
            mz.lightStrip = strip;
            belt.missedZone = mz;

            var hum = GO("Hum", root.transform, new Vector3(0f, 0.8f, 4f)).AddComponent<AudioSource>();
            hum.clip = SpeedAudioGen.Load("belt_hum");
            hum.loop = true; hum.playOnAwake = false; hum.volume = 0.25f; hum.spatialBlend = 1f; hum.minDistance = 1f; hum.maxDistance = 15f;
            belt.hum = hum;
            return belt;
        }

        static void BuildMarkers(SceneRefs r, Transform station)
        {
            r.markers = GO("Markers_AB", station, Vector3.zero);
            var t = r.markers.transform;
            foreach (var mk in new[] { new { z = 4.50f, n = "A" }, new { z = 2.50f, n = "B" } })
            {
                Box("Line_" + mk.n, t, new Vector3(0f, 0.907f, mk.z), new Vector3(0.60f, 0.004f, 0.035f), M("Marker"));
                Box("Post_" + mk.n, t, new Vector3(-0.55f, 0.66f, mk.z), new Vector3(0.05f, 1.32f, 0.05f), M("Marker"), true, true);
                Box("Board_" + mk.n, t, new Vector3(-0.55f, 1.40f, mk.z), new Vector3(0.20f, 0.16f, 0.02f), M("Sign"));
                Label3D("Label_" + mk.n, t, new Vector3(-0.55f, 1.40f, mk.z - 0.012f), Quaternion.identity, mk.n, 1.5f, SpeedTheme.Hex(0x2B2E3A), 0.2f, 0.16f);
            }
            Box("Bracket", t, new Vector3(-0.47f, 1.22f, 3.5f), new Vector3(0.02f, 0.02f, 2.0f), M("Marker"));
            Box("TickA", t, new Vector3(-0.47f, 1.22f, 4.5f), new Vector3(0.02f, 0.10f, 0.02f), M("Marker"));
            Box("TickB", t, new Vector3(-0.47f, 1.22f, 2.5f), new Vector3(0.02f, 0.10f, 0.02f), M("Marker"));
            Vector3 lp = new Vector3(-0.47f, 1.31f, 3.5f);
            Label3D("Label_2m", t, lp, FaceEye(lp, true), "2 m", 1.2f, Color.white, 0.4f, 0.14f);
        }

        static SortBin BuildBin(string name, Transform parent, ParcelColor color, Vector3 mouth, bool practice, string labelOverride = null, bool anyColor = false)
        {
            bool left = mouth.x < 0f;
            float hc = mouth.y;
            var root = GO(name, parent, new Vector3(mouth.x, 0f, mouth.z), Quaternion.Euler(0f, left ? 52f : 128f, 0f)).transform;
            Material body = practice ? M("BinGrey") : M("Bin" + ColorNames[(int)color]);
            Material inner = practice ? M("BinInnerGrey") : M("BinInner" + ColorNames[(int)color]);
            float baseTop = hc - 0.275f;
            var parts = new System.Collections.Generic.List<Renderer>();
            parts.Add(Box("Base", root, new Vector3(0f, baseTop * 0.5f, 0f), new Vector3(0.70f, baseTop, 0.70f), body, true, true, 0.02f));
            parts.Add(Box("Backboard", root, new Vector3(-0.32f, (hc + 0.62f) * 0.5f, 0f), new Vector3(0.06f, hc + 0.62f, 0.70f), body, true, true, 0.02f));
            parts.Add(Box("WallFront", root, new Vector3(0f, (hc + 0.30f) * 0.5f, -0.32f), new Vector3(0.70f, hc + 0.30f, 0.06f), body, true, true, 0.02f));
            parts.Add(Box("WallBack", root, new Vector3(0f, (hc + 0.30f) * 0.5f, 0.32f), new Vector3(0.70f, hc + 0.30f, 0.06f), body, true, true, 0.02f));
            parts.Add(Box("Lip", root, new Vector3(0.32f, baseTop + 0.04f, 0f), new Vector3(0.06f, 0.08f, 0.58f), body, true, true, 0.015f));
            Box("CavityFloor", root, new Vector3(0f, baseTop + 0.004f, 0f), new Vector3(0.56f, 0.008f, 0.56f), inner);
            Box("CavityBack", root, new Vector3(-0.285f, hc + 0.05f, 0f), new Vector3(0.01f, 0.55f, 0.56f), inner);

            var trig = GO("Trigger", root, new Vector3(0f, baseTop + 0.125f, 0f)).AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(0.50f, 0.25f, 0.50f);
            var mouthT = GO("Mouth", root, new Vector3(0.02f, hc + 0.05f, 0f)).transform;

            // white label plate (0.42 x 0.20) on the backboard, facing the belts and the player
            string label = labelOverride ?? (practice ? "BIN" : SpeedTheme.Name(color));
            var canvas = Canvas3D("Label", root, new Vector3(-0.285f, hc + 0.45f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector2(420f, 200f), false);
            canvas.localScale = Vector3.one * 0.0013f;
            Img(canvas, "Plate", Vector2.zero, new Vector2(420f, 200f), Color.white, Spr("UI_Rounded"), true);
            if (!practice)
            {
                Img(canvas, "Cube", new Vector2(-135f, 5f), new Vector2(120f, 120f), Color.white, Spr("Icon_Cube_" + color), false);
                Img(canvas, "Shape", new Vector2(150f, -58f), new Vector2(46f, 46f), Color.white, Spr(ShapeSprites[(int)color]), false);
            }
            Txt(canvas, "Name", new Vector2(practice ? 0f : 55f, 22f), new Vector2(practice ? 380f : 270f, 110f), label, label.Length > 5 ? 64f : 84f, practice ? SpeedTheme.Hex(0x4A5263) : theme.Parcel(color), FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
            var nameTxt = canvas.Find("Name").GetComponent<TMPro.TextMeshProUGUI>();
            nameTxt.textWrappingMode = TMPro.TextWrappingModes.NoWrap; nameTxt.enableAutoSizing = true; nameTxt.fontSizeMin = 30f; nameTxt.fontSizeMax = 84f;

            var bin = root.gameObject.AddComponent<SortBin>();
            bin.color = color;
            bin.acceptsAny = practice || anyColor;
            bin.displayName = label;
            bin.trigger = trig;
            trig.gameObject.AddComponent<SortBinTrigger>().bin = bin;
            bin.mouth = mouthT;
            bin.flashRenderers = parts.ToArray();
            var src = root.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 1f;
            bin.source = src;
            return bin;
        }

        static PedestalButton PedButton(string name, Transform parent, Vector3 local, Mesh capMesh, Vector3 capScale, Material capMat, Vector3 colliderSize, string text, Color emission)
        {
            var g = GO(name, parent, local);
            var cap = MeshGO("Cap", g.transform, capMesh, new[] { capMat }, Vector3.zero, Quaternion.identity, capScale, true);
            var bc = g.AddComponent<BoxCollider>();
            bc.size = colliderSize;
            g.AddComponent<XRSimpleInteractable>();
            var pf = g.AddComponent<XRPokeFilter>();
            pf.pokeCollider = bc;
            pf.pokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData { pokeDirection = PokeAxis.NegativeY });
            var pb = g.AddComponent<PedestalButton>();
            pb.cap = cap.transform;
            pb.capRenderer = cap;
            pb.litEmission = emission;
            if (!string.IsNullOrEmpty(text))
                pb.label = Label3D("Label", g.transform, new Vector3(0f, colliderSize.y * 0.5f + 0.004f, -colliderSize.z * 0.5f - 0.02f), Quaternion.Euler(60f, 0f, 0f), text, 0.32f, Color.white, 0.2f, 0.05f);
            return pb;
        }

        static void BuildPedestal(SceneRefs r, Transform station)
        {
            var root = GO("Pedestal", station, new Vector3(-0.62f, 0f, 0.10f)).transform;
            for (int i = 0; i < 8; i++)
                Box("Post_" + i, root, new Vector3(0f, 0.06f + i * 0.115f, 0f), new Vector3(0.14f, 0.115f, 0.14f), i % 2 == 0 ? M("Lane") : M("Divider"), true, true);
            var top = GO("Top", root, new Vector3(0f, 0.98f, 0f), Quaternion.Euler(-30f, 0f, 0f)).transform;
            Box("Plate", top, Vector3.zero, new Vector3(0.50f, 0.05f, 0.34f), M("Pedestal"), true, true, 0.015f);

            r.startButton = PedButton("START", top, new Vector3(-0.13f, 0.045f, 0.05f), Sphere, new Vector3(0.12f, 0.07f, 0.12f), M("ButtonGreen"), new Vector3(0.13f, 0.08f, 0.13f), "START", new Color(0.2f, 1f, 0.35f));
            r.restartButton = PedButton("RESTART", top, new Vector3(0.08f, 0.035f, 0.08f), Rounded(new Vector3(0.10f, 0.035f, 0.07f), 0.012f), Vector3.one, M("ButtonOrange"), new Vector3(0.10f, 0.05f, 0.07f), "RESTART", new Color(1f, 0.55f, 0.1f));
            var keys = GO("SpeedKeys", top, Vector3.zero).transform;
            r.pedestalKeys = keys.gameObject;
            r.speedKeys = new PedestalButton[5];
            for (int i = 0; i < 5; i++)
            {
                var k = PedButton("Key_" + SpeedMath.Mps(SpeedMath.Speeds[i]), keys, new Vector3(-0.17f + i * 0.085f, 0.035f, -0.10f), Rounded(new Vector3(0.08f, 0.035f, 0.06f), 0.012f), Vector3.one, M("ButtonKey"), new Vector3(0.08f, 0.05f, 0.06f), null, new Color(0.16f, 0.71f, 1f));
                k.speedValue = (float)SpeedMath.Speeds[i];
                k.label = Label3D("Num", k.transform, new Vector3(0f, 0.019f, 0f), Quaternion.Euler(90f, 0f, 0f), SpeedMath.Mps(SpeedMath.Speeds[i]), 0.3f, Color.white, 0.08f, 0.05f);
                r.speedKeys[i] = k;
            }
            Label3D("KeysCaption", top, new Vector3(-0.0f, 0.03f, -0.155f), Quaternion.Euler(60f, 0f, 0f), "SPEED (m/s)", 0.26f, SpeedTheme.Hex(0xFFC21A), 0.4f, 0.04f);
        }

        static void BuildFX(SceneRefs r)
        {
            var root = GO("FX", null, Vector3.zero).transform;
            var sparksGo = GO("Sparks", root, Vector3.zero);
            var ps = sparksGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
            main.gravityModifier = 1f;
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.06f;
            var psr = sparksGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = M("Sparks");
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var fx = root.gameObject.AddComponent<FeedbackFX>();
            fx.sparks = ps;
            fx.texts = new FloatingText[6];
            for (int i = 0; i < 6; i++)
            {
                var c = Canvas3D("FloatText_" + i, root, Vector3.zero, Quaternion.identity, new Vector2(700f, 260f), false);
                var t = Txt(c, "Text", Vector2.zero, new Vector2(700f, 260f), "+10", 100f, Color.white, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Center);
                t.outlineWidth = 0.18f;
                t.outlineColor = new Color32(2, 25, 81, 255);
                var ft = c.gameObject.AddComponent<FloatingText>();
                ft.label = t;
                c.gameObject.SetActive(false);
                fx.texts[i] = ft;
            }
        }
    }
}