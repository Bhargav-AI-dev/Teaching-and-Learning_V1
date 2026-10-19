using System.Collections.Generic;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Validates scene wiring before the flow starts; a missing dependency is reported once and the flow stays off.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class EomBootstrap : MonoBehaviour
    {
        public EomGameFlowController flow;
        public List<string> Problems { get; private set; } = new List<string>();

        public static List<string> Check(EomGameFlowController f)
        {
            var p = new List<string>();
            if (f == null) { p.Add("flow controller"); return p; }
            if (f.config == null) p.Add("config");
            if (f.repository == null) p.Add("progress repository");
            if (f.selector == null) p.Add("variant selector");
            if (f.retry == null) p.Add("retry controller");
            if (f.router == null) p.Add("input router");
            if (f.stations == null) p.Add("player station controller");
            if (f.assembly == null) p.Add("assembly controller");
            if (f.escape == null) p.Add("escape controller");
            if (f.gallery == null) p.Add("gallery controller");
            if (f.assessment == null) p.Add("final assessment controller");
            if (f.instructions == null) p.Add("instruction presenter");
            if (f.levelResult == null) p.Add("level result presenter");
            if (f.assembly != null && (f.assembly.rows.Length != 3 || f.assembly.blocks.Length != EomTokenInventory.TotalBlocks)) p.Add("assembly needs 3 rows and 21 blocks");
            if (f.assembly != null)
            {
                var tokens = new List<EomTokenId>();
                foreach (var b in f.assembly.blocks) if (b != null) tokens.Add(b.token);
                if (!EomTokenInventory.Matches(tokens)) p.Add("block inventory does not match the 21-token requirement");
            }
            if (f.escape != null && f.escape.cards.Length != 3) p.Add("escape needs 3 cards");
            if (f.gallery != null && f.gallery.targets.Length != 3) p.Add("gallery needs 3 targets");
            return p;
        }

        void Awake()
        {
            Problems = Check(flow);
            if (Problems.Count > 0)
            {
                Debug.LogError("[Eom] scene wiring incomplete: " + string.Join(", ", Problems.ToArray()));
                if (flow != null) flow.enabled = false;
            }
            else if (flow != null && flow.config != null) flow.config.EnsureContent();
        }
    }
}