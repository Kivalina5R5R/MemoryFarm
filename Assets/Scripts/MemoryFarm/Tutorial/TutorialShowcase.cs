namespace Deepspace
{
    // One "how to play" page: the words, and which demonstration plays beside them.
    public sealed class TutorialPage
    {
        private readonly TwoLanguageLine title;
        private readonly TwoLanguageLine line;
        private readonly TwoLanguageLine note;

        public TutorialPage(TutorialDemoKind demo, TwoLanguageLine title, TwoLanguageLine line, TwoLanguageLine note)
        {
            Demo = demo;
            this.title = title;
            this.line = line;
            this.note = note;
        }

        public TutorialDemoKind Demo { get; }

        public string Title => title.Current;

        // The one thing to remember from this page, then a smaller line that adds to it.
        public string Line => line.Current;
        public string Note => note.Current;
    }

    // The four "how to play" pages, in order. The numbers in them follow the balance in the scene: change both together.
    public static class TutorialShowcase
    {
        private static readonly TutorialPage[] Pages =
        {
            new(TutorialDemoKind.Parade,
                new("WATCH AND REMEMBER", "ดูแล้วจำให้ได้"),
                new("Remember each farmer's shirt and what they carry", "จำว่าชาวนาแต่ละคน ใส่เสื้อสีอะไร อุ้มอะไร"),
                new("They walk by one at a time, so remember the order too", "ชาวนาเดินผ่านทีละคน จำลำดับไว้ด้วยนะ")),
            new(TutorialDemoKind.Answer,
                new("STAND ON YOUR ANSWER", "ยืนบนคำตอบ"),
                new("Walk to the answer on the floor and stay there", "เดินไปยืนบนคำตอบที่พื้น แล้วรอจนหมดเวลา"),
                new("You can change your mind until time runs out", "ยังไม่หมดเวลา เปลี่ยนใจเดินไปช่องอื่นได้")),
            new(TutorialDemoKind.Journey,
                new("3 SETS, 2 MINIGAMES", "3 ด่าน 2 มินิเกม"),
                new("Each set has more farmers to remember", "ยิ่งเล่น ชาวนายิ่งเยอะขึ้น"),
                new("Final round: points ×2, and you may be asked who is missing", "รอบสุดท้ายแต้ม ×2 และอาจมีคำถามว่า ใครหายไปจากขบวน")),
            new(TutorialDemoKind.Score,
                new("SCORE THE MOST TO WIN", "แต้มมากสุดชนะ"),
                new("A wrong answer never loses points", "ตอบผิดไม่เสียแต้ม กล้าตอบได้เลย"),
                new("Right answers in a row earn a bonus; a wrong one starts it over", "ตอบถูกติดกันได้โบนัสเพิ่ม ถ้าตอบผิด โบนัสเริ่มนับใหม่")),
        };

        public static int PageCount => Pages.Length;

        public static TutorialPage Page(int index) => Pages[index];
    }
}
