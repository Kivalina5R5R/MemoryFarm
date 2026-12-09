using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // Art pads for the CHOOSE YOUR PLAYER screen (PlayerPadSelect). 2026-12-01 "เปลี่ยน UI การเลือกเลข player" (pad
    // mock-up): a square cream card with the number in the middle, and above it a dark bar, shown only while someone stands
    // on the pad, that fills green from the left as they hold; a taken pad's bar is full. The pictures are in Resources/<Folder>: PadCard, PadBarTrack
    // and PadBarFill (the fill is drawn inset on the same canvas as the track, so both fill the same box).
    // Built through PlayerPadSelect's Decorate hooks.
    public static class PlayerPadArt
    {
        public sealed class Look
        {
            // Under Resources, e.g. "MemoryFarm/PlayerSelect".
            public string Folder;
            // Pad width as a floor fraction (most; shrinks for 5-8).
            public float Size = .175f;
            // Floor height of the pads' centres.
            public float CenterY = .5f;
            public Color NumberInk = Color.black;
            // The number inside the card (left, bottom, right, top).
            public Vector4 NumberBox = new(.2f, .2f, .8f, .8f);
            // The largest number size, in floor units; it shrinks to fit the box on smaller pads.
            public float NumberSize = 300f;
        }

        const float Gap = .028f;
        const string Round = "Sigil", Card = "Card", Track = "Hold Track", Fill = "Hold Fill";
        static readonly string[] OldParts = { "Core", "Hold Well", "Hold Ring", "Hold Start", "Hold End" };
        // The bar above the card, as pad fractions (from the mock-up: as wide as the card, a little above it).
        const float BarLeft = -.02f, BarBottom = 1.03f, BarRight = 1.02f, BarTop = 1.15f;
        // The fill's rounded ends, in art pixels, kept unstretched as the fill grows.
        const float FillEnd = 30f;

        public static void Apply(PlayerPadSelect.Style style, Look look, Func<RectTransform> floor)
        {
            style.PlainPads = true;
            style.PadLabel = k => (k + 1).ToString();
            style.PadRect = (k, n) => PadRect(look, floor?.Invoke(), k, n);
            style.DecoratePad = (pad, k) => DecoratePad(look, pad);
            style.AnimatePad = (pad, k, owned, progress) => Animate(pad, owned, progress);
        }

        // 2026-12-09 "แป้นเหยียบแบ่งเป็นแถวละ 4-4" (like FoodIsekaiZ's PlayerReadySelection): pads 1-4 fill the top row and
        // 5-8 the row under it, each row centred across; up to four players keep one row at CenterY.
        const int PadsPerRow = 4;
        // Space between the rows (floor height fraction), from the upper card's bottom to the lower bar's top.
        const float RowGap = .035f;
        // The most floor height both rows (cards and bars) may take. 2026-12-09 "ปุ่มใหญ่ไป ให้พอดีกับสนาม": was .9, which
        // ran the rows almost to the floor's edges; .72 leaves about a seventh of the floor clear above and below.
        const float RowsHeight = .72f;

        // Pad width (floor fraction): the size that fits a full row of four and, with two rows, both rows on the floor,
        // so every player count keeps the same pads.
        static float PadSize(Look look, float aspect)
        {
            float acrossFit = (.86f - Gap * (PadsPerRow - 1)) / PadsPerRow;
            float tallFit = (RowsHeight - RowGap) / 2 / BarTop / aspect;
            return Mathf.Min(look.Size, acrossFit, tallFit);
        }

        // A card, square in floor pixels.
        static Rect PadRect(Look look, RectTransform floor, int k, int n)
        {
            float aspect = floor != null && floor.rect.height > 0 ? floor.rect.width / floor.rect.height : FloorDisplaySettings.Width / (float)FloorDisplaySettings.Height;
            float size = PadSize(look, aspect);
            float height = size * aspect;

            int rowCount = (n + PadsPerRow - 1) / PadsPerRow;
            int row = k / PadsPerRow;
            int inRow = Mathf.Min(PadsPerRow, n - row * PadsPerRow);
            float centerX = .5f + (k % PadsPerRow - (inRow - 1) * .5f) * (size + Gap);

            float centerY = look.CenterY;
            if (rowCount > 1)
            {
                // Each card's bar sits above it, so the card-and-bar blocks are centred, not the cards alone.
                float pitch = height * BarTop + RowGap;
                float barLift = height * (BarTop - 1f) / 2;
                centerY = look.CenterY - barLift + ((rowCount - 1) * .5f - row) * pitch;
            }
            return new Rect(centerX - size / 2, centerY - height / 2, size, height);
        }

        static void DecoratePad(Look look, RectTransform pad)
        {
            var round = UiThemeKit.Child(pad, Round);
            round.SetSiblingIndex(0);
            UiThemeKit.Stretch(round, 0);
            // The round pad's parts may still be in a baked copy (Player Select prefab): only the card and bar stay.
            foreach (var old in OldParts) Drop(round.Find(old));
            UiThemeKit.Stretch(Raw(look, round, Card, "PadCard").rectTransform, 0);

            var track = Raw(look, round, Track, "PadBarTrack");
            UiThemeKit.Place(track.rectTransform, BarLeft, BarBottom, BarRight, BarTop);

            // The fill grows from the bar's left edge; sliced, so its round ends keep their shape at any length.
            var fillRect = UiThemeKit.Child(track.rectTransform, Fill);
            if (!fillRect.TryGetComponent(out Image fill)) fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = FillSprite(look);
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;

            int order = 0;
            foreach (var part in new[] { Card, Track }) round.Find(part).SetSiblingIndex(order++);

            // Build looks for "Number" on the pad itself, so in a baked scene it has just made a fresh one there: it
            // replaces the copy moved in here last time.
            Adopt(pad, "Number", round, look.NumberBox);
            if (round.Find("Number") is Transform number && number.TryGetComponent(out TMP_Text text))
            {
                text.color = look.NumberInk;
                UiThemeKit.ApplyOutline(text, 0f, Color.clear);
                UiThemeKit.Size(text, look.NumberSize, .2f);
            }

            // These pads carry no state wording.
            Drop(pad.Find("State"));
            Animate(pad, false, 0);
        }

        static Sprite FillSprite(Look look)
        {
            var art = Resources.Load<Texture2D>(look.Folder + "/PadBarFill");
            if (art == null) return null;
            return Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(FillEnd, 0f, FillEnd, 0f));
        }

        // The card's centre in the floor's world space and half its width. Read from the unscaled layout, because the pad has
        // shrunk to nothing by the time its burst plays.
        public static (Vector3 center, float radius) RoundPiece(RectTransform pad)
        {
            var round = pad.Find(Round) as RectTransform ?? pad;
            Vector3 inPad = round == pad ? Vector3.zero : round.localPosition + (Vector3)round.rect.center;
            return (pad.parent.TransformPoint(pad.localPosition + inPad), round.rect.width * .5f);
        }

        // Free: no bar, only the card. Stood on: the bar shows and its green fills from the left as they hold
        // ("ตัว load โผล่มาแค่ตอน player ไปโดน นอกนั้นซ่อนไว้"). Taken: a full bar.
        static void Animate(RectTransform pad, bool owned, float progress)
        {
            if (!(pad.Find(Round) is RectTransform round) || !(round.Find(Track) is RectTransform track)) return;
            float amount = owned ? 1f : Mathf.Clamp01(progress);
            bool showing = amount > 0f;
            if (track.gameObject.activeSelf != showing) track.gameObject.SetActive(showing);
            if (!showing) return;
            if (!(track.Find(Fill) is RectTransform fillRect) || !fillRect.TryGetComponent(out Image fill)) return;
            fill.enabled = fill.sprite != null;
            if (!fill.enabled) return;

            UiThemeKit.Place(fillRect, 0f, 0f, amount, 1f);
            // One art pixel per bar pixel of height, so the round ends match the track's.
            float height = ((RectTransform)fillRect.parent).rect.height;
            if (height > 0f) fill.pixelsPerUnitMultiplier = fill.sprite.rect.height / height;
        }

        static void Adopt(RectTransform pad, string name, RectTransform into, Vector4 box)
        {
            var part = pad.Find(name) as RectTransform;
            if (part == null) return;
            Drop(into.Find(name));
            part.SetParent(into, false);
            UiThemeKit.Place(part, box.x, box.y, box.z, box.w);
            part.SetAsLastSibling();
        }

        static RawImage Raw(Look look, RectTransform parent, string name, string art)
        {
            var rect = UiThemeKit.Child(parent, name);
            if (!rect.TryGetComponent(out RawImage image)) image = rect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(look.Folder + "/" + art);
            image.color = Color.white;
            image.raycastTarget = false;
            return image;
        }

        static void Drop(Transform old)
        {
            if (old == null) return;
            // Gone from Find at once (Destroy only lands at the end of the frame).
            old.SetParent(null, false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(old.gameObject); else UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
    }
}
