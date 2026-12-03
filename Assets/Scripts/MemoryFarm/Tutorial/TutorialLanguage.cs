using System;

namespace Deepspace
{
    // 2026-11-27: the language set by the web launcher's TH/EN button. It started with the "how to play" slides; since
    // 2026-12-03 the whole game follows it (MemoryFarmText). Thai is the default, the same as the deepspace and Boss
    // Slayer slides.
    public static class TutorialLanguage
    {
        public const string ThaiCode = "th";
        public const string EnglishCode = "en";

        // Fires on the main thread after the language really changed.
        public static event Action Changed;

        public static string Code { get; private set; } = ThaiCode;

        public static bool Thai => Code == ThaiCode;

        // Accepts "th" or "en"; anything else is ignored.
        public static void Set(string code)
        {
            if (code != ThaiCode && code != EnglishCode) return;
            if (code == Code) return;

            Code = code;
            Changed?.Invoke();
        }

        // The text for the current language.
        public static string Pick(string english, string thai) => Thai ? thai : english;
    }
}
