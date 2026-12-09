using System.Collections.Generic;
using UnityEngine;

namespace Deepspace
{
    // The row of player tags along the top of the wall (2026-12-01): the prefab Resources/MemoryFarm/WallPlayerTags, which
    // MemoryFarmPrototypeHud puts on the wall at start-up. Move and resize the places in the prefab as you like.
    // The places run left to right across the wall: half of them left of the top plank, half right of it. Players fill them
    // from the middle out: half of them (rounded up) take the places just left of the plank, the rest the places just right
    // of it, so a small group sits around the plank; a full group fills every place, Player 1 far left, the last far right.
    // 2026-12-08 "ทำให้เล่นได้8คน": eight places. A row saved with six gets Places 7 and 8 by itself (EnsurePlaces): a copy
    // of the innermost place on each side, then each side spread evenly again between its outer and inner place.
    public sealed class WallPlayerTags : MonoBehaviour
    {
        public const string ResourcePath = "MemoryFarm/WallPlayerTags";
        public const int MostPlayers = FloorPlayerInput.MaxSlots;
        const float WallDesignHeight = 2160f;
        // The Memory Farm UI set draws a coloured header for Players 1-6 only; later players tint the white one.
        const int DrawnHeaders = 6;
        const string WhiteHeaderArt = "Player_White";
        static readonly Vector2 HeaderBorder = new(70f, 70f);

        [Tooltip("The places, left to right across the wall. The first half sits left of the plank, the rest right of it.")]
        [SerializeField] WallPlayerTag[] places = new WallPlayerTag[MostPlayers];
        [Tooltip("The header for Player 1, 2, ... (red, blue, yellow, green, purple, pink; Players 7-8 use the white header, tinted navy and brown).")]
        [SerializeField] Sprite[] headers = new Sprite[MostPlayers];

        int count = -1;
        // The place each player is in now; -1 when that player is not playing.
        int[] placeOfPlayer = new int[0];

        // Set by the prefab builder in the Editor.
        public void Wire(WallPlayerTag[] tagPlaces, Sprite[] headerArt)
        {
            places = tagPlaces;
            headers = headerArt;
        }

        public int PlaceCount => places != null ? places.Length : 0;

        public void FitWall(float wallHeight)
        {
            float multiplier = WallDesignHeight / Mathf.Max(1f, wallHeight);
            foreach (var place in places) if (place != null) place.ScaleCorners(multiplier);
        }

        // Adds places until there are `needed`, two at a time (one each side of the plank). Returns the new places' objects
        // (the Editor records them for Undo); empty when the row already had enough or has no place to copy.
        public List<GameObject> EnsurePlaces(int needed)
        {
            var added = new List<GameObject>();
            if (places == null || places.Length >= needed || places.Length < 2) return added;
            foreach (var place in places) if (place == null) return added;

            int half = places.Length / 2;
            var left = new List<WallPlayerTag>();
            var right = new List<WallPlayerTag>();
            for (int i = 0; i < places.Length; i++) (i < half ? left : right).Add(places[i]);
            float leftOuter = Centre(left[0]), leftInner = Centre(left[left.Count - 1]);
            float rightInner = Centre(right[0]), rightOuter = Centre(right[right.Count - 1]);

            while (left.Count + right.Count < needed)
            {
                bool toLeft = left.Count <= right.Count;
                var source = toLeft ? left[left.Count - 1] : right[0];
                var copy = Instantiate(source, source.transform.parent, false);
                copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
                added.Add(copy.gameObject);
                if (toLeft) left.Add(copy);
                else right.Insert(0, copy);
            }

            Spread(left, leftOuter, leftInner);
            Spread(right, rightInner, rightOuter);
            places = new WallPlayerTag[left.Count + right.Count];
            left.CopyTo(places, 0);
            right.CopyTo(places, left.Count);
            for (int i = 0; i < places.Length; i++) places[i].name = "Place " + (i + 1);
            count = -1;
            return added;
        }

        // A place's centre across the wall, as the middle of its anchors (the places sit at 0 offset across).
        static float Centre(WallPlayerTag place)
        {
            var rect = (RectTransform)place.transform;
            return (rect.anchorMin.x + rect.anchorMax.x) * .5f;
        }

        // Moves the places to even steps from `from` to `to`, each keeping its own width and height.
        static void Spread(List<WallPlayerTag> side, float from, float to)
        {
            for (int i = 0; i < side.Count; i++)
            {
                float target = side.Count == 1 ? from : Mathf.Lerp(from, to, i / (side.Count - 1f));
                var rect = (RectTransform)side[i].transform;
                float shift = target - Centre(side[i]);
                rect.anchorMin += new Vector2(shift, 0f);
                rect.anchorMax += new Vector2(shift, 0f);
            }
        }

        public void SetCount(int players)
        {
            EnsurePlaces(MostPlayers);
            players = Mathf.Clamp(players, 1, places.Length);
            if (players == count && placeOfPlayer.Length == places.Length) return;
            count = players;

            if (placeOfPlayer.Length != places.Length) placeOfPlayer = new int[places.Length];
            int half = places.Length / 2, left = Mathf.Min(half, (players + 1) / 2);
            for (int i = 0; i < placeOfPlayer.Length; i++) placeOfPlayer[i] = -1;
            for (int i = 0; i < players; i++)
                placeOfPlayer[i] = i < left ? half - left + i : half + (i - left);
            for (int p = 0; p < places.Length; p++)
            {
                if (places[p] == null) continue;
                bool used = System.Array.IndexOf(placeOfPlayer, p) >= 0;
                places[p].gameObject.SetActive(used);
            }
        }

        // color is the player's colour: it tints the white header of a player the UI set has no drawn header for.
        public void SetPlayer(int index, string playerName, int score, string verdict, Color color)
        {
            if (index < 0 || index >= placeOfPlayer.Length || placeOfPlayer[index] < 0) return;
            var place = places[placeOfPlayer[index]];
            if (place == null) return;
            bool drawn = index < DrawnHeaders;
            var header = index < headers.Length && headers[index] != null ? headers[index] : drawn ? null : GameUiArt.SlicedSprite(WhiteHeaderArt, HeaderBorder);
            place.Show(header, drawn ? Color.white : color, playerName, score, verdict);
        }
    }
}
