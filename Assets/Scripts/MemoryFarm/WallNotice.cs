using TMPro;
using UnityEngine;

namespace Deepspace
{
    // A notice in the middle of the wall (2026-12-03, from the Time's Up mock-up): a burst and a picture pop up in the middle
    // and the picture shakes, then they move left as the wooden sign slides out from behind them with the words. After the
    // reading time it all goes back the same way. The game steps it, so it waits while the game is paused.
    // TIME'S UP shows the alarm clock, WHO IS MISSING? the scarecrow.
    public sealed class WallNotice
    {
        // Everything below is in the mock-up's pixels: one is a wall unit on a wall this tall.
        private const float DesignHeight = 2160f;

        // The sign's size. The other pieces are placed from the sign's middle, y up.
        private static readonly Vector2 SignSize = new(1700f, 468f), ShadowSize = new(3930f, 1285f);
        private static readonly Vector2 IconPlace = new(-692f, 271f);
        private static readonly Vector2 BurstSize = new(1004f, 748f), BurstPlace = new(-668f, 279f);
        // The sign art has its shadow at the bottom, so the wood's middle is a little above the picture's.
        private static readonly Vector2 WordsSize = new(1190f, 400f), WordsPlace = new(117f, 14f);
        private const float WordsHeight = 235f;
        private static readonly Color WordsColour = UiThemeKit.Rgb(0x3A1C02);

        // The minigame card leaves first.
        private const float StartDelay = .2f;
        // Seconds for the entrance and the exit, and when each part starts and how long it takes within the entrance.
        private const float EnterSeconds = 1.1f, ExitSeconds = .6f;
        private const float BurstSeconds = .35f, IconStart = .1f, IconSeconds = .4f;
        private const float SignStart = .45f, SignSeconds = .45f, WordsStart = .65f, WordsSeconds = .3f;

        // The ringing: degrees at the start, swings per second, and how long it takes to calm down.
        private const float RingDegrees = 14f, RingSwings = 9f, RingSeconds = 1.5f;
        // The burst turns in as it appears, then keeps beating softly.
        private const float BurstTurn = 35f, BeatAmount = .035f, BeatsPerSecond = 2f;

        private readonly RectTransform root;
        private readonly RectTransform pieces;
        private readonly RectTransform burst;
        private readonly RectTransform sign;
        private readonly RectTransform icon;
        private readonly TMP_Text words;
        private readonly CanvasGroup shadowGroup;
        private readonly CanvasGroup wordsGroup;
        private readonly float unit;
        private float age;
        private float readingSeconds;

        public static WallNotice TimeUp(RectTransform wall, float wallHeight) =>
            new(wall, wallHeight, "Time up", "TimeUpClock", new Vector2(484f, 524f), .51f, 1f);

        // Lower, so its burst stays clear of the set banner and the score cards, which show during the walk.
        public static WallNotice WhoIsMissing(RectTransform wall, float wallHeight) =>
            new(wall, wallHeight, "Who is missing", "Scarecrow", new Vector2(690f, 466f), .39f, 1.3f);

        // The picture's size is in the mock-up's pixels, height is the sign's middle as a share of the wall's, and scale
        // enlarges the whole notice.
        private WallNotice(RectTransform wall, float wallHeight, string name, string art, Vector2 artSize, float height, float scale)
        {
            unit = wallHeight / DesignHeight * scale;
            root = Piece(wall, name, new Vector2(.5f, height), Vector2.zero, SignSize);
            shadowGroup = Picture(root, "TimeUpShadow", Vector2.zero, ShadowSize).gameObject.AddComponent<CanvasGroup>();

            pieces = Piece(root, "Pieces", Vector2.one * .5f, Vector2.zero, SignSize);
            burst = Picture(pieces, "TimeUpBurst", BurstPlace, BurstSize);
            sign = Picture(pieces, "TimeUpSign", Vector2.zero, SignSize);
            icon = Picture(pieces, art, IconPlace, artSize);

            words = UiThemeKit.Text(pieces, "Words", MemoryFarmTheme.Black);
            UiThemeKit.PlaceText(words, pieces, .5f, .5f, .5f, .5f, WordsHeight * unit);
            words.rectTransform.sizeDelta = WordsSize * unit;
            words.rectTransform.anchoredPosition = WordsPlace * unit;
            MemoryFarmTheme.StyleText(words, true, WordsColour, 0, default, 0);
            wordsGroup = words.gameObject.AddComponent<CanvasGroup>();
            Hide();
        }

        // True once the exit has played, or when it was never opened.
        public bool Finished => !root.gameObject.activeSelf;

        public void Write(string text)
        {
            words.text = text;
            words.ForceMeshUpdate(true);
            words.rectTransform.anchoredPosition = new Vector2(WordsPlace.x * unit, WordsPlace.y * unit - LettersMiddle());
        }

        // Plays the entrance, then stays open for the reading time before going away.
        public void Open(float seconds)
        {
            age = -StartDelay;
            readingSeconds = seconds;
            root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            Pose();
        }

        public void Step(float dt)
        {
            if (Finished) return;
            age += dt;
            if (age >= EnterSeconds + readingSeconds + ExitSeconds) { Hide(); return; }
            Pose();
        }

        public void Hide() => root.gameObject.SetActive(false);

        // The height of the letters' middle in the text's box. TextMeshPro centres the line box instead, and the Thai font's
        // keeps room for marks above, which would push the words down.
        private float LettersMiddle()
        {
            float bottom = float.MaxValue, top = float.MinValue;
            var info = words.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var letter = info.characterInfo[i];
                if (!letter.isVisible) continue;
                bottom = Mathf.Min(bottom, letter.bottomLeft.y);
                top = Mathf.Max(top, letter.topRight.y);
            }
            return top > bottom ? (top + bottom) * .5f : 0f;
        }

        private RectTransform Piece(RectTransform parent, string name, Vector2 anchor, Vector2 place, Vector2 size)
        {
            var rect = UiThemeKit.Child(parent, name);
            UiThemeKit.Place(rect, anchor.x, anchor.y, anchor.x, anchor.y);
            rect.sizeDelta = size * unit;
            rect.anchoredPosition = place * unit;
            return rect;
        }

        private RectTransform Picture(RectTransform parent, string art, Vector2 place, Vector2 size)
        {
            var rect = Piece(parent, art, Vector2.one * .5f, place, size);
            GameUiArt.Picture(rect, "Art", art, 0f, 0f, 1f, 1f);
            return rect;
        }

        private void Pose()
        {
            float leaving = Mathf.Clamp01((age - EnterSeconds - readingSeconds) / ExitSeconds);
            // The words go first, the sign slides back behind the picture, and the picture and burst shrink away last.
            float wordsLeft = 1f - Smooth(leaving / .3f);
            float signLeft = 1f - Smooth((leaving - .1f) / .5f);
            float iconLeft = 1f - PullBack((leaving - .5f) / .5f);

            float signOut = Overshoot((age - SignStart) / SignSeconds) * signLeft;
            PoseSign(signOut);
            PoseIcon(iconLeft);
            PoseBurst(iconLeft);

            float wordsIn = Smooth((age - WordsStart) / WordsSeconds);
            wordsGroup.alpha = wordsIn * wordsLeft;
            words.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, wordsIn);
            shadowGroup.alpha = Smooth(age / .4f) * (1f - Smooth((leaving - .4f) / .6f));
        }

        // The sign grows to the right from under the picture, while everything moves left so the whole notice stays centred.
        private void PoseSign(float shown)
        {
            sign.gameObject.SetActive(shown > .01f);
            // While narrow it is also low and level with the picture, so nothing of it sticks out.
            sign.localScale = new Vector3(shown, Mathf.Lerp(.5f, 1f, shown), 1f);
            sign.anchoredPosition = new Vector2(IconPlace.x * (1f - shown), IconPlace.y * (1f - Mathf.Clamp01(shown))) * unit;
            pieces.anchoredPosition = new Vector2(-IconPlace.x * (1f - shown) * unit, -IconPlace.y * (1f - Mathf.Clamp01(shown)) * unit);
        }

        private void PoseIcon(float left)
        {
            float iconAge = age - IconStart;
            icon.localScale = Vector3.one * Mathf.Max(0f, Overshoot(iconAge / IconSeconds) * left);
            float calm = 1f - Mathf.Clamp01((iconAge - IconSeconds * .5f) / RingSeconds);
            float swing = iconAge > 0f ? Mathf.Sin(iconAge * RingSwings * Mathf.PI * 2f) * RingDegrees * calm * calm : 0f;
            icon.localRotation = Quaternion.Euler(0f, 0f, swing);
        }

        private void PoseBurst(float left)
        {
            float shown = Overshoot(age / BurstSeconds);
            float beat = 1f + BeatAmount * Mathf.Sin(age * BeatsPerSecond * Mathf.PI * 2f);
            burst.localScale = Vector3.one * Mathf.Max(0f, shown * left * beat);
            burst.localRotation = Quaternion.Euler(0f, 0f, BurstTurn * (1f - shown));
        }

        // From 0 to 1, going a little past 1 before it settles.
        private static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + t * t * (2.7f * t + 1.7f);
        }

        // From 0 to 1, going a little below 0 first: a small swell before shrinking away.
        private static float PullBack(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (2.7f * t - 1.7f);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }
    }
}
