using UnityEngine;

namespace DistanceDisplacement.NumberSmash
{
    /// <summary>
    /// Pooled punch-shatter effect: low-poly glass shards with coloured glints, small bright impact sparks and an expanding burst
    /// ring. No colliders and no rigidbodies, so nothing blocks locomotion or touches another window. Everything flies away from the
    /// player (along the window's outward normal) and is gone within about a second. Allocation-free after Awake.
    /// </summary>
    public sealed class NSShardPool : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        struct Piece
        {
            public Transform t;
            public Renderer r;
            public Vector3 velocity;
            public Vector3 spin;
            public Vector3 scale;
            public float age;
            public float life;
            public bool active;
        }

        public Mesh shardMesh;
        public Material shardMaterial;
        [Tooltip("Optional flat ring mesh (XZ plane) and transparent material for the burst ring.")]
        public Mesh ringMesh;
        public Material ringMaterial;
        public int poolSize = 120;
        public int shardsPerBreak = 30;
        public int sparksPerBreak = 14;
        public int ringPoolSize = 4;
        public Vector2 lifetime = new Vector2(0.55f, 0.95f);
        public float gravity = 2.5f;
        public Vector2 panelSize = new Vector2(0.7f, 0.85f);

        Piece[] pieces;
        Piece[] rings;
        int next, nextRing;
        MaterialPropertyBlock block;
        readonly System.Random rng = new System.Random(1234);

        public int ActiveCount { get; private set; }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            pieces = new Piece[Mathf.Max(1, poolSize)];
            for (int i = 0; i < pieces.Length; i++) pieces[i] = Make("Shard " + i, shardMesh, shardMaterial);
            if (ringMesh != null && ringMaterial != null)
            {
                rings = new Piece[Mathf.Max(1, ringPoolSize)];
                for (int i = 0; i < rings.Length; i++) rings[i] = Make("Burst ring " + i, ringMesh, ringMaterial);
            }
        }

        Piece Make(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return new Piece { t = go.transform, r = mr };
        }

        float Range(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        public void Burst(Vector3 centre, Quaternion rotation, Vector3 away, Color tint)
        {
            Burst(centre, rotation, away, tint, 1f);
        }

        /// <summary>Punch shatter at a window. away = outward normal (away from the player's face); power 1..2 scales the burst.</summary>
        public void Burst(Vector3 centre, Quaternion rotation, Vector3 away, Color tint, float power)
        {
            if (pieces == null) return;
            power = Mathf.Clamp(power, 1f, 2f);
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            int shards = Mathf.RoundToInt(shardsPerBreak * (0.8f + 0.2f * power));
            for (int k = 0; k < shards; k++)
            {
                // most shards keep the glass tint, some carry bright coloured glints
                Color c = k % 3 == 0 ? NSPalette.Glints[k % NSPalette.Glints.Length] : Color.Lerp(NSPalette.GlassNeutral, tint, 0.5f);
                float x = Range(-0.5f, 0.5f) * panelSize.x;
                float y = Range(-0.5f, 0.5f) * panelSize.y;
                float size = Range(0.05f, 0.13f);
                Vector3 v = away * Range(1.0f, 2.2f) * power + right * (x * Range(2f, 4f)) + up * (y * Range(1.5f, 3f) + Range(0.2f, 0.9f));
                Spawn(centre + right * x + up * y, new Vector3(size, size * Range(0.6f, 1.4f), size), v, Range(lifetime.x, lifetime.y), c, 1.2f);
            }
            for (int k = 0; k < sparksPerBreak; k++)
            {
                // tiny bright impact sparks, faster and shorter-lived
                Color c = k % 2 == 0 ? NSPalette.NextGold : Color.white;
                Vector3 dir = (away * Range(0.6f, 1.2f) + right * Range(-1f, 1f) + up * Range(-0.6f, 1f)).normalized;
                float s = Range(0.015f, 0.03f);
                Spawn(centre + away * 0.05f, new Vector3(s, s, s * 3f), dir * Range(2.5f, 4.5f) * power, Range(0.25f, 0.5f), c, 3f);
            }
            if (rings != null)
            {
                ref Piece ring = ref rings[nextRing];
                nextRing = (nextRing + 1) % rings.Length;
                ring.t.position = centre + away * 0.03f;
                ring.t.rotation = rotation * Quaternion.Euler(-90f, 0f, 0f);   // ring mesh lies in XZ: stand it in the window plane
                ring.scale = Vector3.one * 0.25f;
                ring.velocity = Vector3.zero;
                ring.spin = Vector3.zero;
                ring.age = 0f;
                ring.life = 0.45f;
                block.SetColor(BaseColorId, new Color(tint.r, tint.g, tint.b, 0.9f));
                ring.r.SetPropertyBlock(block);
                ring.t.localScale = ring.scale;
                if (!ring.active) { ring.active = true; ring.t.gameObject.SetActive(true); }
            }
        }

        void Spawn(Vector3 position, Vector3 scale, Vector3 velocity, float life, Color color, float glow)
        {
            ref Piece s = ref pieces[next];
            next = (next + 1) % pieces.Length;
            s.t.position = position;
            s.t.rotation = Random.rotationUniform;
            s.scale = scale;
            s.t.localScale = scale;
            s.velocity = velocity;
            s.spin = new Vector3(Range(-720f, 720f), Range(-720f, 720f), Range(-720f, 720f));
            s.age = 0f;
            s.life = life;
            block.SetColor(BaseColorId, new Color(color.r, color.g, color.b, 1f));
            block.SetColor(EmissionColorId, color * glow);
            s.r.SetPropertyBlock(block);
            if (!s.active) { s.active = true; s.t.gameObject.SetActive(true); }
        }

        void Update()
        {
            if (pieces == null) return;
            float dt = Time.deltaTime;
            int active = 0;
            for (int i = 0; i < pieces.Length; i++)
            {
                ref Piece s = ref pieces[i];
                if (!s.active) continue;
                s.age += dt;
                if (s.age >= s.life) { s.active = false; s.t.gameObject.SetActive(false); continue; }
                active++;
                s.velocity += Vector3.down * (gravity * dt);
                s.velocity *= 1f - Mathf.Min(1f, 1.5f * dt);
                s.t.position += s.velocity * dt;
                s.t.Rotate(s.spin * dt, Space.Self);
                float k = 1f - s.age / s.life;
                s.t.localScale = s.scale * (k * k * (3f - 2f * k));
            }
            if (rings != null)
                for (int i = 0; i < rings.Length; i++)
                {
                    ref Piece r = ref rings[i];
                    if (!r.active) continue;
                    r.age += dt;
                    if (r.age >= r.life) { r.active = false; r.t.gameObject.SetActive(false); continue; }
                    active++;
                    float k = r.age / r.life;
                    r.t.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.9f, 1f - (1f - k) * (1f - k));
                    r.r.GetPropertyBlock(block);
                    var c = block.GetColor(BaseColorId);
                    c.a = 0.9f * (1f - k);
                    block.SetColor(BaseColorId, c);
                    r.r.SetPropertyBlock(block);
                }
            ActiveCount = active;
        }

        /// <summary>Hides every piece immediately (round reset).</summary>
        public void Clear()
        {
            if (pieces != null)
                for (int i = 0; i < pieces.Length; i++)
                    if (pieces[i].active) { pieces[i].active = false; pieces[i].t.gameObject.SetActive(false); }
            if (rings != null)
                for (int i = 0; i < rings.Length; i++)
                    if (rings[i].active) { rings[i].active = false; rings[i].t.gameObject.SetActive(false); }
            ActiveCount = 0;
        }
    }
}
