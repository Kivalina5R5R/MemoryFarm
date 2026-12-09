using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // One player tag on the wall (2026-12-01, prefab Resources/MemoryFarm/WallPlayerTags): the player-colour header with the
    // name, the cream score box, and the CORRECT / MISSED line under it. Its place and size are set in the prefab; the
    // game only fills it in. The score pops a little each time it goes up.
    public sealed class WallPlayerTag : MonoBehaviour
    {
        [SerializeField] Image header;
        [SerializeField] Image scoreBox;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] TMP_Text scoreLabel;
        [SerializeField] TMP_Text verdictLabel;

        const float PunchAmount = .3f;
        int shownScore = -1;
        float punchAge = 9f;

        // Set by the prefab builder in the Editor.
        public void Wire(Image headerImage, Image box, TMP_Text name, TMP_Text score, TMP_Text verdict)
        {
            header = headerImage;
            scoreBox = box;
            nameLabel = name;
            scoreLabel = score;
            verdictLabel = verdict;
        }

        // The sliced pictures' corners keep the same look on any wall size (the prefab is laid out for a 2160 px tall wall).
        public void ScaleCorners(float multiplier)
        {
            if (header != null) header.pixelsPerUnitMultiplier = multiplier;
            if (scoreBox != null) scoreBox.pixelsPerUnitMultiplier = multiplier;
        }

        // headerArt is the player's colour (headerTint is white for the drawn colours, the player's colour over the white
        // header for Players 7-8); verdict is "", "CORRECT", "INCORRECT" or "ABSENT".
        public void Show(Sprite headerArt, Color headerTint, string playerName, int score, string verdict)
        {
            if (header != null && headerArt != null && header.sprite != headerArt) header.sprite = headerArt;
            if (header != null) header.color = headerTint;
            if (nameLabel != null) nameLabel.text = playerName;
            if (scoreLabel != null) scoreLabel.text = score.ToString();
            if (verdictLabel != null)
            {
                bool right = verdict == "CORRECT", absent = verdict == "ABSENT";
                verdictLabel.text = string.IsNullOrEmpty(verdict) ? "" : right ? "CORRECT" : absent ? "ABSENT" : "MISSED";
                verdictLabel.color = right ? MemoryFarmTheme.Grass : absent ? MemoryFarmTheme.Faded : MemoryFarmTheme.Wrong;
            }
            if (shownScore >= 0 && score > shownScore) punchAge = 0f;
            shownScore = score;
        }

        void Update()
        {
            punchAge += Time.unscaledDeltaTime;
            if (scoreLabel != null) scoreLabel.transform.localScale = Vector3.one * UiThemeKit.Punch(punchAge, PunchAmount);
        }
    }
}
