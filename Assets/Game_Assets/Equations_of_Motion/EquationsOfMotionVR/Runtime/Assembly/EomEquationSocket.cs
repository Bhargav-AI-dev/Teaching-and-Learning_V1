using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>An outlined slot that owns at most one block. Claims are atomic: the first claimant wins, later ones are refused.</summary>
    public sealed class EomEquationSocket : MonoBehaviour
    {
        public EomEquationRow row;
        public int index;
        public Renderer outline;
        public Color idleColor = new Color(0.85f, 0.88f, 0.95f);
        public Color hoverColor = new Color(0.25f, 0.85f, 0.95f);
        public EomSymbolBlock Occupant { get; private set; }
        public bool Hovered { get; private set; }
        public int ClaimCount { get; private set; }
        MaterialPropertyBlock mpb;

        public EomTokenId? Token { get { return Occupant != null ? (EomTokenId?)Occupant.token : null; } }

        public bool Available { get { return isActiveAndEnabled && Occupant == null && (row == null || !row.Locked); } }

        public bool TryClaim(EomSymbolBlock block)
        {
            if (block == null || !isActiveAndEnabled) return false;
            if (row != null && row.Locked) return false;
            if (Occupant != null) return Occupant == block;
            if (block.CurrentSocket != null && block.CurrentSocket != this) block.CurrentSocket.Release(block);
            Occupant = block;
            ClaimCount++;
            block.AttachTo(this);
            return true;
        }

        public void Release(EomSymbolBlock block)
        {
            if (block == null || Occupant != block) return;
            Occupant = null;
            block.DetachFrom(this);
        }

        /// <summary>Drops the occupant back to its tray (used by Reset Row and setup changes).</summary>
        public void Evict()
        {
            var b = Occupant;
            if (b == null) return;
            Release(b);
            b.ReturnHome();
        }

        public void SetHover(bool on)
        {
            if (Hovered == on) return;
            Hovered = on;
            if (outline == null) return;
            if (mpb == null) mpb = new MaterialPropertyBlock();
            outline.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", on ? hoverColor : idleColor);
            outline.SetPropertyBlock(mpb);
        }
    }
}