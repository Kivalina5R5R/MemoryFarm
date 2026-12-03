using System.Collections.Generic;

namespace Deepspace
{
    // A line written in both languages. Current follows the launcher's TH/EN, so a line already on screen can be read again
    // after the language changed.
    public readonly struct TwoLanguageLine
    {
        private readonly string english;
        private readonly string thai;

        public TwoLanguageLine(string english, string thai)
        {
            this.english = english;
            this.thai = thai;
        }

        public string Current => TutorialLanguage.Pick(english, thai);
    }

    // Every word the game shows on the wall and the floor, in English and Thai. The game's own data (answers, pictures,
    // colours, replay logs) keeps the English names; only what is drawn goes through here.
    // Thai has no spaces between words and TextMeshPro only wraps at spaces, so long Thai lines have a space where they may break.
    public static class MemoryFarmText
    {
        private static readonly Dictionary<string, string> ThaiAnswers = new()
        {
            { "Red", "สีแดง" }, { "Yellow", "สีเหลือง" }, { "Blue", "สีฟ้า" }, { "Green", "สีเขียว" }, { "Purple", "สีม่วง" },
            { "Pig", "หมู" }, { "Dog", "หมา" }, { "Chicken", "ไก่" }, { "Cow", "วัว" }, { "Cat", "แมว" },
            { "Carrot", "แครอท" }, { "Watermelon", "แตงโม" }, { "Corn", "ข้าวโพด" }, { "Radish", "หัวไชเท้า" }, { "Pumpkin", "ฟักทอง" },
        };

        // Thai counts each thing with its own word; animals all use the same one.
        private static readonly Dictionary<string, string> ThaiCounters = new()
        {
            { "Carrot", "หัว" }, { "Watermelon", "ลูก" }, { "Corn", "ฝัก" }, { "Radish", "หัว" }, { "Pumpkin", "ลูก" },
        };
        private const string ThaiAnimalCounter = "ตัว";

        // An answer as a card shows it. A "who is missing?" answer is two lines, "<colour>\n<thing>"; a number stays as it is.
        public static string Answer(string name)
        {
            if (!TutorialLanguage.Thai || string.IsNullOrEmpty(name)) return name;

            int lineBreak = name.IndexOf('\n');
            if (lineBreak < 0) return ThaiAnswer(name);
            return ThaiAnswer(name.Substring(0, lineBreak)) + "\n" + ThaiAnswer(name.Substring(lineBreak + 1));
        }

        public static string[] Answers(string[] names)
        {
            var shown = new string[names.Length];
            for (int i = 0; i < names.Length; i++) shown[i] = Answer(names[i]);
            return shown;
        }

        private static string ThaiAnswer(string name) => ThaiAnswers.TryGetValue(name, out string thai) ? thai : name;

        // ------------------------------------------------------------------ questions
        // position is 1 for the first farmer; ordinal is the same in English ("1st").
        public static TwoLanguageLine AskCarriedAt(string prefix, bool vegetables, int position, string ordinal) => new(
            $"{prefix}What {(vegetables ? "vegetable" : "animal")} did the {ordinal} farmer carry?",
            $"{prefix}ชาวนาคนที่ {position} อุ้ม{(vegetables ? "ผัก" : "สัตว์")}อะไร?");

        public static TwoLanguageLine AskFirstOfColour(string prefix, string colour) => new(
            $"{prefix}What did the first {colour} farmer carry?",
            $"{prefix}ชาวนาเสื้อ{ThaiAnswer(colour)}คนแรก อุ้มอะไร?");

        public static TwoLanguageLine AskHowMany(string prefix, string thing, string englishPlural) => new(
            $"{prefix}How many {englishPlural} were in this parade?",
            $"{prefix}ในขบวนนี้ มี{ThaiAnswer(thing)}กี่{(ThaiCounters.TryGetValue(thing, out string counter) ? counter : ThaiAnimalCounter)}?");

        public static TwoLanguageLine AskShirtAt(string prefix, int position, string ordinal) => new(
            $"{prefix}What shirt color did the {ordinal} farmer wear?",
            $"{prefix}ชาวนาคนที่ {position} ใส่เสื้อสีอะไร?");

        public static TwoLanguageLine AskMissing(string prefix) => new(
            $"{prefix}Who is missing from the parade?",
            $"{prefix}ใครหายไปจากขบวน?");

        // ------------------------------------------------------------------ during the round
        public static string WatchLine => TutorialLanguage.Pick("Watch the farmers and remember the sequence", "ดูชาวนาเดิน แล้วจำลำดับให้ได้");
        public static string WhoIsMissing => TutorialLanguage.Pick("WHO IS MISSING?", "ใครหายไป?");
        public static string Streak => TutorialLanguage.Pick("STREAK", "ต่อเนื่อง");
        public static string Fast => TutorialLanguage.Pick("FAST", "ไว");
        public static string Go => TutorialLanguage.Pick("GO!", "เริ่ม!");
        public static string SetComplete => TutorialLanguage.Pick("SET COMPLETE!", "จบด่าน!");
        public static string Result => TutorialLanguage.Pick("RESULT", "สรุปผล");
        public static string BestMemory => TutorialLanguage.Pick("BEST MEMORY", "ความจำยอดเยี่ยม");

        public static string Player(int number) => TutorialLanguage.Pick($"Player {number}", $"ผู้เล่น {number}");
        public static string SetPill(int set, int sets) => TutorialLanguage.Pick($"SET {set}-{sets}", $"ด่าน {set}-{sets}");
        public static string SetOf(int set, int sets) => TutorialLanguage.Pick($"SET {set}/{sets}", $"ด่าน {set}/{sets}");
        public static string QuestionOf(int question, int questions) => TutorialLanguage.Pick($"QUESTION {question}/{questions}", $"คำถาม {question}/{questions}");
        public static string NextSetIn(int seconds) => TutorialLanguage.Pick($"NEXT SET IN {seconds}", $"ด่านต่อไปใน {seconds}");

        // ------------------------------------------------------------------ rule cards and minigames
        public static TwoLanguageLine DoubleTitle => new("DOUBLE QUESTION", "คำถามคู่");
        public static TwoLanguageLine FinalTitle(int multiplier) => new($"FINAL ROUND ×{multiplier}", $"รอบสุดท้าย ×{multiplier}");

        public static string DoubleRule => TutorialLanguage.Pick(
            "The parade walks once, then 2 questions in a row · Remember the whole parade",
            "ขบวนเดินครั้งเดียว แล้วถาม 2 ข้อติดกัน · จำทั้งขบวนให้ได้");

        public static string FinalRule(int multiplier) => TutorialLanguage.Pick(
            $"Points ×{multiplier} · Some parades walk again with 1 farmer missing. Who's gone?",
            $"แต้ม ×{multiplier} · บางขบวนจะเดินอีกรอบ โดยมีชาวนาหายไป 1 คน ใครหายไป?");

        public static string MinigameKicker => TutorialLanguage.Pick("FARM MINIGAME", "มินิเกมในฟาร์ม");
        public static string ChickenChase => TutorialLanguage.Pick("CHICKEN CHASE", "ไล่จับไก่");
        public static string EggHunt => TutorialLanguage.Pick("EGG HUNT", "ล่าไข่");

        // Laid out in lines as in the Memory Farm UI mock-up (GamePlay5), the gold rule in bold.
        public static string ChickenChaseRule => TutorialLanguage.Pick(
            "The chickens got out!\nStep on them to catch them,\nbut they run when you get close\n<b>Gold chicken = 5 points</b>",
            "ไก่หลุดออกมาแล้ว!\nเหยียบไก่เพื่อจับ\nแต่ถ้าเข้าใกล้ ไก่จะวิ่งหนี\n<b>ไก่ทอง = 5 แต้ม</b>");

        public static string EggHuntRule => TutorialLanguage.Pick(
            "Eggs pop up one at a time.\nStep on them before they hatch\n<b>Gold egg = 5 points</b>",
            "ไข่จะโผล่ทีละฟอง\nเหยียบให้ทันก่อนฟัก\n<b>ไข่ทอง = 5 แต้ม</b>");

        public static string TimeOut => TutorialLanguage.Pick("TIME'S UP", "หมดเวลา");

        // ------------------------------------------------------------------ how to play (labels on its pictures)
        public static string AnimalSet => TutorialLanguage.Pick("SET 1 ANIMALS", "ด่าน 1 สัตว์");
        public static string VegetableSet => TutorialLanguage.Pick("SET 2 VEGGIES", "ด่าน 2 ผัก");
        public static string FinalSet => TutorialLanguage.Pick("FINAL ROUND", "รอบสุดท้าย");
        public static string RightAnswer => TutorialLanguage.Pick("RIGHT ANSWER", "ตอบถูก");
        public static string FastAnswer => TutorialLanguage.Pick("WITHIN 3 SECONDS", "ตอบใน 3 วิแรก");
        public static string StreakBonus => TutorialLanguage.Pick("IN A ROW", "ตอบถูกติดกัน");

        // ------------------------------------------------------------------ signal lost
        public static string PlayerLost => TutorialLanguage.Pick("Player lost", "ผู้เล่นหายไป");
        public static string ReadyToResume => TutorialLanguage.Pick("Ready to resume", "พร้อมเล่นต่อ");
        public static string EveryoneBack => TutorialLanguage.Pick("Everyone's back. Resuming", "กลับมาครบแล้ว กำลังเล่นต่อ");
        public static string NamesLost(string names) => TutorialLanguage.Pick($"{names} lost", $"{names} หายไป");

        public static string GetBack(int seconds) => TutorialLanguage.Pick(
            $"Get back on the floor within {seconds}s, or the game goes on without the missing players",
            $"กลับมายืนบนพื้นภายใน {seconds} วินาที ไม่งั้นเกมจะเล่นต่อโดยไม่มีคนที่หายไป");
    }
}
