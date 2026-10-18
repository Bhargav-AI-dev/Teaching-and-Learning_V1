// LevelHeader: the coloured "LEVEL N >>>" tab and the navy instruction card under it (icon, bold title, body text).
// Also shows the tutorial checklist and the 3-2-1 countdown.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpeedParcelSort
{
    public enum HeaderIcon { None, Magnifier, BlueCube, FourCubes, Checklist }

    public class LevelHeader : MonoBehaviour
    {
        public Image tabFill, tabDark, cardOutline, chevrons;
        public TMP_Text levelText, cardTitle, cardBody;
        public Image magnifier;
        public Image[] cubes = new Image[4];
        public GameObject card;

        public void Show(string tab, Color theme, Color dark, string title, string body, HeaderIcon icon)
        {
            if (levelText) levelText.text = tab;
            if (tabFill) tabFill.color = theme;
            if (tabDark) tabDark.color = dark;
            if (cardOutline) cardOutline.color = theme;
            if (chevrons) chevrons.color = Color.Lerp(theme, Color.white, 0.25f);
            SetCard(title, body);
            if (magnifier) magnifier.gameObject.SetActive(icon == HeaderIcon.Magnifier);
            for (int i = 0; i < cubes.Length; i++)
                if (cubes[i]) cubes[i].gameObject.SetActive(icon == HeaderIcon.FourCubes || (icon == HeaderIcon.BlueCube && i == 0));
            LayoutTitle(icon);
        }

        public void SetCard(string title, string body)
        {
            if (cardTitle) cardTitle.text = title;
            if (cardBody) cardBody.text = body;
        }

        void LayoutTitle(HeaderIcon icon)
        {
            if (!cardTitle) return;
            var rt = cardTitle.rectTransform;
            float shift = icon == HeaderIcon.FourCubes ? 150f : (icon == HeaderIcon.None || icon == HeaderIcon.Checklist ? 0f : 60f);
            rt.anchoredPosition = new Vector2(shift, rt.anchoredPosition.y);
        }
    }
}