// ParcelPool: 48 pre-built parcels. One shared material set per colour (no per-instance material copies).
using System.Collections.Generic;
using UnityEngine;

namespace SpeedParcelSort
{
    [System.Serializable]
    public class ColorMaterials
    {
        public Material[] materials;
    }

    public class ParcelPool : MonoBehaviour
    {
        public Parcel prefab;
        public int size = 48;
        public ColorMaterials[] colorSets = new ColorMaterials[4];

        readonly List<Parcel> free = new List<Parcel>(64);
        readonly List<Parcel> all = new List<Parcel>(64);

        public IReadOnlyList<Parcel> All { get { return all; } }
        public int ActiveCount { get { return all.Count - free.Count; } }

        void Awake() { Prewarm(); }

        public void Prewarm()
        {
            if (all.Count > 0 || prefab == null) return;
            for (int i = 0; i < size; i++) Create();
        }

        Parcel Create()
        {
            var p = Instantiate(prefab, transform);
            p.name = "Parcel_" + all.Count.ToString("00");
            p.pool = this;
            p.gameObject.SetActive(false);
            all.Add(p);
            free.Add(p);
            return p;
        }

        public Parcel Get(ParcelColor c)
        {
            Prewarm();
            if (free.Count == 0) Create();
            var p = free[free.Count - 1];
            free.RemoveAt(free.Count - 1);
            p.ResetForSpawn();
            ApplyColor(p, c);
            p.transform.SetParent(transform, false);
            p.gameObject.SetActive(true);
            return p;
        }

        public void ApplyColor(Parcel p, ParcelColor c)
        {
            p.color = c;
            var set = colorSets != null && (int)c < colorSets.Length ? colorSets[(int)c] : null;
            if (set != null && set.materials != null && p.body) p.body.sharedMaterials = set.materials;
        }

        public void Return(Parcel p)
        {
            if (p == null || free.Contains(p)) return;
            if (p.belt != null) p.belt.Detach(p);
            p.state = ParcelState.Pooled;
            p.rb.isKinematic = true;
            p.gameObject.SetActive(false);
            free.Add(p);
        }

        public void ReturnAll()
        {
            for (int i = 0; i < all.Count; i++) if (all[i].gameObject.activeSelf) Return(all[i]);
        }
    }
}