using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // The "how to play" slides, opened by the web launcher's TUTORIAL button (MemoryFarmArenaRemote; H in the Editor).
    // 2026-12-03: they stand on the wall's own world-space canvas, like every other screen of the game, instead of a screen
    // overlay. A wooden sign hangs on two ropes over the dimmed menu, so it belongs to the farm instead of lying on top of it:
    // the rule cards' dark title pill on its top edge, the words on the left of a plain cream board, and on the right a
    // demonstration made of the game's own pieces (TutorialDemo). Pages turn by themselves every PageSeconds until the
    // launcher picks a page; the slides close when a session starts. Built when opened and destroyed on close.
    public sealed class TutorialSlides : MonoBehaviour
    {
        public const float PageSeconds = 8f;
        public const string ObjectName = "Panel == How To Play";
        private const float Fade = .35f;
        private static readonly Vector2 TrackSlice = new(20, 18), PillSlice = new(72, 70);
        private static readonly Color Ground = UiThemeKit.Rgb(0xF1E5CA);

        // The sign's place on the wall, and its wood in units of a 2160 px wall.
        private const float PanelLeft = .13f, PanelBottom = .07f, PanelRight = .87f, PanelTop = .86f;
        private const float SignRadius = 90f, RimWidth = 12f, WoodWidth = 50f, ShadowDrop = 26f, RopeWidth = 64f;
        private const float WallDesignHeight = 2160f;
        private static readonly Color Shade = new(0f, 0f, 0f, .4f), Shadow = new(0f, 0f, 0f, .35f);

        // It drops in from above by this much of the wall's height, dips a little too far and settles.
        private const float DropFrom = .3f, DropSeconds = .6f, DropDip = 1.4f;

        // The text column and the demonstration, as fractions of the sign.
        private const float TextLeft = .045f, TextRight = .355f, DemoLeft = .385f, DemoRight = .965f, DemoTop = .91f;

        // One page on the sign. While pages change, the old one fades out before the new one fades in.
        private sealed class PageView
        {
            public PageView(RectTransform rect, CanvasGroup group, TutorialDemo demo)
            {
                Rect = rect;
                Group = group;
                Demo = demo;
            }

            public RectTransform Rect { get; }
            public CanvasGroup Group { get; }
            public TutorialDemo Demo { get; }
        }

        private Func<bool> allowed;
        private CanvasGroup group;
        private RectTransform hanging;
        private RectTransform panel;
        private RectTransform pageLayer;
        private Image[] progress;
        private PageView current;
        private PageView previous;
        private float pageAge;
        private float previousAge;
        private float alpha;
        private float openAge;
        private bool closing;
        // Set once the launcher's BACK / NEXT picked a page: the timer stops turning pages and the last page stays up.
        private bool heldByLauncher;

        public static TutorialSlides Active { get; private set; }
        public int Page { get; private set; }

        // allowed: false once a game starts, which closes the slides.
        public static TutorialSlides Open(RectTransform wall, Func<bool> allowed)
        {
            if (Active != null) return Active;

            var holder = new GameObject(ObjectName, typeof(RectTransform)) { layer = wall.gameObject.layer };
            holder.transform.SetParent(wall, false);
            UiThemeKit.Stretch((RectTransform)holder.transform, 0f);
            var slides = holder.AddComponent<TutorialSlides>();
            slides.allowed = allowed;
            slides.Build();
            slides.Show(0);
            Active = slides;
            return slides;
        }

        // TH/EN pressed while the slides run: same page, new language.
        private void OnEnable() => TutorialLanguage.Changed += Relabel;
        private void OnDisable() => TutorialLanguage.Changed -= Relabel;

        // Raised once, as the sign starts to leave.
        public event Action Closing;

        public void Close()
        {
            if (closing) return;
            closing = true;
            Closing?.Invoke();
        }

        // The launcher's BACK / NEXT: pageNumber starts at 1; out-of-range numbers are clamped.
        public void GoToPage(int pageNumber)
        {
            if (closing) return;
            heldByLauncher = true;
            Show(Mathf.Clamp(pageNumber - 1, 0, TutorialShowcase.PageCount - 1));
        }

        private void Update()
        {
            if (!closing && allowed != null && !allowed()) Close();
            alpha = Mathf.MoveTowards(alpha, closing ? 0f : 1f, Time.unscaledDeltaTime / Fade);
            pageAge += Time.unscaledDeltaTime;
            openAge += Time.unscaledDeltaTime;
            Pose();
            if (closing)
            {
                if (alpha <= 0f) Destroy(gameObject);
                return;
            }
            if (heldByLauncher || pageAge < PageSeconds) return;
            if (Page + 1 < TutorialShowcase.PageCount) Show(Page + 1);
            else Close();
        }

        private void OnDestroy()
        {
            Remove(ref previous);
            Remove(ref current);
            if (Active == this) Active = null;
        }

        // Draws the slides as they are at this page age.
        private void Pose()
        {
            group.alpha = alpha;
            hanging.anchoredPosition = new Vector2(0f, (closing ? 1f - alpha : DropLeft(openAge)) * DropFrom * hanging.rect.height);
            float pageAlpha = previous != null ? Mathf.Clamp01(pageAge / Fade * 2f - 1f) : 1f;
            current.Group.alpha = pageAlpha;
            current.Demo.Pose(pageAge, alpha * pageAlpha);
            if (previous != null) PosePrevious();
            for (int i = 0; i < progress.Length; i++)
                progress[i].fillAmount = i < Page ? 1f : i > Page ? 0f : heldByLauncher ? 1f : Mathf.Clamp01(pageAge / PageSeconds);
        }

        // How far the sign still is from its place: 1 at first, below 0 while it dips, 0 at rest.
        private static float DropLeft(float age)
        {
            float t = Mathf.Clamp01(age / DropSeconds) - 1f;
            return -(t * t * ((DropDip + 1f) * t + DropDip));
        }

        private void PosePrevious()
        {
            float left = 1f - Mathf.Clamp01(pageAge / Fade * 2f);
            previous.Group.alpha = left;
            previous.Demo.Pose(previousAge, alpha * left);
            if (pageAge >= Fade) Remove(ref previous);
        }

        private void Show(int index)
        {
            Remove(ref previous);
            previous = current;
            previousAge = pageAge;
            Page = index;
            pageAge = 0f;
            current = BuildPage(TutorialShowcase.Page(index));
            Pose();
        }

        // The same page written again, without restarting its timer or its fade.
        private void Relabel()
        {
            if (current == null) return;
            Remove(ref previous);
            Remove(ref current);
            current = BuildPage(TutorialShowcase.Page(Page));
            Pose();
        }

        private static void Remove(ref PageView view)
        {
            if (view == null) return;
            view.Demo.Release();
            if (view.Rect != null) Destroy(view.Rect.gameObject);
            view = null;
        }

        // ------------------------------------------------------------------ layout
        private void Build()
        {
            var root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            UiThemeKit.Paint(root, Shade);
            hanging = UiThemeKit.Child(root, "Hanging sign");
            UiThemeKit.Stretch(hanging, 0f);
            BuildSign(root.rect.height / WallDesignHeight);

            pageLayer = UiThemeKit.Child(panel, "Pages");
            UiThemeKit.Stretch(pageLayer, 0f);
            BuildProgress(panel);
        }

        // Back to front: the ropes, the shadow, the wood with its dark rim, the cream board and the title pill.
        private void BuildSign(float unit)
        {
            float ropeHalf = RopeWidth * unit / hanging.rect.width / 2f;
            foreach (float x in new[] { PanelLeft + .12f, PanelRight - .12f })
            {
                // Longer than the gap above the sign, so its top stays out of sight while the sign dips.
                var rope = UiThemeKit.Child(hanging, "Rope " + x);
                UiThemeKit.Place(rope, x - ropeHalf, PanelTop - .02f, x + ropeHalf, 1.06f);
                UiThemeKit.Paint(rope, MemoryFarmTheme.WoodDark);
                var strand = UiThemeKit.Child(rope, "Strand");
                UiThemeKit.Stretch(strand, 0f);
                strand.offsetMin = new Vector2(RimWidth * unit, 0f);
                strand.offsetMax = new Vector2(-RimWidth * unit, 0f);
                UiThemeKit.Paint(strand, MemoryFarmTheme.StrawDeep);
            }

            var shadow = UiThemeKit.Child(hanging, "Shadow");
            UiThemeKit.Place(shadow, PanelLeft, PanelBottom, PanelRight, PanelTop);
            shadow.anchoredPosition = new Vector2(0f, -ShadowDrop * unit);
            UiThemeKit.Skin(shadow.gameObject.AddComponent<Image>(), UiThemeKit.Shape.Rounded, Shadow, SignRadius * unit);

            var wood = UiThemeKit.MakePlate(hanging, "Sign", MemoryFarmTheme.WoodDark, MemoryFarmTheme.Wood, SignRadius * unit, RimWidth * unit);
            panel = wood.rect;
            UiThemeKit.Place(panel, PanelLeft, PanelBottom, PanelRight, PanelTop);
            var board = UiThemeKit.MakePlate(panel, "Board", MemoryFarmTheme.WoodDark, Ground, (SignRadius - WoodWidth) * unit, RimWidth * .7f * unit);
            UiThemeKit.Stretch(board.rect, (RimWidth + WoodWidth) * unit);

            var pill = GameUiArt.Sliced(panel, "Title pill", "DarkPill", PillSlice, hanging.rect.height, .27f, .9f, .73f, 1.08f).rectTransform;
            GameUiArt.Picture(pill, "Scarecrow", "Scarecrow", -.09f, -.12f, .17f, 1.15f, true);
        }

        // One bar per page, filling in turn: which page this is, how many there are and how long it stays, in one piece.
        private void BuildProgress(RectTransform parent)
        {
            const float left = TextLeft, right = .2f, gap = .006f;
            float height = parent.rect.height;
            int count = TutorialShowcase.PageCount;
            float width = (right - left - gap * (count - 1)) / count;
            progress = new Image[count];
            for (int i = 0; i < count; i++)
            {
                float x = left + i * (width + gap);
                var track = GameUiArt.Sliced(parent, "Page bar " + (i + 1), "TimerFill", TrackSlice, height, x, .09f, x + width, .108f);
                track.color = UiThemeKit.Alpha(MemoryFarmTheme.Ink, .15f);
                var fill = UiThemeKit.Child(track.rectTransform, "Fill");
                UiThemeKit.Stretch(fill, 0f);
                progress[i] = fill.gameObject.AddComponent<Image>();
                progress[i].sprite = GameUiArt.SlicedSprite("TimerFill", TrackSlice);
                progress[i].type = Image.Type.Filled;
                progress[i].fillMethod = Image.FillMethod.Horizontal;
                progress[i].color = MemoryFarmTheme.BarnRed;
                progress[i].raycastTarget = false;
            }
        }

        private PageView BuildPage(TutorialPage page)
        {
            var holder = new GameObject("Page " + page.Demo, typeof(RectTransform)) { layer = gameObject.layer };
            holder.transform.SetParent(pageLayer, false);
            var rect = (RectTransform)holder.transform;
            UiThemeKit.Stretch(rect, 0f);
            var pageGroup = holder.AddComponent<CanvasGroup>();

            var demoArea = UiThemeKit.Child(rect, "Demo");
            UiThemeKit.Place(demoArea, DemoLeft, .03f, DemoRight, DemoTop);
            var demo = new TutorialDemo(page.Demo, demoArea);

            // On the sign's pill, past the scarecrow. The box is taller than the line: Thai has a tall line box.
            WriteLine(rect, "Title", page.Title, .35f, .86f, .71f, 1.12f, .1f, MemoryFarmTheme.Black, Color.white, TextAlignmentOptions.Center, false);
            // One text for both lines, so the smaller one follows the first however many rows that takes.
            string note = UiThemeKit.Paint(page.Note, MemoryFarmTheme.InkSoft);
            WriteLine(rect, "Body", $"{page.Line}\n<size=35%> </size>\n<size=72%>{note}</size>", TextLeft, .14f, TextRight, .88f, .1f, MemoryFarmTheme.Bold, MemoryFarmTheme.Ink, TextAlignmentOptions.Left, true);
            return new PageView(rect, pageGroup, demo);
        }

        // size is a fraction of the sign's height; words that do not fit shrink.
        private void WriteLine(RectTransform parent, string name, string words, float left, float bottom, float right, float top, float size,
            TMP_FontAsset font, Color color, TextAlignmentOptions alignment, bool wrap)
        {
            var text = UiThemeKit.Text(parent, name, font);
            UiThemeKit.PlaceText(text, parent, left, bottom, right, top, size * pageLayer.rect.height);
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.alignment = alignment;
            text.color = color;
            text.text = words;
        }
    }
}
