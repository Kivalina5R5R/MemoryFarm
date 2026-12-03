using UnityEngine;

namespace Deepspace
{
    // The floor's picture for each set (บาส 2026-11-11): the meadow on the menu, player select and set 1, then the ground in
    // front of the wall's place - the garden, mill, sunflower field and festival. The pictures
    // are Resources/MemoryFarm/Background/Sets/Floor_<place>.png; a set whose picture is missing keeps the floor it has.
    // The meadow's grass pieces (FloorScatter) only show on the meadow, since they are drawn for that grass.
    public sealed class MemoryFarmFloorScenery
    {
        const string ArtFolder = "MemoryFarm/Background/Sets/Floor_";
        const string FloorName = "Meadow";

        readonly RectTransform playArea;

        // playArea holds the "Meadow" floor picture; it is looked up when used, since an unbaked scene builds it later.
        public MemoryFarmFloorScenery(RectTransform playArea)
        {
            this.playArea = playArea;
        }

        RectTransform Floor => playArea != null ? playArea.Find(FloorName) as RectTransform : null;

        public void ShowMeadow()
        {
            var floor = Floor;
            if (floor == null) return;
            FarmPicture.ShowFloor(floor);
            SetMeadowPieces(floor, true);
        }

        // place is a name from MemoryFarmSetScenery.PlaceName, so the floor always matches the wall.
        public void ShowPlace(string place)
        {
            var floor = Floor;
            if (floor == null) return;
            var picture = Resources.Load<Texture2D>(ArtFolder + place);
            if (picture == null) return;
            FarmPicture.ShowFloor(floor, picture);
            SetMeadowPieces(floor, false);
        }

        static void SetMeadowPieces(RectTransform floor, bool shown)
        {
            var scatter = floor.GetComponentInChildren<FloorScatter>(true);
            if (scatter != null && scatter.gameObject != floor.gameObject) scatter.gameObject.SetActive(shown);
        }
    }
}
