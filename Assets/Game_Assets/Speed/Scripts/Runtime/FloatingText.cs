// FloatingText: a pooled world-space label ("+10", "+15 SPEED BONUS", "Wrong Color!") that rises, faces the camera and fades.
using TMPro;
using UnityEngine;

namespace SpeedParcelSort
{
    public class FloatingText : MonoBehaviour
    {
        public TMP_Text label;
        public float life = 1.2f;
        public float rise = 0.45f;
        float t;
        Vector3 start;
        Color baseColor;

        public void Show(string text, Vector3 position, Color color)
        {
            gameObject.SetActive(true);
            label.text = text;
            baseColor = color;
            label.color = color;
            start = position;
            transform.position = position;
            t = 0f;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / life;
            if (k >= 1f) { gameObject.SetActive(false); return; }
            transform.position = start + Vector3.up * (rise * (1f - (1f - k) * (1f - k)));
            var cam = GameManager.Instance ? GameManager.Instance.ActiveCamera : Camera.main;
            if (cam) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
            var c = baseColor; c.a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
            label.color = c;
            transform.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.6f, 1f, k / 0.15f) : 1f);
        }
    }
}