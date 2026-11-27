using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Deepspace
{
    // 2026-11-27, from deepspace's GameShowcase (Memory Farm entry) as Boss Slayer uses it: what the wall "how to play"
    // slides show - palette, fonts, art and the four pages. The art lives in ART/Resources/MemoryFarm/Showcase.
    // Presentation only: nothing here reads or writes gameplay state except the tutorialAllowed check.
    public sealed class TutorialShowcase
    {
        public sealed class Page
        {
            public string heading, headingThai, image;
            // Thai and English lines (TutorialLanguage picks one).
            public string[] lines, linesEn;
        }

        public string title, folder;
        public Color ground, panel, frame, accent, ink, muted;
        public UiThemeKit.Shape shape = UiThemeKit.Shape.Rounded;
        public string[] headlineFonts;
        public string logo, backdrop;
        public Page[] pages;
        public Func<bool> tutorialAllowed;

        public Texture2D Load(string name) => string.IsNullOrEmpty(name) ? null : Resources.Load<Texture2D>(folder + "/Showcase/" + name);

        static Color Hex(int rgb) => UiThemeKit.Rgb(rgb);

        public static readonly TutorialShowcase MemoryFarm = new TutorialShowcase
        {
            folder = "MemoryFarm", title = "MEMORY FARM",
            ground = Hex(0x2B1D14), panel = Hex(0xFFF6E0), frame = Hex(0x6A4A33), accent = Hex(0x9A4034),
            ink = Hex(0x1E140D), muted = Hex(0xD8BD6A),
            headlineFonts = new[] { "Outfit Black SDF" },
            logo = "Logo", backdrop = "Backdrop",
            pages = new[]
            {
                new Page { heading = "THE GOAL", headingThai = "เป้าหมาย", image = "Slide1", lines = new[]
                    { "ชาวนาใส่เสื้อหลากสีจะเดินผ่าน พร้อมอุ้มสัตว์คนละตัว", "จำให้ได้ว่าใครอุ้มอะไร แล้วตอบคำถามให้ถูกมากที่สุด", "เล่นได้ 1–6 คน" }, linesEn = new[] { "Farmers in colourful shirts walk by, each carrying an animal", "Remember who carried what, then answer as many questions as you can", "1–6 players" } },
                new Page { heading = "HOW TO ANSWER", headingThai = "วิธีตอบ", image = "Slide2", lines = new[]
                    { "ผู้ดูแลกด START ที่ตู้ แล้วเดินเข้าไปยืนบนพื้น", "ตอนตอบ พื้นจะแบ่งเป็นโซนคำตอบ — เดินไปยืนในโซนที่คิดว่าถูก", "ยืนโซนไหนตอนหมดเวลา = คำตอบ · ทุกคนเดินไปเลือกครบ เฉลยเลย" }, linesEn = new[] { "The host presses START at the kiosk, then walk onto the floor", "The floor splits into answer zones: walk into the one you think is right", "The zone you stand in when time runs out is your answer · everyone walked to one = instant reveal" } },
                new Page { heading = "TWISTS", headingThai = "ด่านพิเศษ", image = "Slide3", lines = new[]
                    { "คำถามมีหลายแบบ: สัตว์ตัวไหน · เสื้อสีอะไร · มีกี่ตัว", "ด่าน 4 DOUBLE QUESTION · ด่าน 5 FINAL ROUND แต้ม x2", "หลังด่าน 2, 3, 4 มีมินิเกม CHICKEN CHASE / EGG HUNT" }, linesEn = new[] { "Questions vary: which animal · which shirt colour · how many", "Set 4 DOUBLE QUESTION · Set 5 FINAL ROUND scores x2", "After sets 2, 3 and 4: the minigames CHICKEN CHASE / EGG HUNT" } },
                new Page { heading = "HOW TO WIN", headingThai = "วิธีชนะ", image = "Slide4", lines = new[]
                    { "ตอบถูก 10 แต้ม · เดินไปตอบใน 3 วิแรก +1 · ถูกติดกันมีโบนัส", "ตอบผิดไม่เสียแต้ม แต่โบนัสต่อเนื่องจะหาย", "ครบ 5 ด่าน แต้มสูงสุดได้ตำแหน่ง BEST MEMORY" }, linesEn = new[] { "A right answer scores 10 · step onto it within 3 s for +1 · streaks add a bonus", "A wrong answer loses nothing, but the streak bonus ends", "After 5 sets, the top score earns BEST MEMORY" } },
            },
            tutorialAllowed = () => UnityEngine.Object.FindFirstObjectByType<MemoryFarmGameManager>()?.TutorialAllowed ?? true,
        };

        // ---------------------------------------------------------------- fonts
        // Loaded scene fonts, by name: the headline face, and a face that can draw Thai for the body text.
        static readonly Dictionary<string, TMP_FontAsset> fonts = new();

        public TMP_FontAsset Headline()
        {
            foreach (var name in headlineFonts) { var f = FindFont(name); if (f != null) return f; }
            return TMP_Settings.defaultFontAsset;
        }

        public static TMP_FontAsset Thai()
        {
            if (fonts.TryGetValue("<thai>", out var cached) && cached != null) return cached;
            TMP_FontAsset best = null;
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (f == null || !f.HasCharacter('ก', true, true)) continue;
                // prefer a face named Thai over a Latin face that only falls back to one
                if (best == null || (f.name.Contains("Thai") && !best.name.Contains("Thai"))) best = f;
            }
            return fonts["<thai>"] = best != null ? best : TMP_Settings.defaultFontAsset;
        }

        static TMP_FontAsset FindFont(string name)
        {
            if (fonts.TryGetValue(name, out var cached) && cached != null) return cached;
            foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f != null && f.name == name) return fonts[name] = f;
            return null;
        }
    }
}
