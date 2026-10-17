using System;
using System.Collections;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Level areas and transitions: fade to black for 0.4 s, place the rig at the next start while the
    /// screen is dark, fade back in. Also toggles each level's gameplay props.
    /// </summary>
    public sealed class DDLevelManager : MonoBehaviour
    {
        public DDXRRigSetup rig;
        public Transform head;
        public DDScreenFade fade;
        public DDLazyFollow panels;
        public GameObject[] levelProps = new GameObject[3];
        public float fadeSeconds = 0.4f;
        public bool Busy { get; private set; }

        public IEnumerator FadeAndPlace(Vector3 feet, float yaw, Action whileDark = null)
        {
            Busy = true;
            if (fade != null) yield return fade.FadeTo(1f, fadeSeconds);
            rig.PlaceAt(feet, yaw);
            whileDark?.Invoke();
            yield return null;
            if (panels != null) panels.Snap();
            if (fade != null) yield return fade.FadeTo(0f, fadeSeconds);
            Busy = false;
        }

        public void ShowLevelProps(int level)
        {
            for (int i = 0; i < levelProps.Length; i++) if (levelProps[i] != null) levelProps[i].SetActive(i == level);
        }
    }
}
