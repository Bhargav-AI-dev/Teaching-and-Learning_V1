using System;
using UnityEngine;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Learner comfort and accessibility options, persisted per device.</summary>
    public sealed class EomComfortSettings : MonoBehaviour
    {
        const string Key = "TeachingAndLearning.EquationsOfMotion.Comfort.v1";

        [Serializable]
        sealed class Data
        {
            public bool snapAssist = true, aimAssist = true, haptics = true, captions = true, toggleGrab, leftHanded, seated, reducedEffects;
            public float volume = 0.8f;
            public float boardHeightOffset;
        }

        public bool snapAssist = true;
        public bool aimAssist = true;
        public bool haptics = true;
        public bool captions = true;
        public bool toggleGrab;
        public bool leftHanded;
        public bool seated;
        public bool reducedEffects;
        [Range(0f, 1f)] public float volume = 0.8f;
        public float boardHeightOffset;
        public bool persist = true;

        public event Action Changed;

        void Awake() { Load(); }

        public void Load()
        {
            if (!persist) return;
            try
            {
                var json = PlayerPrefs.GetString(Key, string.Empty);
                if (string.IsNullOrEmpty(json)) return;
                var d = JsonUtility.FromJson<Data>(json);
                snapAssist = d.snapAssist; aimAssist = d.aimAssist; haptics = d.haptics; captions = d.captions; toggleGrab = d.toggleGrab;
                leftHanded = d.leftHanded; seated = d.seated; reducedEffects = d.reducedEffects; volume = d.volume; boardHeightOffset = d.boardHeightOffset;
            }
            catch (Exception e) { Debug.LogWarning("[Eom] comfort settings unreadable: " + e.Message); }
        }

        public void Save()
        {
            if (persist)
            {
                var d = new Data { snapAssist = snapAssist, aimAssist = aimAssist, haptics = haptics, captions = captions, toggleGrab = toggleGrab, leftHanded = leftHanded, seated = seated, reducedEffects = reducedEffects, volume = volume, boardHeightOffset = boardHeightOffset };
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
                PlayerPrefs.Save();
            }
            if (Changed != null) Changed();
        }

        public void Toggle(string option)
        {
            switch (option)
            {
                case "snap": snapAssist = !snapAssist; break;
                case "aim": aimAssist = !aimAssist; break;
                case "haptics": haptics = !haptics; break;
                case "captions": captions = !captions; break;
                case "toggleGrab": toggleGrab = !toggleGrab; break;
                case "leftHanded": leftHanded = !leftHanded; break;
                case "seated": seated = !seated; break;
                case "effects": reducedEffects = !reducedEffects; break;
                case "volume": volume = volume > 0.5f ? 0.3f : (volume > 0.01f ? 0f : 0.8f); break;
                case "boardUp": boardHeightOffset = Mathf.Clamp(boardHeightOffset + 0.05f, -0.3f, 0.3f); break;
                case "boardDown": boardHeightOffset = Mathf.Clamp(boardHeightOffset - 0.05f, -0.3f, 0.3f); break;
            }
            Save();
        }

        public string Describe(string option)
        {
            switch (option)
            {
                case "snap": return "SNAP ASSIST: " + (snapAssist ? "ON" : "OFF");
                case "aim": return "AIM ASSIST: " + (aimAssist ? "ON" : "OFF");
                case "haptics": return "HAPTICS: " + (haptics ? "ON" : "OFF");
                case "captions": return "CAPTIONS: " + (captions ? "ON" : "OFF");
                case "toggleGrab": return "TOGGLE GRAB: " + (toggleGrab ? "ON" : "OFF");
                case "leftHanded": return "BLASTER HAND: " + (leftHanded ? "LEFT" : "RIGHT");
                case "seated": return "SEATED: " + (seated ? "ON" : "OFF");
                case "effects": return "REDUCED EFFECTS: " + (reducedEffects ? "ON" : "OFF");
                case "volume": return "VOLUME: " + Mathf.RoundToInt(volume * 100f) + "%";
                case "boardUp": return "BOARD UP";
                case "boardDown": return "BOARD DOWN";
                default: return option;
            }
        }
    }
}