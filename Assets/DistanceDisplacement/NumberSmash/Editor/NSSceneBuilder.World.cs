using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DistanceDisplacement.NumberSmash.Editor
{
    public static partial class NSSceneBuilder
    {
        /// <summary>Centre of the square (derived from the track size).</summary>
        static Vector3 Centre { get { return new Vector3((float)NSTrackGeometry.CentreX, 0f, (float)NSTrackGeometry.CentreZ); } }

        // ------------------------------------------------------------------ lighting (scene-local settings only)
        /// <summary>Height of the park lawn around the raised paved walkway (the walkway top is the floor, y = 0).</summary>
        const float GroundY = -0.15f;

        static void BuildLighting(SceneRefs r)
        {
            // warm afternoon sun from the HDRI's sun direction (behind-right of a learner at START), soft fill from the sky
            var sunGo = new GameObject("Sun (warm afternoon light)");
            sunGo.transform.SetParent(r.lighting, false);
            sunGo.transform.rotation = Quaternion.LookRotation(-skySunDir, Vector3.up);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;      // the only shadow-casting light (Quest's URP asset renders it as hard, 50 m, 1 cascade)
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.4f;
            r.sun = sun;

            RenderSettings.skybox = art.skybox;
            RenderSettings.sun = sun;
            // ambient sampled from the sky panorama (trilight keeps it cheap and independent of baking)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyZenith * 0.95f;
            RenderSettings.ambientEquatorColor = skyHorizon * 0.82f;
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.35f, 0.26f);
            RenderSettings.reflectionIntensity = 0.6f;
            // soft haze toward the horizon, matching the sky's horizon colour
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = skyFog;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 165f;

            string path = DataDir + "/NS_LightingSettings.lighting";
            AssertInRoot(path);
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = new LightingSettings { name = "NS_LightingSettings" };
                settings.bakedGI = false;
                settings.realtimeGI = false;
                AssetDatabase.CreateAsset(settings, path);
            }
            else
            {
                settings.bakedGI = false;
                settings.realtimeGI = false;
            }
            MarkTouched(settings);
            Lightmapping.lightingSettings = settings;
        }

        // ------------------------------------------------------------------ arena
        static void BuildArena(SceneRefs r)
        {
            var arena = r.arena;
            float side = Side, lane = Lane;
            // one continuous paved walkway (stone slabs, same geometry as before) with a painted line across the lane at every station
            MeshObject("Walkway (" + (2 * lane) + " m wide, stone paving)", arena, art.walkway, art.walkwayMat, false, true);
            MeshObject("Station lines (every " + NSTrackGeometry.StationSpacing + " m)", arena, art.stationLines, art.stationLine, false, true);
            // concrete border the walkway is set into (flush, 1 cm lower), standing 14 cm above the lawn like a kerb
            var bed = MeshObject("Concrete border", arena, art.slab, art.concrete, false, true);
            bed.transform.localPosition = new Vector3(side * 0.5f, -0.137f, side * 0.5f);

            // each side of the square keeps its own colour as painted kerb lines (inner and outer edge of the lane)
            var trims = MeshObject("Side lines (painted: pink / turquoise / violet / periwinkle)", arena, art.sideTrimMesh, art.sideTrims[0], false, true);
            trims.GetComponent<MeshRenderer>().sharedMaterials = art.sideTrims;
            MeshObject("Wooden fence", arena, art.rails, art.rail, true, true);

            // non-walkable centre: a flat mown lawn with a paved compass plaza (nothing tall: the blue arrow crosses it at 6 cm)
            var centre = Child(arena, "Blocked centre (lawn + compass, scenery only)", Centre);
            // top at -4 mm: above the concrete border slab (-12 mm), below the walkway and the blue arrow (+6 cm)
            MeshObject("Lawn", centre, art.centreBed, art.grassAlt, false, true).transform.localPosition = new Vector3(0f, -0.104f, 0f);
            MeshObject("Lawn edge", centre, art.curb, art.concreteDark, false, true).transform.localPosition = new Vector3(0f, -0.002f, 0f);
            MeshObject("Compass plaza", centre, art.plazaDisc, art.walkwayMat, false, true).transform.localPosition = new Vector3(0f, -0.05f, 0f);
            MeshObject("Compass cross", centre, art.compassCross, art.paint, false, true).transform.localPosition = new Vector3(0f, 0.01f, 0f);
            var ring = MeshObject("Compass ring", centre, art.homeRing, art.paint, false, true);
            ring.transform.localPosition = new Vector3(0f, 0.013f, 0f);
            ring.transform.localScale = Vector3.one * 2.6f;
            // compass convention (NSDirectionUtil): START -> window 20 (+X) runs WEST, so +X is West and +Z is South
            string[] letters = { "S", "W", "N", "E" };
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                var t = Text3D(centre, "Compass " + letters[i], letters[i], dirs[i] * 1.72f + new Vector3(0f, 0.016f, 0f), new Vector2(0.5f, 0.5f), 3.2f, Color.white);
                t.fontSharedMaterial = art.fontOutlined;
                t.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // home marker at station 0
            var home = MeshObject("Home marker (station 0)", arena, art.homeRing, art.home, false, true);
            home.transform.localPosition = NSTrackGeometry.StationPosition(0) + new Vector3(0f, 0.012f, 0f);
            var homeLabel = Text3D(arena, "Home label", "START / HOME", NSTrackGeometry.StationPosition(0) + new Vector3(1.1f, 0.02f, -0.2f), new Vector2(1.6f, 0.3f), 1.5f, NSPalette.HomeTeal);
            homeLabel.fontSharedMaterial = art.fontOutlined;
            homeLabel.transform.localRotation = Quaternion.Euler(90f, 90f, 0f);

            BuildCompassSign(arena);
        }

        /// <summary>Where the "W &lt;-  -&gt; E" sign stands: outside the fence beside the first side, ahead and to the right at START.</summary>
        public static readonly Vector3 CompassSignPos = new Vector3(9f, 0f, -2.7f);

        /// <summary>
        /// A standing compass sign beside the first side of the track, read from the lane: "W &lt;-   -&gt; E". The left arrow
        /// points along +X, the way START -> window 20 runs (WEST); the right arrow points back past START (EAST).
        /// </summary>
        static void BuildCompassSign(Transform arena)
        {
            var sign = Child(arena, "Compass sign (W <- -> E)", CompassSignPos);
            // the TMP text faces local -Z; turned 180 degrees it faces +Z, i.e. the lane, and its left side is world +X (West)
            sign.localRotation = Quaternion.Euler(0f, 180f, 0f);
            for (int i = 0; i < 2; i++)
            {
                var post = MeshObject("Post " + i, sign, art.kioskPost, art.stand, true, true);
                post.transform.localPosition = new Vector3(i == 0 ? -1.2f : 1.2f, 1.0f, 0.06f);
                post.transform.localScale = new Vector3(1f, 2.0f, 1f);
            }
            var board = MeshObject("Board", sign, art.signBoard, art.panel, true, true);
            board.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            var big = Text3D(sign, "W <- -> E", "<color=#52CCFF>W ←</color>   <color=#FFFFFF>→ E</color>",
                new Vector3(0f, 2.3f, -0.05f), new Vector2(2.9f, 0.7f), 5f, Color.white);
            big.fontSharedMaterial = art.fontOutlined;
            var small = Text3D(sign, "Caption", "← to window 20          to START →", new Vector3(0f, 1.8f, -0.05f), new Vector2(2.9f, 0.3f), 2.0f, NSPalette.NextGold);
            small.fontSharedMaterial = art.fontOutlined;
        }

        // ------------------------------------------------------------------ the park around the square
        /// <summary>Distance (XZ) from p to the track's centreline square (0 inside it).</summary>
        static float OutsideSquare(Vector3 p)
        {
            float side = Side;
            float dx = Mathf.Max(0f, Mathf.Max(-p.x, p.x - side));
            float dz = Mathf.Max(0f, Mathf.Max(-p.z, p.z - side));
            if (p.x >= 0f && p.x <= side && p.z >= 0f && p.z <= side) return 0f;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static void BuildEnvironment(SceneRefs r)
        {
            var env = r.environment;
            var C = Centre;
            float side = Side;

            // a wide mown lawn to the horizon (its edge is lost in the haze)
            MeshObject("Park lawn (" + Mathf.RoundToInt(2 * LawnRadius) + " m)", env, art.lawnDisc, art.grass, false, true).transform.localPosition = C + new Vector3(0f, GroundY, 0f);

            // portal beyond the far (South) side on a small concrete plaza, facing the track
            var portalPos = new Vector3(C.x, 0f, side + 3.8f);
            MeshObject("Portal plaza", env, art.portalPad, art.concrete, false, true).transform.localPosition = portalPos + new Vector3(0f, -0.06f, 0f);
            var portal = (GameObject)PrefabUtility.InstantiatePrefab(art.portalPrefab, env);
            portal.name = "Portal (exit)";
            portal.transform.SetPositionAndRotation(portalPos, Quaternion.Euler(0f, 180f, 0f));
            r.portal = portal.GetComponent<NSPortal>();

            // keep-clear spots: the how-to-play board and its robot, the portal approach
            var boardPos = NSInfoBoard.DefaultPosition; boardPos.y = 0f;
            var boardFwd = boardPos; boardFwd.y = 0f;
            var mascotPos = boardPos + Quaternion.LookRotation(boardFwd.normalized, Vector3.up) * Vector3.right * 2.3f;
            var taken = new System.Collections.Generic.List<Vector4>();   // xyz = position, w = radius
            taken.Add(new Vector4(boardPos.x, 0f, boardPos.z, 3.2f));
            taken.Add(new Vector4(mascotPos.x, 0f, mascotPos.z, 2f));
            taken.Add(new Vector4(CompassSignPos.x, 0f, CompassSignPos.z, 2.4f));
            System.Func<Vector3, float, bool> free = (p, radius) =>
            {
                if (Mathf.Abs(p.x - C.x) < 4.8f && p.z > side && p.z < side + 12f) return false;   // portal approach
                foreach (var t in taken)
                    if (new Vector2(p.x - t.x, p.z - t.z).magnitude < radius + t.w) return false;
                return true;
            };

            // park furniture: a bench outside each side (facing the track) and a lamp post beyond each corner
            var furniture = Child(env, "Park furniture");
            Vector3[] benchPos = { new Vector3(13f, GroundY, -3.7f), new Vector3(side + 3.7f, GroundY, 7f), new Vector3(4.5f, GroundY, side + 3.7f), new Vector3(-3.7f, GroundY, 13f) };
            Vector3[] benchOut = { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                var b = MeshObject("Bench " + i, furniture, art.benchMesh, art.rail, true, true);
                b.GetComponent<MeshRenderer>().sharedMaterials = new[] { art.rail, art.metalDark };
                b.transform.SetPositionAndRotation(benchPos[i], Quaternion.LookRotation(benchOut[i], Vector3.up));
                taken.Add(new Vector4(benchPos[i].x, 0f, benchPos[i].z, 1.6f));
            }
            Vector3[] corners = { new Vector3(0f, 0f, 0f), new Vector3(side, 0f, 0f), new Vector3(side, 0f, side), new Vector3(0f, 0f, side) };
            for (int i = 0; i < 4; i++)
            {
                var diag = (corners[i] - C); diag.y = 0f;
                var p = corners[i] + diag.normalized * 3.2f; p.y = GroundY;
                var lamp = MeshObject("Lamp post " + i, furniture, art.lampMesh, art.metalDark, true, true);
                lamp.GetComponent<MeshRenderer>().sharedMaterials = new[] { art.metalDark, art.lampGlass };
                lamp.transform.position = p;
                taken.Add(new Vector4(p.x, 0f, p.z, 1.2f));
            }

            var rng = new System.Random(5);
            System.Func<float> rnd = () => (float)rng.NextDouble();
            var veg = Child(env, "Vegetation (HQP low-poly pack)");

            // trees around (never on) the track: a near ring that casts shadows, then a far tree line into the haze
            string[] nearTrees = { "Trees/Oak Trees/Oak Trees/Oak_Tree_1.prefab", "Trees/Oak Trees/Oak Trees/Oak_Tree_2.prefab", "Trees/Oak Trees/Oak Trees/Oak_Tree_3.prefab",
                                   "Trees/Oak Trees/Oak Trees/Oak_Tree_4.prefab", "Trees/Birch Trees/Birch Trees/Green_Birch_Tree_1.prefab", "Trees/Birch Trees/Birch Trees/Green_Birch_Tree_2.prefab",
                                   "Trees/Birch Trees/Birch Trees/Green_Birch_Tree_3.prefab", "Trees/Oak Trees/Oak Trees/Oak_Tree_5.prefab" };
            string[] farTrees = { "Trees/Fir Trees/Fir Trees/Fir_Tree_1.prefab", "Trees/Fir Trees/Fir Trees/Fir_Tree_2.prefab", "Trees/Fir Trees/Fir Trees/Fir_Tree_3.prefab",
                                  "Trees/Fir Trees/Fir Trees/Fir_Tree_4.prefab", "Trees/Oak Trees/Oak Trees/Oak_Tree_6.prefab", "Trees/Oak Trees/Oak Trees/Oak_Tree_7.prefab",
                                  "Trees/Oak Trees/Oak Trees/Oak_Tree_8.prefab", "Trees/Birch Trees/Birch Trees/Green_Birch_Tree_4.prefab", "Trees/Birch Trees/Birch Trees/Green_Birch_Tree_5.prefab" };
            PlaceRing(veg, rng, C, nearTrees, 16, 19f, 34f, 5.5f, 7f, 10.5f, true, free, taken, 6.5f, true);
            PlaceRing(veg, rng, C, farTrees, 18, 36f, 52f, 9f, 9f, 13f, false, free, taken, 7f, true);
            PlaceRing(veg, rng, C, farTrees, 46, 55f, 105f, 9f, 10f, 16f, false, free, taken, 6f, true);

            // bushes and flowers in beds a few metres outside the fence, rocks further out
            string[] bushes = { "Vegetation/Bushes/Bushes/Bush_1.prefab", "Vegetation/Bushes/Bushes/Bush_2.prefab", "Vegetation/Bushes/Bushes/Bush_3.prefab",
                                "Vegetation/Bushes/Bushes/Bush_5.prefab", "Vegetation/Bushes/Bushes/Bush_9.prefab", "Vegetation/Bushes/Flower Bushes/Pink_Flower_Bush_1.prefab",
                                "Vegetation/Bushes/Flower Bushes/Pink_Flower_Bush_3.prefab" };
            string[] flowers = { "Vegetation/Flowers/Yellow_Flower_1.prefab", "Vegetation/Flowers/White_Flower_1.prefab", "Vegetation/Flowers/Light_Purple_Flower_1.prefab",
                                 "Vegetation/Flowers/Orange_Flower_1.prefab", "Vegetation/Flowers/White_Flower_2.prefab" };
            string[] rocks = { "Rocks/Rocks/Rocks/Rock_1.prefab", "Rocks/Rocks/Rocks/Rock_3.prefab", "Rocks/Rocks/Rocks/Rock_5.prefab", "Rocks/Rocks/Rocks/Small_Rock_2.prefab", "Rocks/Rocks/Rocks/Small_Rock_4.prefab" };
            PlaceRing(veg, rng, C, bushes, 26, 0f, 0f, 1.6f, 0.8f, 1.5f, true, free, taken, 0f, false, 3.4f, 7.5f);
            PlaceRing(veg, rng, C, flowers, 22, 0f, 0f, 0.9f, 0.3f, 0.55f, false, free, taken, 0f, false, 3.2f, 8f);
            PlaceRing(veg, rng, C, rocks, 10, 0f, 0f, 2.5f, 0.5f, 1.3f, true, free, taken, 0f, false, 8f, 22f);

            Log("Park: " + vegetationCount + " HQP vegetation instances (" + vegetationTris + " triangles, shared materials: " + vegMats.Count + ")" +
                (vegetationMissing > 0 ? ", " + vegetationMissing + " missing -> procedural trees" : "") + ".");
            Log("Reused project assets: " + string.Join(", ", reusedSources));
        }

        /// <summary>
        /// Scatters prefabs either in a ring around the square's centre (radii minR..maxR) or, when nearMin/nearMax are set, at
        /// that distance outside the track square. Rejects spots on the track, the portal approach, the board and other objects.
        /// </summary>
        static void PlaceRing(Transform parent, System.Random rng, Vector3 C, string[] prefabs, int count, float minR, float maxR, float spacing,
            float minH, float maxH, bool shadows, System.Func<Vector3, float, bool> free, System.Collections.Generic.List<Vector4> taken,
            float trackClear, bool tree, float nearMin = 0f, float nearMax = 0f)
        {
            int placed = 0;
            for (int attempt = 0; attempt < count * 30 && placed < count; attempt++)
            {
                Vector3 p;
                if (nearMax > 0f)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float rad = Side * 0.7072f + nearMax + 1f;
                    p = C + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad * (float)Mathf.Sqrt((float)rng.NextDouble());
                    float o = OutsideSquare(p);
                    if (o < nearMin || o > nearMax) continue;
                }
                else
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float rad = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                    p = C + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rad;
                    if (OutsideSquare(p) < trackClear) continue;
                }
                if (!free(p, spacing * 0.5f)) continue;
                p.y = GroundY;
                float h = Mathf.Lerp(minH, maxH, (float)rng.NextDouble());
                string prefab = prefabs[rng.Next(prefabs.Length)];
                var go = Vegetation(parent, prefab, p, h, (float)rng.NextDouble() * 360f, shadows);
                if (go == null && tree) MakeTree(parent, p, h / 2.1f, art.leaf);
                else if (go == null) continue;
                taken.Add(new Vector4(p.x, 0f, p.z, spacing * 0.5f));
                placed++;
            }
        }

        /// <summary>Fallback tree (only when the HQP pack is missing): trunk and two foliage cones in natural colours.</summary>
        static void MakeTree(Transform parent, Vector3 local, float scale, Material foliage)
        {
            var t = Child(parent, "Tree (procedural fallback)", local);
            t.localScale = Vector3.one * scale;
            MeshObject("Trunk", t, art.trunkMesh, art.trunk, true, true);
            var top = MeshObject("Foliage", t, art.coneMesh, foliage, true, true);
            top.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var top2 = MeshObject("Foliage top", t, art.coneMesh, foliage, true, true);
            top2.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            top2.transform.localScale = Vector3.one * 0.7f;
        }

        // ------------------------------------------------------------------ stations
        /// <summary>
        /// Floor label pose: lying flat, its top pointing along the direction of travel used to ARRIVE at the station
        /// (station 0: the starting direction), placed 0.85 m to the inner side of the centreline. A learner walking
        /// forward therefore reads it upright as they approach.
        /// </summary>
        internal static void FloorLabelPose(int id, out Vector3 position, out Quaternion rotation)
        {
            double u = NSTrackGeometry.StationU(id);
            var travel = id == 0 ? NSTrackGeometry.TravelDirection(u, 1) : -NSTrackGeometry.TravelDirection(u, -1);
            var inner = Vector3.Cross(Vector3.up, travel);
            if (Vector3.Dot(inner, Centre - NSTrackGeometry.StationPosition(id)) < 0f) inner = -inner;
            position = NSTrackGeometry.StationPosition(id) + inner.normalized * 0.85f + Vector3.up * 0.012f;
            rotation = Quaternion.Euler(90f, Quaternion.LookRotation(travel, Vector3.up).eulerAngles.y, 0f);
        }

        static void BuildStations(SceneRefs r)
        {
            for (int id = 0; id < NSTrackGeometry.StationCount; id++)
            {
                var go = new GameObject("Station_" + id.ToString("00"));
                go.transform.SetParent(r.stationsRoot, false);
                go.transform.position = NSTrackGeometry.StationPosition(id);
                var station = go.AddComponent<NSStation>();
                station.SetStationId(id);

                // measurement anchor on the centreline: an empty transform (no floor disc, so no stray circles)
                var anchor = Child(go.transform, "Anchor (centreline)", new Vector3(0f, 0.01f, 0f));
                station.anchor = anchor;

                // ONE floor label per station ("15 m"), on the inner half of the lane, upright for a learner walking toward it
                FloorLabelPose(id, out var labelPos, out var labelRot);
                var floorLabel = Text3D(go.transform, "Floor label", NSTrackGeometry.Label(id) + " m", Vector3.zero, new Vector2(1.4f, 0.5f), 4f, NSPalette.SideAccent(NSTrackGeometry.StationSide(id)));
                floorLabel.transform.SetPositionAndRotation(labelPos, labelRot);
                floorLabel.fontSharedMaterial = art.fontOutlined;   // readable on the stone paving

                // the window FLOATS at punch height (no pad or column under it); NSNumberGlass bobs and sways its visual gently
                var glassGo = (GameObject)PrefabUtility.InstantiatePrefab(art.glassPrefab, go.transform);
                glassGo.name = "Glass_" + id.ToString("00");
                glassGo.transform.SetPositionAndRotation(NSTrackGeometry.GlassPosition(id, NSComfortOptions.StandingGlassHeight), NSTrackGeometry.GlassRotation(id));
                var glass = glassGo.GetComponent<NSNumberGlass>();
                var so = new SerializedObject(glass);
                so.FindProperty("stationId").intValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
                if (glass.numberLabel != null)
                {
                    glass.numberLabel.text = NSTrackGeometry.Label(id).ToString();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(glass.numberLabel);
                }
                station.glass = glass;
                r.stations[id] = station;
            }
        }
    }
}
