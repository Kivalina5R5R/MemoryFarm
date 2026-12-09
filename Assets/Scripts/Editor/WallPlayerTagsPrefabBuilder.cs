using Deepspace;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Fortal.Editor
{
    // 2026-12-01 "ทำเป็น prefab ให้ปรับขนาดและตำแหน่งต่างๆได้": builds the wall's player tag row as a prefab,
    // Assets/Resources/MemoryFarm/WallPlayerTags.prefab, from the Memory Farm UI set (GameUi/Player_*, GameUi/ScoreBox), laid
    // out like the mock-up GamePlayEX. It builds itself once, the first time the scripts load and the prefab is missing; after
    // that the prefab is yours to move and resize. Tools > Memory Farm > Rebuild Wall Player Tags makes a fresh one (it
    // replaces your changes).
    // It also puts a copy of the prefab on the wall in the open Memory Farm scene (once, when the scene has none), so the
    // tags can be moved and resized right on the wall in the Scene view; the game uses that copy as it is. Tools > Memory
    // Farm > Put Wall Player Tags In Scene adds it again if it was deleted. Save the scene to keep it.
    [InitializeOnLoad]
    public static class WallPlayerTagsPrefabBuilder
    {
        const string PrefabPath = "Assets/Resources/MemoryFarm/WallPlayerTags.prefab";
        const string ArtFolder = "Assets/ART/Resources/MemoryFarm/GameUi/";
        const string FontPath = "Assets/Fonts/Outfit/Outfit Black SDF.asset";
        // Players 7-8 (2026-12-08) have no drawn header: they get the white one, tinted with their colour at runtime.
        static readonly string[] HeaderArt = { "Player_Red", "Player_Blue", "Player_Yellow", "Player_Green", "Player_Purple", "Player_Pink", "Player_White", "Player_White" };
        // Tag centres across the wall, left to right (four each side of the plank); the tags' height band; one tag's width
        // (wall fractions).
        static readonly float[] Centres = { .066f, .148f, .229f, .311f, .689f, .771f, .852f, .934f };
        const float Bottom = .79f, Top = .965f, Width = .062f;
        static readonly Color Ink = new Color32(0x1E, 0x14, 0x0D, 0xFF);

        static WallPlayerTagsPrefabBuilder()
        {
            EditorApplication.delayCall += BuildIfMissing;
        }

        static void BuildIfMissing()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) Build();
            if (!SessionState.GetBool(PlacedKey, false)) { SessionState.SetBool(PlacedKey, true); PlaceInScene(false); }
        }

        const string PlacedKey = "MemoryFarm.WallPlayerTags.Placed";

        [MenuItem("Tools/Memory Farm/Put Wall Player Tags In Scene")]
        static void PlaceInSceneFromMenu() => PlaceInScene(true);

        // A copy of the prefab on the wall HUD of the open scene, unless one is there already.
        static void PlaceInScene(bool tell)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var hud = Object.FindFirstObjectByType<MemoryFarmPrototypeHud>(FindObjectsInactive.Include);
            var wall = hud != null ? hud.WallRoot : null;
            if (wall == null)
            {
                if (tell) Debug.LogWarning("[Memory Farm] Open the MemoryFarm scene with its baked wall HUD first.");
                return;
            }
            if (wall.GetComponentInChildren<WallPlayerTags>(true) != null)
            {
                if (tell) Debug.Log("[Memory Farm] The wall already has its player tags.", wall);
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return;

            var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wall);
            copy.name = "Wall Player Tags";
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.SetAsLastSibling();
            // The corners at the wall's own scale (the art is drawn for a 2160 px tall wall).
            copy.GetComponent<WallPlayerTags>().FitWall(wall.rect.height);
            EditorSceneManager.MarkSceneDirty(copy.scene);
            Selection.activeGameObject = copy;
            Debug.Log("[Memory Farm] Wall Player Tags is on the wall now: move and resize its places in the Scene view, then save the scene.", copy);
        }

        [MenuItem("Tools/Memory Farm/Rebuild Wall Player Tags")]
        static void Rebuild()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null &&
                !EditorUtility.DisplayDialog("Rebuild Wall Player Tags", "This replaces the prefab and any changes made to it.", "Rebuild", "Cancel"))
                return;
            Build();
        }

        static void Build()
        {
            var headers = new Sprite[HeaderArt.Length];
            for (int i = 0; i < HeaderArt.Length; i++) headers[i] = SlicedSprite(HeaderArt[i], new Vector4(70, 70, 70, 70));
            var box = SlicedSprite("ScoreBox", new Vector4(110, 110, 110, 110));
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

            var root = new GameObject("WallPlayerTags", typeof(RectTransform));
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = Vector2.zero; rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            // Laid out for the 8192 x 2160 wall, so the prefab opens at the wall's shape.
            rootRect.sizeDelta = Vector2.zero;

            var places = new WallPlayerTag[Centres.Length];
            for (int i = 0; i < Centres.Length; i++)
                places[i] = Place(rootRect, i, headers[i], box, font);

            root.AddComponent<WallPlayerTags>().Wire(places, headers);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[Memory Farm] Built {PrefabPath}: move and resize the eight tag places there.");
        }

        static WallPlayerTag Place(RectTransform parent, int index, Sprite header, Sprite box, TMP_FontAsset font)
        {
            var place = Rect(parent, $"Place {index + 1}", Centres[index] - Width * .5f, Bottom, Centres[index] + Width * .5f, Top);
            var boxImage = Sliced(place, "Score Box", box, .1f, 0f, .9f, .7f);
            var headerImage = Sliced(place, "Header", header, 0f, .58f, 1f, 1f);
            var name = Label(place, "Name", font, Color.white, .07f, .61f, .93f, .97f);
            name.text = $"PLAYER {index + 1}";
            var score = Label(place, "Score", font, Ink, .15f, .04f, .85f, .56f);
            score.text = "25";
            var verdict = Label(place, "Verdict", font, new Color32(0x6B, 0x92, 0x5C, 0xFF), -.2f, -.3f, 1.2f, -.02f);
            verdict.text = "";
            var tag = place.gameObject.AddComponent<WallPlayerTag>();
            tag.Wire(headerImage, boxImage, name, score, verdict);
            return tag;
        }

        static RectTransform Rect(RectTransform parent, string name, float left, float bottom, float right, float top)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Image Sliced(RectTransform parent, string name, Sprite sprite, float left, float bottom, float right, float top)
        {
            var image = Rect(parent, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Label(RectTransform parent, string name, TMP_FontAsset font, Color color, float left, float bottom, float right, float top)
        {
            var text = Rect(parent, name, left, bottom, right, top).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.UpperCase;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMin = 8f;
            text.fontSizeMax = 400f;
            text.raycastTarget = false;
            return text;
        }

        // The picture imported as a sprite with its corners marked, so it stretches without bending them.
        static Sprite SlicedSprite(string art, Vector4 border)
        {
            string path = ArtFolder + art + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
