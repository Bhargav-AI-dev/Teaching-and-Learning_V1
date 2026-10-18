using TMPro;
using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Far HOW TO PLAY board (left of the view at launch, right at landing) with level-coloured frame and the mission targets.</summary>
    public sealed class ArInstructionBoardPresenter : MonoBehaviour
    {
        public Transform boardRoot;
        public TMP_Text heading;
        public TMP_Text[] steps = new TMP_Text[3];
        public TMP_Text targetLine;
        public TMP_Text modeBanner;
        public Renderer[] frameRenderers = new Renderer[0];
        public Material launchFrame;
        public Material landingFrame;
        /// <summary>Local poses (relative to the station) for the launch (left) and landing (right) arrangements.</summary>
        public Vector3 leftPosition = new Vector3(-17f, 6f, 40f);
        public Vector3 rightPosition = new Vector3(17f, 6f, 40f);
        public Transform graphBoard;
        public Vector3 graphLeft = new Vector3(-17f, -3.2f, 40f);
        public Vector3 graphRight = new Vector3(17f, -3.2f, 40f);

        public bool OnRight { get; private set; }

        public void Apply(ArRocketMissionDefinition def, ArRocketMissionVariant v)
        {
            bool landing = v.kind == ArMissionKind.Landing;
            OnRight = landing;
            if (heading != null) heading.text = landing ? "HOW TO PLAY (LANDING)" : "HOW TO PLAY (LAUNCH)";
            for (int i = 0; i < steps.Length; i++)
                if (steps[i] != null) steps[i].text = i < def.howToSteps.Length ? def.howToSteps[i] : string.Empty;
            if (targetLine != null) targetLine.text = v.announcement;
            if (modeBanner != null) modeBanner.text = def.axisStatement;
            var m = landing ? landingFrame : launchFrame;
            if (m != null) foreach (var r in frameRenderers) if (r != null) r.sharedMaterial = m;
            Place();
        }

        public void Place()
        {
            if (boardRoot != null) boardRoot.localPosition = OnRight ? rightPosition : leftPosition;
            if (graphBoard != null) graphBoard.localPosition = OnRight ? graphRight : graphLeft;
            var b1 = boardRoot != null ? boardRoot.GetComponent<ArWorldSpaceBillboard>() : null;
            if (b1 != null) b1.Face();
            var b2 = graphBoard != null ? graphBoard.GetComponent<ArWorldSpaceBillboard>() : null;
            if (b2 != null) b2.Face();
        }
    }
}
