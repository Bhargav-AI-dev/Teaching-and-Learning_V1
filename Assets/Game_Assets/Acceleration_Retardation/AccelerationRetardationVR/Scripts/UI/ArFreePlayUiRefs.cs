using UnityEngine;

namespace TeachingAndLearning.AccelerationRetardation
{
    /// <summary>Holds the three free-play popups (mission card, rescue / alert panel, result message).</summary>
    public sealed class ArFreePlayUiRefs : MonoBehaviour
    {
        public ArMissionCardPresenter card;
        public ArRescuePresenter rescue;
        public ArMessagePresenter message;
    }
}