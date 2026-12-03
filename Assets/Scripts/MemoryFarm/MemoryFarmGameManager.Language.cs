using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace Deepspace
{
    // The launcher's TH/EN switches the whole game, also in the middle of a round. Most lines are written again every frame
    // (UpdateHud); this writes again the ones that are set only once, when their screen opens. The words are in MemoryFarmText.
    public sealed partial class MemoryFarmGameManager
    {
        void OnEnable() => TutorialLanguage.Changed += RefreshLanguage;

        // Lifts a Thai tone mark above the vowel it shares a letter with ("ที่", "เสื้อ"); without these the two print on top of
        // each other. Texts made while playing get the same from TMP Settings, but texts saved in the scene keep their own list.
        void TurnOnThaiMarks()
        {
            foreach (var text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                text.fontFeatures = new List<OTL_FeatureTag> { OTL_FeatureTag.kern, OTL_FeatureTag.mark, OTL_FeatureTag.mkmk };
        }

        void StopFollowingLanguage() => TutorialLanguage.Changed -= RefreshLanguage;

        void RefreshLanguage()
        {
            if (question != null && (state == GameState.Question || state == GameState.Reveal)) WriteQuestionTexts();
            if (ruleWall != null && ruleWall.gameObject.activeSelf) WriteRuleTexts();
            if (miniWall != null && miniWall.gameObject.activeSelf) WriteMiniTexts();
            WriteStagePauseTitle();
            WriteResultTitle();
            if (gameStarted && state == GameState.Result) UpdateScorePanels(false);
        }

        void WriteStagePauseTitle()
        {
            var title = FindTMPIn(stagePausePanel, "Set clear title");
            if (title != null) title.text = MemoryFarmText.SetComplete;
        }

        void WriteResultTitle()
        {
            var title = FindTMPIn(resultPanel, "Result title");
            if (resultSkinned && title != null) title.text = MemoryFarmText.BestMemory;
        }
    }
}
