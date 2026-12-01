using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // Dresses the wall's code-built plates in the drawn set from Resources/MemoryFarm/WallUi at start-up. Nothing moves or
    // resizes: the plate's frame shows the picture and its flat fill is switched off. A missing picture leaves that plate as it was.
    public sealed class MemoryFarmWallSkin
    {
        const string ArtFolder = "MemoryFarm/WallUi/";
        const float WallDesignHeight = 2160f;

        // How to draw a plate: which picture, and how many texture pixels make one wall unit at a 2160 px wall.
        readonly struct Look
        {
            public readonly string Piece;
            public readonly float PixelsPerUnit;
            public Look(string piece, float pixelsPerUnit) { Piece = piece; PixelsPerUnit = pixelsPerUnit; }
        }

        // Slices in texture pixels: x is the left and right edges, y the top and bottom. Kept outside the stretching middle.
        static readonly Dictionary<string, Vector2> Slices = new()
        {
            { "board", new Vector2(60, 60) }, { "ribbon", new Vector2(80, 45) }, { "plank", new Vector2(75, 70) },
            { "straw", new Vector2(60, 60) }, { "rail", new Vector2(92, 88) }, { "fill", new Vector2(68, 64) },
            { "tag", new Vector2(70, 70) }, { "floor_sign", new Vector2(70, 70) },
            // 2026-12-01 game UI set (ART/Resources/MemoryFarm/GameUi, from the Memory Farm UI mock-ups).
            { GameCard, new Vector2(130, 130) }, { GameDarkPill, new Vector2(72, 70) }, { GameResultCard, new Vector2(130, 130) },
            { GameResultTitle, new Vector2(30, 30) }, { GameTimerTrack, new Vector2(20, 18) }, { GameTimerFill, new Vector2(20, 18) },
            { FloorSignPiece, new Vector2(110, 110) },
        };

        // 2026-12-01 "เอา asset ไปใส่แบบรูปตัวอย่าง": the new set replaces the boards, ribbons, poster and timer. A piece with a
        // folder in its name loads from Resources/MemoryFarm/<piece>, the older ones from WallUi.
        const string GameCard = "GameUi/Card", GameDarkPill = "GameUi/DarkPill", GameResultCard = "GameUi/ResultCard",
            GameResultTitle = "GameUi/ResultTitle", GameTimerTrack = "GameUi/TimerTrack", GameTimerFill = "GameUi/TimerFill";

        static readonly Dictionary<string, Look> Plates = new()
        {
            { "Question board", new Look(GameCard, 1f) }, { "Set clear poster", new Look(GameCard, 1f) },
            { "Result poster", new Look(GameResultCard, 1f) }, { "Sign", new Look("board", 1.2f) },
            { "Rule poster", new Look(GameCard, 1f) }, { "Minigame poster", new Look(GameCard, 1f) },
            { "Set ribbon", new Look("ribbon", 1f) }, { "Set clear ribbon", new Look(GameDarkPill, 1f) },
            { "Rule ribbon", new Look(GameDarkPill, 1f) }, { "Minigame ribbon", new Look(GameDarkPill, 1f) },
            { "Result title plank", new Look(GameResultTitle, 1f) },
            { "Answer sign", new Look("straw", 1.2f) }, { "Tag", new Look("tag", 1.5f) },
        };

        const float TimerPixelsPerUnit = 1f;
        // The new track has no drawn outline: the gauge fills it edge to edge.
        const float TimerInset = 0f;
        // 2026-12-01 "เปลี่ยน UI ของจอพื้น": the floor answer cards are the tall white card with the dark rim from the floor mock-up.
        const string FloorSignPiece = "GameUi/FloorCard";
        const float FloorSignPixelsPerUnit = 1f;

        readonly Dictionary<string, Sprite> sprites = new();

        // Dresses every known plate under the wall, active or not. The floor is not passed in, so it keeps its plates.
        public void DressPlates(Transform wall, float wallHeight)
        {
            if (wall == null) return;
            float u = wallHeight / WallDesignHeight;
            foreach (var child in wall.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Rosette") DressRosette(child);
                else if (Plates.TryGetValue(child.name, out var look)) DressPlate(child, look, u);
            }
        }

        // One plate built after start-up (the rule card, the minigame), found in Plates by its name.
        public void DressPlate(Transform plate, float wallHeight)
        {
            if (plate != null && Plates.TryGetValue(plate.name, out var look)) DressPlate(plate, look, wallHeight / WallDesignHeight);
        }

        // A sign on the floor. It keeps the colour its flat fill had, as a tint on the drawing.
        public void DressFloorSign(Transform plate, float floorUnit)
        {
            var frame = plate != null ? ChildImage(plate, "Frame") : null;
            var fill = plate != null ? ChildImage(plate, "Fill") : null;
            var sprite = SlicedSprite(FloorSignPiece);
            if (frame == null || sprite == null) return;
            Show(frame, sprite, FloorSignPixelsPerUnit / floorUnit, fill != null ? fill.color : Color.white);
            HideFlatLayers(plate);
        }

        // Timer rail and its gauge. The gauge keeps being tinted by the game.
        public void DressTimer(Image rail, Image gauge, float wallHeight)
        {
            float u = wallHeight / WallDesignHeight;
            var railSprite = SlicedSprite(GameTimerTrack);
            var gaugeSprite = SlicedSprite(GameTimerFill);
            if (rail == null || railSprite == null) return;
            Show(rail, railSprite, TimerPixelsPerUnit / u, Color.white);
            var sliding = rail.transform.Find("Sliding Area") as RectTransform;
            if (sliding != null) UiThemeKit.Stretch(sliding, TimerInset * u);
            if (gauge != null && gaugeSprite != null) Show(gauge, gaugeSprite, TimerPixelsPerUnit / u, gauge.color);
        }

        void DressPlate(Transform plate, Look look, float u)
        {
            var frame = ChildImage(plate, "Frame");
            var sprite = SlicedSprite(look.Piece);
            if (frame == null || sprite == null) return;
            Show(frame, sprite, look.PixelsPerUnit / u, Color.white);
            HideFlatLayers(plate);
        }

        // The ribbon rosette is a single round picture, and its "1ST" sits on a now-cream button, so it turns to ink.
        void DressRosette(Transform plate)
        {
            var frame = ChildImage(plate, "Frame");
            var art = Resources.Load<Texture2D>(ArtFolder + "rosette");
            if (frame == null || art == null) return;
            frame.sprite = CreateSprite(art, Vector4.zero);
            frame.type = Image.Type.Simple;
            frame.preserveAspect = true;
            frame.color = Color.white;
            HideFlatLayers(plate);
            foreach (var label in plate.GetComponentsInChildren<TMP_Text>(true)) label.color = MemoryFarmTheme.Ink;
        }

        static void HideFlatLayers(Transform plate)
        {
            // Only the graphics: the player band and the texts live under the fill and must stay.
            var fill = ChildImage(plate, "Fill");
            if (fill != null) fill.enabled = false;
            var trim = fill != null ? ChildImage(fill.transform, "Trim") : null;
            if (trim != null) trim.enabled = false;
        }

        static void Show(Image image, Sprite sprite, float pixelsPerUnit, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnit;
            image.color = color;
        }

        static Image ChildImage(Transform parent, string name)
        {
            var child = parent.Find(name);
            return child != null ? child.GetComponent<Image>() : null;
        }

        Sprite SlicedSprite(string piece)
        {
            if (sprites.TryGetValue(piece, out var cached)) return cached;
            var art = Resources.Load<Texture2D>(piece.Contains("/") ? "MemoryFarm/" + piece : ArtFolder + piece);
            var slice = Slices[piece];
            var sprite = art != null ? CreateSprite(art, new Vector4(slice.x, slice.y, slice.x, slice.y)) : null;
            sprites[piece] = sprite;
            return sprite;
        }

        static Sprite CreateSprite(Texture2D art, Vector4 border)
        {
            var whole = new Rect(0, 0, art.width, art.height);
            return Sprite.Create(art, whole, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
