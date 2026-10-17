using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// The top-down "map board" at the cabin: an orthographic snapshot of the three paths (with the walked
    /// trail) and their lengths A 20 m, B 15 m, C 25 m.
    /// </summary>
    public sealed class MapBoard : MonoBehaviour
    {
        public Camera mapCamera;
        public Renderer screen;
        public TMP_Text[] lengthLabels = new TMP_Text[3];
        public TMP_Text heading;
        RenderTexture texture;
        MaterialPropertyBlock block;
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            texture = new RenderTexture(768, 768, 24) { name = "DD map board" };
            if (mapCamera != null) mapCamera.enabled = false;
            if (screen != null)
            {
                block = new MaterialPropertyBlock();
                screen.GetPropertyBlock(block);
                block.SetTexture(BaseMapId, texture);
                block.SetColor(BaseColorId, Color.white);
                screen.SetPropertyBlock(block);
            }
        }

        void OnDestroy() { if (texture != null) texture.Release(); }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            if (on) Refresh();
        }

        public void Refresh()
        {
            if (mapCamera == null) return;
            if (texture == null) Awake();
            mapCamera.targetTexture = texture;
            mapCamera.Render();
            mapCamera.targetTexture = null;
        }

        public void SetLengths(DDPath[] paths)
        {
            for (int i = 0; i < 3 && i < paths.Length; i++)
                if (lengthLabels[i] != null && paths[i] != null) lengthLabels[i].text = paths[i].letter + "  " + Mathf.RoundToInt(paths[i].Length) + " m";
        }
    }
}

