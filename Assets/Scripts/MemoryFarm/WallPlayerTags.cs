using UnityEngine;

namespace Deepspace
{
    // The row of player tags along the top of the wall (2026-12-01): the prefab Resources/MemoryFarm/WallPlayerTags, which
    // MemoryFarmPrototypeHud puts on the wall at start-up. Move and resize the six places in the prefab as you like.
    // The places run left to right across the wall: three left of the top plank, three right of it. Players fill them from
    // the middle out: half of them (rounded up) take the places just left of the plank, the rest the places just right of
    // it, so a small group sits around the plank; six players fill every place, Player 1 far left and Player 6 far right.
    public sealed class WallPlayerTags : MonoBehaviour
    {
        public const string ResourcePath = "MemoryFarm/WallPlayerTags";
        const float WallDesignHeight = 2160f;

        [Tooltip("The six places, left to right across the wall. The first half sits left of the plank, the rest right of it.")]
        [SerializeField] WallPlayerTag[] places = new WallPlayerTag[6];
        [Tooltip("The header for Player 1, 2, ... (their colours: red, blue, yellow, green, purple, pink).")]
        [SerializeField] Sprite[] headers = new Sprite[6];

        int count = -1;
        // The place each player is in now; -1 when that player is not playing.
        readonly int[] placeOfPlayer = { -1, -1, -1, -1, -1, -1 };

        // Set by the prefab builder in the Editor.
        public void Wire(WallPlayerTag[] tagPlaces, Sprite[] headerArt)
        {
            places = tagPlaces;
            headers = headerArt;
        }

        public void FitWall(float wallHeight)
        {
            float multiplier = WallDesignHeight / Mathf.Max(1f, wallHeight);
            foreach (var place in places) if (place != null) place.ScaleCorners(multiplier);
        }

        public void SetCount(int players)
        {
            players = Mathf.Clamp(players, 1, places.Length);
            if (players == count) return;
            count = players;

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

        public void SetPlayer(int index, string playerName, int score, string verdict)
        {
            if (index < 0 || index >= placeOfPlayer.Length || placeOfPlayer[index] < 0) return;
            var place = places[placeOfPlayer[index]];
            if (place == null) return;
            var header = index < headers.Length ? headers[index] : null;
            place.Show(header, playerName, score, verdict);
        }
    }
}
