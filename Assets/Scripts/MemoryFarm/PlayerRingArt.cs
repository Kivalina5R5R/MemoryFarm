using Fortal.Display;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // 2026-12-01 "เปลี่ยน UI ของจอพื้น ... ตัวของ player": a player's floor marker is the drawn double ring
    // (GameUi/PlayerRing) instead of a flat dot. The ring's white band takes the player's colour, its dark rims stay dark,
    // and its middle is open so the floor shows through. Without the picture the old coloured dot stays.
    public static class PlayerRingArt
    {
        const string RingArt = "PlayerRing", RingName = "Player ring";

        public static void Dress(TagCircle circle, Color color)
        {
            var art = GameUiArt.Load(RingArt);
            if (art == null)
            {
                circle.color = color;
                return;
            }
            // The dot itself goes see-through; the ring is a child filling the same square.
            circle.color = Color.clear;
            var rect = UiThemeKit.Child(circle.rectTransform, RingName);
            UiThemeKit.Place(rect, 0f, 0f, 1f, 1f);
            if (!rect.TryGetComponent(out RawImage ring)) ring = rect.gameObject.AddComponent<RawImage>();
            ring.texture = art;
            ring.color = color;
            ring.raycastTarget = false;
        }
    }
}
