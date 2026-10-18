// ConveyorBelt: moves every OnBelt parcel with the exact uniform-motion law z = z0 - (D(t) - D0), where the belt
// distance D(t) = d0 + v (t - t0) is computed from time (no per-frame summing, no drift). Spawns parcels on an exact
// spacing lattice, scrolls the belt texture by the same D so chevrons stay locked to parcels, hands parcels that pass
// the end to the MissedZone, and lets thrown parcels re-join the belt.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedParcelSort
{
    public class ConveyorBelt : MonoBehaviour
    {
        public int beltId;
        [Tooltip("Belt speed in m/s (1 unit = 1 m).")]
        public float speed = 0.2f;
        public bool isLocked;
        public bool running;
        public bool spawnEnabled = true;
        public bool acceptRejoin = true;
        public bool silentParcels;
        public ParcelPool pool;
        public MissedZone missedZone;
        public BeltSurfaceScroller surface;
        public RollerSpinner[] rollers;
        public AudioSource hum;
        public Renderer[] rails;

        [NonSerialized] public Func<ParcelColor> colorSource;
        public readonly List<Parcel> parcels = new List<Parcel>(32);

        public event Action<Parcel> ParcelSpawned;

        double d0, t0, nextSpawnD;
        bool railPulse;
        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Brief naming: speed in cm/s.</summary>
        public float speedCmPerSec { get { return speed * 100f; } }
        public double Spacing { get { return SpeedMath.Spacing(speed); } }
        double RunV { get { return running ? speed : 0.0; } }
        static double FixedNow { get { return Time.fixedTimeAsDouble; } }

        public double DistanceAt(double t) { return d0 + RunV * (t - t0); }
        public double Distance { get { return DistanceAt(FixedNow); } }

        void Awake() { mpb = new MaterialPropertyBlock(); t0 = FixedNow; }

        void Rebase()
        {
            double t = FixedNow;
            d0 = DistanceAt(t);
            t0 = t;
        }

        public void SetSpeed(float v)
        {
            Rebase();
            speed = v;
            ReplanSpawn();
            if (hum) hum.pitch = 0.8f + 0.4f * v;
        }

        public void SetRunning(bool r)
        {
            if (r == running) return;
            Rebase();
            running = r;
            if (hum)
            {
                if (r && !hum.isPlaying && hum.isActiveAndEnabled) hum.Play();
                if (!r && hum.isPlaying) hum.Stop();
            }
        }

        public void SetRailPulse(bool on) { railPulse = on; if (!on) ApplyRail(Color.black); }

        public Vector3 WorldPoint(double z)
        {
            return transform.TransformPoint(0f, (float)(BeltKinematics.SurfaceY + BeltKinematics.ParcelHalf + 0.003), (float)z);
        }

        public float LocalZ(Parcel p)
        {
            if (p.state == ParcelState.OnBelt && p.belt == this) return (float)(p.joinZ - (Distance - p.joinD));
            return transform.InverseTransformPoint(p.transform.position).z;
        }

        public float TimeToEnd(Parcel p)
        {
            if (!running || speed <= 0f) return float.PositiveInfinity;
            return (float)BeltKinematics.TimeToEnd(LocalZ(p), speed);
        }

        public Parcel Spawn(ParcelColor c, double z)
        {
            if (pool == null) return null;
            var p = pool.Get(c);
            p.originBelt = this;
            p.originSpeed = speed;
            p.spawnTime = Time.time;
            p.silent = silentParcels;
            Join(p, z);
            if (ParcelSpawned != null) ParcelSpawned(p);
            return p;
        }

        public void Join(Parcel p, double z)
        {
            p.belt = this;
            p.beltId = beltId;
            p.joinZ = z;
            p.joinD = Distance;
            p.state = ParcelState.OnBelt;
            p.rb.isKinematic = true;
            p.rb.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 pos = WorldPoint(z);
            p.transform.SetPositionAndRotation(pos, transform.rotation);
            p.rb.position = pos;
            p.rb.rotation = transform.rotation;
            if (!parcels.Contains(p)) parcels.Add(p);
        }

        /// <summary>A thrown parcel landed on this belt surface: snap to the belt line and continue at this belt's v.</summary>
        public void Rejoin(Parcel p)
        {
            double z = transform.InverseTransformPoint(p.transform.position).z;
            if (z < BeltKinematics.BeltStartZ + 0.05 || z > BeltKinematics.BeltEndZ - 0.05) return;
            p.originBelt = this;
            p.originSpeed = speed;
            Join(p, z);
        }

        public void Detach(Parcel p)
        {
            parcels.Remove(p);
            if (p.belt == this) p.belt = null;
        }

        public void Clear()
        {
            for (int i = parcels.Count - 1; i >= 0; i--)
            {
                var p = parcels[i];
                parcels.RemoveAt(i);
                p.belt = null;
                if (pool) pool.Return(p);
            }
        }

        /// <summary>Fill z 0.70 .. 8.0 at the current spacing so the belt looks full immediately.</summary>
        public void Prefill() { Prefill(BeltKinematics.PrefillFrom); }

        /// <summary>Fill from the given z to 8.0 at the current spacing.</summary>
        public void Prefill(double from)
        {
            Clear();
            if (colorSource == null) return;
            var zs = BeltKinematics.PrefillPositions(speed);
            double shift = from - BeltKinematics.PrefillFrom;
            for (int i = 0; i < zs.Count; i++) if (zs[i] + shift <= BeltKinematics.PrefillTo + 1e-9) Spawn(colorSource(), zs[i] + shift);
            ReplanSpawn();
        }

        void ReplanSpawn()
        {
            double maxZ = double.NegativeInfinity;
            for (int i = 0; i < parcels.Count; i++)
            {
                if (parcels[i].state != ParcelState.OnBelt || parcels[i].isTest) continue;
                double z = LocalZ(parcels[i]);
                if (z > maxZ) maxZ = z;
            }
            double D = Distance;
            nextSpawnD = double.IsNegativeInfinity(maxZ) ? D : BeltKinematics.NextSpawnDistance(maxZ, Spacing, D);
        }

        void FixedUpdate()
        {
            double D = Distance;
            for (int i = parcels.Count - 1; i >= 0; i--)
            {
                var p = parcels[i];
                if (p == null || p.state != ParcelState.OnBelt || p.belt != this) { parcels.RemoveAt(i); continue; }
                double z = p.joinZ - (D - p.joinD);
                if (z < BeltKinematics.BeltStartZ)
                {
                    parcels.RemoveAt(i);
                    p.belt = null;
                    if (missedZone) missedZone.Handle(p, this);
                    else if (pool) pool.Return(p);
                    continue;
                }
                p.rb.MovePosition(WorldPoint(z));
            }

            if (running && spawnEnabled && speed > 0f && colorSource != null)
            {
                int guard = 0;
                while (D >= nextSpawnD && guard++ < 4)
                {
                    double z = BeltKinematics.SpawnZ - (D - nextSpawnD);
                    Spawn(colorSource(), z);
                    nextSpawnD += Spacing;
                }
            }
        }

        void Update()
        {
            // Rigidbody interpolation shows the pose one physics step behind, so the texture uses the same clock.
            double tv = Time.timeAsDouble - Time.fixedDeltaTime;
            double dv = DistanceAt(Math.Max(tv, t0 - 1.0));
            if (surface) surface.SetDistance(dv);
            if (rollers != null)
                for (int i = 0; i < rollers.Length; i++) if (rollers[i]) rollers[i].SetSurfaceSpeed((float)RunV);
            if (railPulse)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
                ApplyRail(new Color(0.16f, 0.71f, 1f) * (0.4f + 1.2f * k));
            }
        }

        void ApplyRail(Color c)
        {
            if (rails == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            for (int i = 0; i < rails.Length; i++)
            {
                if (!rails[i]) continue;
                if (c.maxColorComponent <= 0f) { rails[i].SetPropertyBlock(null); continue; }
                rails[i].GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, c);
                rails[i].SetPropertyBlock(mpb);
            }
        }
    }
}