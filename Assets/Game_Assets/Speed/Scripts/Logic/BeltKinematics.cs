// BeltKinematics: exact uniform-motion model of a parcel on a belt, z(t) = z0 - v (t - t0),
// plus the spawn lattice and grab-zone feasibility counts. Pure C#, no drift (time based).
using System;
using System.Collections.Generic;

namespace SpeedParcelSort
{
    public static class BeltKinematics
    {
        public const double BeltStartZ = 0.25;    // belt end nearest the player (missed chute)
        public const double BeltEndZ = 8.25;      // far end
        public const double SpawnZ = 8.10;
        public const double PrefillFrom = 0.70;
        public const double PrefillTo = 8.0;
        public const double GrabZoneMin = 0.30;
        public const double GrabZoneMax = 2.40;
        public const double MarkerA = 4.50;
        public const double MarkerB = 2.50;
        public const double ParcelSize = 0.28;
        public const double ParcelHalf = 0.14;
        public const double TestParcelZ = 4.90;
        public const double SurfaceY = 0.90;

        public static double Z(double zSpawn, double speed, double tSpawn, double t)
        {
            return zSpawn - speed * (t - tSpawn);
        }

        public static double TimeToReach(double zFrom, double zTo, double speed)
        {
            return speed <= 0 ? double.PositiveInfinity : (zFrom - zTo) / speed;
        }

        public static double TimeToEnd(double z, double speed)
        {
            return speed <= 0 ? double.PositiveInfinity : Math.Max(0, (z - BeltStartZ) / speed);
        }

        /// <summary>Pre-fill positions from z 0.70 to 8.0 at the spacing for speed v.</summary>
        public static List<double> PrefillPositions(double speed)
        {
            var list = new List<double>();
            double s = SpeedMath.Spacing(speed);
            for (double z = PrefillFrom; z <= PrefillTo + 1e-9; z += s) list.Add(z);
            return list;
        }

        /// <summary>
        /// Belt distance at which the next parcel should appear so that it lands exactly one spacing behind
        /// the last parcel (lastZ, measured at belt distance dNow). Spawn happens at SpawnZ - (D - next).
        /// </summary>
        public static double NextSpawnDistance(double lastZ, double spacing, double dNow)
        {
            return lastZ + spacing - SpawnZ + dNow;
        }

        /// <summary>Parcels (prefill lattice + spawns) that reach the grab zone within duration seconds.</summary>
        public static int ParcelsReachingGrabZone(double speed, double duration)
        {
            if (speed <= 0) return 0;
            double s = SpeedMath.Spacing(speed);
            double reach = GrabZoneMax + speed * duration;
            if (reach < PrefillFrom) return 0;
            return (int)Math.Floor((reach - PrefillFrom) / s + 1e-9) + 1;
        }
    }
}