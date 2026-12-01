using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-01 "เอาตัว UI logo ไปใส่หน้าแรกหน้า start": the MEMORY FARM logo in the middle of the wall's start page, with
    // the cream tagline bar under it (WATCH : REMEMBER : STAND), as in the mock-up. The logo breathes: it grows and shrinks a
    // little, slowly, for as long as the menu shows. The art is ART/Resources/MemoryFarm/WallUi/MenuLogo and MenuTagline.
    // Built at runtime on the wall's menu panel, so it shows and hides with the menu.
    public sealed class MenuLogo : MonoBehaviour
    {
        const string LogoArt = "MemoryFarm/WallUi/MenuLogo";

        // How much the logo grows past its size at the top of a breath, and how long one breath (grow and back) takes.
        const float BreathAmount = .035f;
        const float BreathSeconds = 2.4f;

        // When the game starts (PlayExit), as if the camera pushes forward past them before it zooms to the barn door: the
        // tagline bar drops a little and fades first, then the logo grows, floats up and fades (2026-12-01, replacing a swell
        // and shrink that looked out of place). Times in seconds; moves are fractions of the menu's height.
        const float TaglineExitFrom = 0f, TaglineExitTo = .4f, LogoExitFrom = 0f, LogoExitTo = .5f;
        const float LogoExitScale = 1.25f, LogoExitRise = .07f, TaglineExitScale = 1.08f, TaglineExitDrop = .04f;

        // The logo's band on the menu, bottom to top, as fractions of the menu's height.
        const float LogoBottom = .17f, LogoTop = .9f;

        RectTransform logo, tagline;
        float age;
        bool exiting;

        // Adds the logo and tagline to the menu panel once; null when the panel or the art is missing.
        public static MenuLogo Attach(RectTransform menuPanel, TMP_FontAsset font)
        {
            if (menuPanel == null) return null;
            if (menuPanel.TryGetComponent(out MenuLogo existing)) return existing;

            var logoArt = Resources.Load<Texture2D>(LogoArt);
            if (logoArt == null)
            {
                Debug.LogWarning($"[MemoryFarm] No menu logo at Resources/{LogoArt}.", menuPanel);
                return null;
            }

            var menuLogo = menuPanel.gameObject.AddComponent<MenuLogo>();
            // 2026-12-01 "เอาออก แล้วก็ขยาย logo ขึ้นอีกหน่อย": no tagline bar any more, and the logo is bigger (was .27-.84).
            menuLogo.logo = Picture(menuPanel, "Menu Logo", logoArt, LogoBottom, LogoTop);
            return menuLogo;
        }

        // A picture centred across the panel, filling it from bottom to top (fractions of its height), at the art's own shape.
        static RectTransform Picture(RectTransform parent, string name, Texture2D art, float bottom, float top)
        {
            var box = UiThemeKit.Child(parent, name + " Box");
            UiThemeKit.Place(box, 0f, bottom, 1f, top);
            box.SetAsLastSibling();

            var rect = UiThemeKit.Child(box, name);
            rect.pivot = new Vector2(.5f, .5f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = false;
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = art.width / (float)Mathf.Max(1, art.height);
            rect.anchorMin = new Vector2(.5f, 0f);
            rect.anchorMax = new Vector2(.5f, 1f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        // Back at the menu: the logo is whole again and breathes.
        void OnEnable()
        {
            age = 0f;
            exiting = false;
            SetPiece(logo, 1f, 0f, 1f);
            SetPiece(tagline, 1f, 0f, 1f);
        }

        // 2026-12-01 "ให้ logo ขยายแล้วหด ค่อยเลื่อนกล้อง": the logo and its bar leave the start page; done runs after.
        public void PlayExit(Action done)
        {
            if (logo == null || !isActiveAndEnabled) { done?.Invoke(); return; }
            exiting = true;
            StartCoroutine(Exit(done));
        }

        IEnumerator Exit(Action done)
        {
            float height = Mathf.Max(1f, ((RectTransform)transform).rect.height);
            for (float t = 0f; t <= LogoExitTo; t += Time.unscaledDeltaTime)
            {
                float bar = Ease(t, TaglineExitFrom, TaglineExitTo), mark = Ease(t, LogoExitFrom, LogoExitTo);
                SetPiece(tagline, Mathf.Lerp(1f, TaglineExitScale, bar), -TaglineExitDrop * height * bar, 1f - bar);
                SetPiece(logo, Mathf.Lerp(1f, LogoExitScale, mark), LogoExitRise * height * mark, 1f - mark);
                yield return null;
            }
            SetPiece(tagline, TaglineExitScale, -TaglineExitDrop * height, 0f);
            SetPiece(logo, LogoExitScale, LogoExitRise * height, 0f);
            done?.Invoke();
        }

        // 0 before from, 1 after to, accelerating in between (it gathers speed like the camera does).
        static float Ease(float t, float from, float to)
        {
            float k = Mathf.Clamp01((t - from) / Mathf.Max(.01f, to - from));
            return k * k;
        }

        // A piece's look while it leaves: its scale, how far it has moved up (negative = down) and how much of it shows.
        static void SetPiece(RectTransform piece, float scale, float rise, float alpha)
        {
            if (piece == null) return;
            piece.localScale = Vector3.one * scale;
            piece.anchoredPosition = new Vector2(0f, rise);
            if (piece.TryGetComponent(out RawImage image)) image.color = new Color(1f, 1f, 1f, alpha);
            foreach (var text in piece.GetComponentsInChildren<TMP_Text>(true)) text.alpha = alpha;
        }

        void Update()
        {
            if (logo == null || exiting) return;
            age += Time.unscaledDeltaTime;
            float breath = .5f - .5f * Mathf.Cos(age / BreathSeconds * Mathf.PI * 2f);
            logo.localScale = Vector3.one * (1f + BreathAmount * breath);
        }
    }
}
