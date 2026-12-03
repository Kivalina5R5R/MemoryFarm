using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    public enum TutorialDemoKind { Parade, Answer, Journey, Score }

    // The picture half of a "how to play" page, made from the game's own pieces so players meet here what they will see in
    // the round: the parade farmers, the floor's answer cards and player rings, the minigame chicken and egg.
    // Places are fractions of the demonstration's area. Built once per page by TutorialSlides, then posed every frame from
    // the page's age.
    public sealed class TutorialDemo
    {
        private const string FarmerShader = "MemoryFarmFarmerSprite";
        private static readonly Vector2 CardSlice = new(110, 110);

        // The parade: the farmers step in one after another, in the order their numbers say.
        private const float FarmerBottom = .2f, FarmerTop = .87f, FarmerSpacing = .197f;
        private const float FarmerEvery = .6f, FarmerStepSeconds = .5f, FarmerStepFrom = -.04f;

        // The answer page: a ring walks to the right card, then the check pops.
        private const float RingMoveFrom = .8f, RingMoveSeconds = 1.3f, CheckAt = 2.9f, PopSeconds = .35f;
        private const float CardWidth = .3f, RingHeight = .2f, RingY = .22f;
        private static readonly Color[] RingColors = { UiThemeKit.Rgb(0xD64B38), UiThemeKit.Rgb(0x27A3C7), UiThemeKit.Rgb(0xF4A72E) };

        // The journey's line.
        private const float LineY = .36f;

        // A farmer, its number and the material that fades it.
        private sealed class Farmer
        {
            public Farmer(RectTransform rect, TMP_Text number, Material material)
            {
                Rect = rect;
                Number = number;
                Material = material;
            }

            public RectTransform Rect { get; }
            public TMP_Text Number { get; }
            public Material Material { get; }
        }

        private readonly RectTransform root;
        private readonly float height;
        private readonly float width;
        private readonly List<Farmer> farmers = new();
        private RectTransform walkingRing;
        private RectTransform check;

        public TutorialDemo(TutorialDemoKind kind, RectTransform root)
        {
            this.root = root;
            height = Mathf.Max(1f, root.rect.height);
            width = Mathf.Max(1f, root.rect.width);
            switch (kind)
            {
                case TutorialDemoKind.Parade: BuildParade(); break;
                case TutorialDemoKind.Answer: BuildAnswer(); break;
                case TutorialDemoKind.Journey: BuildJourney(); break;
                case TutorialDemoKind.Score: BuildScore(); break;
            }
        }

        // age: seconds since the page opened. alpha: how much of the page shows; the farmers' shader does not follow the
        // page's CanvasGroup, so they are faded here.
        public void Pose(float age, float alpha)
        {
            for (int i = 0; i < farmers.Count; i++) PoseFarmer(farmers[i], age - i * FarmerEvery, alpha);
            if (walkingRing != null) PoseAnswer(age);
        }

        public void Release()
        {
            foreach (var farmer in farmers) Object.Destroy(farmer.Material);
            farmers.Clear();
        }

        // ------------------------------------------------------------------ 1: the parade
        private void BuildParade()
        {
            var art = Resources.Load<ArtCatalog>("MemoryFarm/FarmerArt");
            var shader = Resources.Load<Shader>(FarmerShader);
            if (art == null || shader == null) return;

            // The shirt colours of MemoryFarmGameManager's farmers.
            AddFarmer(art, shader, "Male_Pig", new Color(1f, .302f, .369f));
            AddFarmer(art, shader, "Female_Chicken", new Color(.353f, .651f, 1f));
            AddFarmer(art, shader, "Male_Cow", new Color(1f, .824f, .239f));
            AddFarmer(art, shader, "Female_Cat", new Color(.31f, .878f, .541f));
            AddFarmer(art, shader, "Male_Dog", new Color(.706f, .361f, 1f));
        }

        private void AddFarmer(ArtCatalog art, Shader shader, string key, Color shirt)
        {
            var drawing = art.Find(key);
            var mask = art.Find(key + "_ShirtMask");
            if (drawing == null || mask == null) return;

            float halfWidth = (FarmerTop - FarmerBottom) * height * drawing.width / drawing.height / width * .5f;
            float middle = .5f + (farmers.Count - 2) * FarmerSpacing;
            var rect = UiThemeKit.Child(root, "Farmer " + key);
            UiThemeKit.Place(rect, middle - halfWidth, FarmerBottom, middle + halfWidth, FarmerTop);

            var material = new Material(shader);
            material.SetTexture("_ShirtMask", mask);
            material.SetColor("_ShirtColor", shirt);

            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = drawing;
            image.material = material;
            image.raycastTarget = false;

            int order = farmers.Count + 1;
            var number = AddText("Number " + order, order.ToString(), middle - .05f, .06f, middle + .05f, .18f, .085f, MemoryFarmTheme.Ink);
            farmers.Add(new Farmer(rect, number, material));
        }

        private void PoseFarmer(Farmer farmer, float age, float alpha)
        {
            float arrived = Mathf.SmoothStep(0f, 1f, age / FarmerStepSeconds);
            farmer.Rect.anchoredPosition = new Vector2((1f - arrived) * FarmerStepFrom * width, 0f);
            farmer.Material.SetFloat("_Opacity", arrived * alpha);
            farmer.Number.alpha = arrived;
        }

        // ------------------------------------------------------------------ 2: the answer cards
        private void BuildAnswer()
        {
            AddAnswerCard("Cow", .15f);
            AddAnswerCard("Pig", .5f);
            AddAnswerCard("Chicken", .85f);

            AddRing("Ring 2", 1, .2f);
            AddRing("Ring 3", 2, .85f);
            walkingRing = AddRing("Ring 1", 0, .5f);
            check = GameUiArt.Picture(root, "Check", "Check", .57f, .78f, .67f, .98f, true).rectTransform;
        }

        // A tall white card, as on the floor: the picture, the word, and room to stand.
        private void AddAnswerCard(string answer, float x)
        {
            GameUiArt.Sliced(root, "Answer " + answer, "FloorCard", CardSlice, height, x - CardWidth / 2f, .08f, x + CardWidth / 2f, .92f);
            AddPicture(Resources.Load<ArtCatalog>("MemoryFarm/AnswerArt"), "Icon_" + answer, x, .7f, .36f);
            AddText("Word " + answer, MemoryFarmText.Answer(answer), x - .13f, .34f, x + .13f, .52f, .09f, MemoryFarmTheme.Ink);
        }

        private RectTransform AddRing(string name, int player, float x)
        {
            float halfHeight = RingHeight / 2f, halfWidth = halfHeight * height / width;
            var ring = GameUiArt.Picture(root, name, "PlayerRing", x - halfWidth, RingY - halfHeight, x + halfWidth, RingY + halfHeight);
            ring.color = RingColors[player];
            return ring.rectTransform;
        }

        // The ring starts on the cow's card, changes its mind to the pig, and the check says it was right.
        private void PoseAnswer(float age)
        {
            float moved = Mathf.SmoothStep(0f, 1f, (age - RingMoveFrom) / RingMoveSeconds);
            walkingRing.anchoredPosition = new Vector2(Mathf.Lerp(-.4f, 0f, moved) * width, 0f);
            float shown = Mathf.Clamp01((age - CheckAt) / PopSeconds);
            check.localScale = Vector3.one * (shown * UiThemeKit.Punch(age - CheckAt, .3f, PopSeconds));
        }

        // ------------------------------------------------------------------ 3: the round from start to finish
        private void BuildJourney()
        {
            var line = UiThemeKit.Child(root, "Line");
            UiThemeKit.Place(line, .1f, LineY - .006f, .9f, LineY + .006f);
            UiThemeKit.Paint(line, MemoryFarmTheme.Ink);

            var answers = Resources.Load<ArtCatalog>("MemoryFarm/AnswerArt");
            var minigames = Resources.Load<ArtCatalog>("MemoryFarm/MinigameArt");
            AddStop(.1f, true, MemoryFarmText.AnimalSet);
            AddPicture(answers, "Icon_Dog", .1f, .63f, .38f);
            AddStop(.3f, false, MemoryFarmText.ChickenChase);
            AddPicture(minigames, "Chicken", .3f, .56f, .24f);
            AddStop(.5f, true, MemoryFarmText.VegetableSet);
            AddPicture(answers, "Icon_Carrot", .5f, .63f, .38f);
            AddStop(.7f, false, MemoryFarmText.EggHunt);
            AddPicture(minigames, "Egg", .7f, .56f, .24f);
            AddStop(.9f, true, MemoryFarmText.FinalSet);
            AddText("Final", "×2", .8f, .44f, 1f, .82f, .25f, MemoryFarmTheme.BarnRed);
        }

        // A stop on the line: the sets are big dots, the minigames between them small ones.
        private void AddStop(float x, bool set, string label)
        {
            float halfHeight = set ? .032f : .02f, halfWidth = halfHeight * height / width;
            var dot = UiThemeKit.Child(root, "Stop " + x);
            UiThemeKit.Place(dot, x - halfWidth, LineY - halfHeight, x + halfWidth, LineY + halfHeight);
            UiThemeKit.Skin(dot.gameObject.AddComponent<Image>(), UiThemeKit.Shape.Rounded, set ? MemoryFarmTheme.BarnRed : MemoryFarmTheme.Ink, halfHeight * height);
            AddLabel(label, x, .19f, .3f);
        }

        // ------------------------------------------------------------------ 4: the points
        private void BuildScore()
        {
            AddScore(.12f, "+10", MemoryFarmText.RightAnswer);
            AddScore(.38f, "+1", MemoryFarmText.FastAnswer);
            AddScore(.65f, "+2-5", MemoryFarmText.StreakBonus);
            GameUiArt.Picture(root, "Trophy", "Trophy", .82f, .28f, 1f, .72f, true);
        }

        private void AddScore(float x, string points, string label)
        {
            AddText("Points " + points, points, x - .13f, .36f, x + .13f, .7f, .23f, MemoryFarmTheme.BarnRed);
            AddLabel(label, x, .25f, .4f);
        }

        // ------------------------------------------------------------------ pieces
        // A caption under its picture, on one or two lines.
        private void AddLabel(string label, float x, float labelWidth, float top)
        {
            var text = AddText("Label " + x, label, x - labelWidth / 2f, top - .22f, x + labelWidth / 2f, top, .064f, MemoryFarmTheme.Ink);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.Top;
        }

        // size is a fraction of the area's height; longer words shrink to fit.
        private TMP_Text AddText(string name, string words, float left, float bottom, float right, float top, float size, Color color)
        {
            var text = UiThemeKit.Text(root, name, MemoryFarmTheme.Black);
            UiThemeKit.PlaceText(text, root, left, bottom, right, top, size * height);
            MemoryFarmTheme.StyleText(text, true, color);
            text.text = words;
            return text;
        }

        // A picture centred at (x, y), this tall, at its own shape.
        private void AddPicture(ArtCatalog catalog, string pictureName, float x, float y, float tall)
        {
            var art = catalog != null ? catalog.Find(pictureName) : null;
            if (art == null) return;

            float halfWidth = tall * height * art.width / Mathf.Max(1, art.height) / width / 2f;
            var rect = UiThemeKit.Child(root, pictureName);
            UiThemeKit.Place(rect, x - halfWidth, y - tall / 2f, x + halfWidth, y + tall / 2f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = false;
        }
    }
}
