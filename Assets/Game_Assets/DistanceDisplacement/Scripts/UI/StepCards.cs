using TMPro;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Right-hand column of three navy cards with blue numbered circles: 1 look (live mini view), 2 predict
    /// (answer rows), 3 find out (mini view of the result + banner + action buttons).
    /// </summary>
    public sealed class StepCards : MonoBehaviour
    {
        public TMP_Text[] titles = new TMP_Text[3];
        public Renderer[] badges = new Renderer[3];
        public LineRenderer[] frames = new LineRenderer[3];
        public Renderer miniView1;
        public Renderer miniView3;
        public Camera miniCamera;
        public GameObject banner;
        public TMP_Text bannerText;
        public TMP_Text info;
        public AnswerButton[] actions = new AnswerButton[3];
        public int ActiveStep { get; private set; } = -1;
        RenderTexture view1, view3;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly Color Blue = new Color(0.184f, 0.435f, 0.878f);
        static readonly Color Dim = new Color(0.22f, 0.29f, 0.45f);

        void Awake()
        {
            view1 = new RenderTexture(512, 360, 24) { name = "DD mini view 1" };
            view3 = new RenderTexture(512, 300, 24) { name = "DD mini view 3" };
            Bind(miniView1, view1);
            Bind(miniView3, view3);
            if (miniCamera != null) miniCamera.enabled = false;
        }

        void OnDestroy()
        {
            if (view1 != null) view1.Release();
            if (view3 != null) view3.Release();
        }

        void Bind(Renderer r, Texture t)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetTexture(BaseMapId, t);
            block.SetColor(BaseColorId, Color.white);
            r.SetPropertyBlock(block);
        }

        public void SetTitles(string[] values)
        {
            for (int i = 0; i < 3 && i < values.Length; i++) if (titles[i] != null) titles[i].text = values[i];
        }

        public void SetActive(int step)
        {
            ActiveStep = step;
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < 3; i++)
            {
                if (badges[i] != null)
                {
                    badges[i].GetPropertyBlock(block);
                    block.SetColor(BaseColorId, i == step ? Blue : Dim);
                    badges[i].SetPropertyBlock(block);
                }
                if (frames[i] != null)
                {
                    frames[i].startColor = frames[i].endColor = i == step ? new Color(0.36f, 0.62f, 1f) : new Color(0.16f, 0.23f, 0.38f);
                    frames[i].widthMultiplier = i == step ? 0.007f : 0.003f;
                }
                if (titles[i] != null) titles[i].color = i == step ? Color.white : new Color(0.72f, 0.78f, 0.9f);
            }
        }

        /// <summary>Renders the mini camera once from 'from' toward 'lookAt' into card 1 or card 3.</summary>
        public void RenderMini(int card, Vector3 from, Vector3 lookAt, float fov = 50f)
        {
            if (miniCamera == null) return;
            if (view1 == null) Awake();
            miniCamera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from, Vector3.up));
            miniCamera.fieldOfView = fov;
            miniCamera.targetTexture = card == 1 ? view1 : view3;
            miniCamera.Render();
            miniCamera.targetTexture = null;
        }

        public void ShowMini3(bool on) { if (miniView3 != null) miniView3.gameObject.SetActive(on); }

        public void ShowBanner(string text)
        {
            if (banner != null) banner.SetActive(true);
            if (bannerText != null) bannerText.text = text;
        }

        public void HideBanner() { if (banner != null) banner.SetActive(false); }

        public void SetInfo(string text) { if (info != null) info.text = text; }

        /// <summary>Shows up to three action buttons in card 3 as (label, command) pairs.</summary>
        public void ShowActions(params (string label, string command)[] list)
        {
            for (int i = 0; i < actions.Length; i++)
            {
                if (actions[i] == null) continue;
                bool used = i < list.Length;
                actions[i].gameObject.SetActive(used);
                if (!used) continue;
                actions[i].command = list[i].command;
                actions[i].index = i;
                actions[i].SetText(list[i].label);
                actions[i].SetLook(AnswerButton.Look.Normal);
                actions[i].SetInteractable(true);
            }
        }

        public void HideActions() { foreach (var a in actions) if (a != null) a.gameObject.SetActive(false); }

        public AnswerButton FirstAction()
        {
            foreach (var a in actions) if (a != null && a.gameObject.activeInHierarchy && a.interactable) return a;
            return null;
        }
    }
}

