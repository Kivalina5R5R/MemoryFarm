using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-01: the Memory Farm game UI set (ART/Resources/MemoryFarm/GameUi, from the UI mock-ups) as wall pieces: a plain
    // picture at its own shape, or a 9-sliced one whose rounded ends keep their size however wide the piece is laid out.
    public static class GameUiArt
    {
        const string Folder = "MemoryFarm/GameUi/";
        const float WallDesignHeight = 2160f;

        static readonly Dictionary<string, Sprite> sliced = new();

        public static Texture2D Load(string name) => Resources.Load<Texture2D>(Folder + name);

        // A picture filling the parent between the given fractions; keepShape fits it inside them at the art's own shape.
        // A kept shape needs a box of its own: an AspectRatioFitter set to Fit In Parent sizes to its parent, not to its own
        // anchors, so the picture goes in a box placed at the fractions (bug fixed 2026-12-01: the reveal's check filled the wall).
        public static RawImage Picture(RectTransform parent, string name, string art, float left, float bottom, float right, float top, bool keepShape = false)
        {
            var texture = Load(art);
            var place = parent;
            if (keepShape && texture != null)
            {
                place = UiThemeKit.Child(parent, name + " Box");
                UiThemeKit.Place(place, left, bottom, right, top);
                left = bottom = 0f;
                right = top = 1f;
            }
            var rect = UiThemeKit.Child(place, name);
            UiThemeKit.Place(rect, left, bottom, right, top);
            if (!rect.TryGetComponent(out RawImage image)) image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            if (keepShape && texture != null)
            {
                if (!rect.TryGetComponent(out AspectRatioFitter fit)) fit = rect.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = texture.width / (float)Mathf.Max(1, texture.height);
            }
            return image;
        }

        // A 9-sliced piece filling the parent between the given fractions. border is in the art's pixels (x = left and
        // right, y = top and bottom); wallHeight scales it so the corners look the same on any wall size.
        public static Image Sliced(RectTransform parent, string name, string art, Vector2 border, float wallHeight, float left, float bottom, float right, float top)
        {
            var rect = UiThemeKit.Child(parent, name);
            UiThemeKit.Place(rect, left, bottom, right, top);
            if (!rect.TryGetComponent(out Image image)) image = rect.gameObject.AddComponent<Image>();
            image.sprite = SlicedSprite(art, border);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = WallDesignHeight / Mathf.Max(1f, wallHeight);
            image.raycastTarget = false;
            return image;
        }

        public static Sprite SlicedSprite(string art, Vector2 border)
        {
            string key = art + border;
            if (sliced.TryGetValue(key, out var cached) && cached != null) return cached;
            var texture = Load(art);
            if (texture == null) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border.x, border.y, border.x, border.y));
            sliced[key] = sprite;
            return sprite;
        }
    }
}
