using System.Text;

namespace Fortal.Arena
{
    // Makes a typed player name safe to draw: emoji and other symbols the game fonts cannot draw are
    // taken out, so they never show as empty squares. Thai, English, Chinese, Japanese, Korean,
    // digits and normal punctuation stay exactly as typed.
    // A name made only of emoji comes back as "", so the caller shows "Player1", "Player2", ... instead.
    public static class PlayerNameText
    {
        public static string WithoutEmoji(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (!HasEmoji(name)) return name;

            var kept = new StringBuilder(name.Length);
            foreach (char letter in name)
            {
                if (IsEmojiPart(letter)) continue;

                // An emoji between two words must not leave two spaces behind.
                bool doubleSpace = letter == ' ' && kept.Length > 0 && kept[kept.Length - 1] == ' ';
                if (!doubleSpace) kept.Append(letter);
            }

            return kept.ToString().Trim();
        }

        private static bool HasEmoji(string name)
        {
            foreach (char letter in name)
            {
                if (IsEmojiPart(letter)) return true;
            }

            return false;
        }

        // Works on single UTF-16 chars. Most emoji are surrogate pairs, and both halves are dropped;
        // that also covers flags, skin tones and "fancy font" letters, which game fonts lack too.
        private static bool IsEmojiPart(char letter)
        {
            return char.IsSurrogate(letter)
                // Zero-width characters and the joiner that glues emoji together.
                || (letter >= '\u200B' && letter <= '\u200F')
                // Invisible direction marks and other format controls.
                || (letter >= '\u202A' && letter <= '\u202E')
                || (letter >= '\u2060' && letter <= '\u206F')
                // Double exclamation and question marks drawn as emoji.
                || letter == '\u203C' || letter == '\u2049'
                // The box around keycap emoji; the digit inside stays.
                || (letter >= '\u20D0' && letter <= '\u20FF')
                // Trade mark and information signs.
                || letter == '\u2122' || letter == '\u2139'
                // Arrows.
                || (letter >= '\u2190' && letter <= '\u21FF')
                // Watch, hourglass, keyboard and media buttons.
                || (letter >= '\u2300' && letter <= '\u23FF')
                // Circled letters, shapes, stars, hearts, weather, hands and dingbats.
                || (letter >= '\u2460' && letter <= '\u27BF')
                // More arrows, big squares and stars.
                || (letter >= '\u2900' && letter <= '\u297F')
                || (letter >= '\u2B00' && letter <= '\u2BFF')
                // Japanese symbols that phones draw as emoji.
                || letter == '\u3030' || letter == '\u303D' || letter == '\u3297' || letter == '\u3299'
                // Private use: icons that exist only on one phone brand.
                || (letter >= '\uE000' && letter <= '\uF8FF')
                // Variation selectors, which turn a plain symbol into an emoji.
                || (letter >= '\uFE00' && letter <= '\uFE0F')
                // Byte order mark and the "broken character" signs.
                || letter == '\uFEFF' || letter == '\uFFFC' || letter == '\uFFFD';
        }
    }
}
