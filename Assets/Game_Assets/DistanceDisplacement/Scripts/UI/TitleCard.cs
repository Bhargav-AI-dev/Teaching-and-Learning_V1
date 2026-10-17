using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>Upper-left navy card: map-pin icon, bold title and a two-line description.</summary>
    public sealed class TitleCard : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text subtitle;
        public void Set(string heading, string description)
        {
            if (title != null) title.text = heading;
            if (subtitle != null) subtitle.text = description;
        }
    }
}
