using Deepspace;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Fortal.Editor
{
    // 2026-12-01 "ปรับให้เป็นแบบ place1 ทุกอัน": Tools > Memory Farm > Match Wall Player Tags To Place 1 makes Place 2-8 of the
    // wall's player tags (Wall Player Tags in the open scene) look like Place 1: the same size and height on the wall, and the
    // same layout and look for Header, Score Box, Name, Score and Verdict. Each place stays where it is across the wall, and
    // keeps its own header colour and name text. It can be undone (Ctrl+Z). It also runs once by itself in each Editor session
    // after it is added, so the first request needs no clicking; save the scene afterwards.
    [InitializeOnLoad]
    public static class WallPlayerTagsMatcher
    {
        const string RanKey = "MemoryFarm.WallPlayerTags.MatchedToPlace1.2";
        static readonly string[] Parts = { "Header", "Score Box", "Name", "Score", "Verdict" };

        static WallPlayerTagsMatcher()
        {
            EditorApplication.delayCall += RunOnce;
        }

        static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(RanKey, false)) return;
            SessionState.SetBool(RanKey, true);
            Match(false);
        }

        [MenuItem("Tools/Memory Farm/Match Wall Player Tags To Place 1")]
        static void MatchFromMenu() => Match(true);

        static void Match(bool tell)
        {
            var row = Object.FindFirstObjectByType<WallPlayerTags>(FindObjectsInactive.Include);
            var template = row != null ? row.transform.Find("Place 1") as RectTransform : null;
            if (template == null)
            {
                if (tell) Debug.LogWarning("[Memory Farm] No Wall Player Tags with a Place 1 in the open scene.");
                return;
            }
            var parent = (RectTransform)template.parent;
            int changed = 0;
            for (int i = 2; i <= row.PlaceCount; i++)
            {
                if (!(row.transform.Find("Place " + i) is RectTransform place)) continue;
                Undo.RecordObject(place, "Match Wall Player Tags To Place 1");
                MatchPlace(place, template, parent);
                foreach (var part in Parts) MatchPart(place.Find(part), template.Find(part));
                changed++;
            }
            EditorSceneManager.MarkSceneDirty(row.gameObject.scene);
            Debug.Log($"[Memory Farm] {changed} player tag places now match Place 1. Save the scene to keep it.", row);
        }

        // Same size and height as the template; the place's own centre across the wall is kept.
        static void MatchPlace(RectTransform place, RectTransform template, RectTransform parent)
        {
            Rect area = parent.rect;
            float centreX = Mathf.InverseLerp(area.xMin, area.xMax, PlaceCentre(place).x);
            place.pivot = template.pivot;
            place.localScale = template.localScale;
            place.localRotation = template.localRotation;
            place.anchorMin = new Vector2(centreX, template.anchorMin.y);
            place.anchorMax = new Vector2(centreX, template.anchorMax.y);
            float width = template.rect.width;
            place.offsetMin = new Vector2(-width * template.pivot.x, template.offsetMin.y);
            place.offsetMax = new Vector2(width * (1f - template.pivot.x), template.offsetMax.y);
        }

        // The place's centre in its parent's space.
        static Vector2 PlaceCentre(RectTransform place)
        {
            var r = place.rect;
            return (Vector2)place.localPosition + new Vector2(r.center.x, r.center.y);
        }

        static void MatchPart(Transform target, Transform source)
        {
            if (!(target is RectTransform to) || !(source is RectTransform from)) return;
            Undo.RecordObject(to, "Match Wall Player Tags To Place 1");
            to.anchorMin = from.anchorMin; to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.offsetMin = from.offsetMin; to.offsetMax = from.offsetMax;
            to.localScale = from.localScale; to.localRotation = from.localRotation;
            to.SetSiblingIndex(from.GetSiblingIndex());
            to.gameObject.SetActive(from.gameObject.activeSelf);

            if (to.TryGetComponent(out Image image) && from.TryGetComponent(out Image fromImage))
            {
                Undo.RecordObject(image, "Match Wall Player Tags To Place 1");
                var ownSprite = image.sprite;
                EditorUtility.CopySerialized(fromImage, image);
                // Each header keeps its player's colour.
                if (to.name == "Header") image.sprite = ownSprite;
            }
            if (to.TryGetComponent(out TMP_Text text) && from.TryGetComponent(out TMP_Text fromText))
            {
                Undo.RecordObject(text, "Match Wall Player Tags To Place 1");
                string ownText = text.text;
                EditorUtility.CopySerialized(fromText, text);
                text.text = ownText;
                text.SetAllDirty();
            }
        }
    }
}
