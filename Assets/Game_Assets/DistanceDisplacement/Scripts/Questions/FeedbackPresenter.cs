using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DistanceDisplacement
{
    /// <summary>
    /// Never just "Wrong": every answer is explained with the scene. Correct = green flash + chime;
    /// wrong = amber flash + soft buzz, then the relevant path, stones or arrow are highlighted for 3 s.
    /// Also plays footsteps and the marker chime.
    /// </summary>
    public sealed class FeedbackPresenter : MonoBehaviour
    {
        public Renderer flash;
        public AudioSource source;
        public AudioClip correctClip, wrongClip, chimeClip, selectClip;
        public AudioClip footDirt, footStone, footWood;
        MaterialPropertyBlock block;
        Coroutine flashing;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        public static readonly Color Green = new Color(0.247f, 0.639f, 0.302f);
        public static readonly Color Amber = new Color(1f, 0.62f, 0.12f);

        void Awake() { if (flash != null) flash.enabled = false; }

        public void Correct() { Flash(Green); Play(correctClip, 0.9f); }
        public void Wrong() { Flash(Amber); Play(wrongClip, 0.6f); }
        public void Chime() { Play(chimeClip, 0.7f); }
        public void Select() { Play(selectClip, 0.6f); }

        public void Footstep(string surface)
        {
            var clip = surface == "stone" ? footStone : surface == "wood" ? footWood : footDirt;
            if (source != null && clip != null) source.PlayOneShot(clip, Random.Range(0.35f, 0.5f));
        }

        void Play(AudioClip clip, float volume) { if (source != null && clip != null) source.PlayOneShot(clip, volume); }

        public void Flash(Color c)
        {
            if (flash == null || !isActiveAndEnabled) return;
            if (flashing != null) StopCoroutine(flashing);
            flashing = StartCoroutine(FlashRoutine(c));
        }

        IEnumerator FlashRoutine(Color c)
        {
            if (block == null) block = new MaterialPropertyBlock();
            flash.enabled = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
            {
                flash.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(c.r, c.g, c.b, 0.35f * (1f - t)));
                flash.SetPropertyBlock(block);
                yield return null;
            }
            flash.enabled = false;
        }

        /// <summary>Makes a path glow a colour for a few seconds, then restores 'after'.</summary>
        public void HighlightPath(DDPath path, Color c, float seconds, Color after)
        {
            if (path != null && isActiveAndEnabled) StartCoroutine(PathRoutine(path, c, seconds, after));
        }

        IEnumerator PathRoutine(DDPath path, Color c, float seconds, Color after)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                float k = 0.55f + 0.35f * Mathf.Sin(Time.time * 6f);
                path.SetGlow(new Color(c.r, c.g, c.b, k));
                yield return null;
            }
            path.SetGlow(after);
        }

        public void HighlightMarkers(IEnumerable<DistanceMarker> markers, float seconds)
        {
            foreach (var m in markers) if (m != null && m.gameObject.activeInHierarchy) m.Flash(seconds);
        }

        public void HighlightArrow(DisplacementArrow arrow, float seconds)
        {
            if (arrow != null && isActiveAndEnabled) StartCoroutine(ArrowRoutine(arrow, seconds));
        }

        IEnumerator ArrowRoutine(DisplacementArrow arrow, float seconds)
        {
            bool before = arrow.strongGlow;
            arrow.strongGlow = true;
            yield return new WaitForSeconds(seconds);
            arrow.strongGlow = before;
        }
    }
}
