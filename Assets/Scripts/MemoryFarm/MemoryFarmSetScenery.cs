using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // Moves the wall to a new place when a set begins: the wall goes white, the picture changes behind the white, and the new
    // place comes up out of it. A scene whose picture is missing is skipped, so the game simply stays where it is.
    public sealed class MemoryFarmSetScenery : MonoBehaviour
    {
        const string ArtFolder = "MemoryFarm/Background/Sets/";
        const int Barn = -1;
        const float WhiteRiseSeconds = .5f;
        const float WhiteHoldSeconds = .25f;
        const float WhiteFadeSeconds = .7f;

        // Sets 2, 3, 4 and 5. Set 1 is the barn, and sets past the last name stay in the last scene.
        // The FINAL ROUND set always takes the last scene, the festival, however few sets the game has.
        static readonly string[] SceneNames = { "Garden", "Mill", "Sunflower", "Festival" };

        sealed class Scene
        {
            public Scene(Texture2D room, Texture2D leftSide, Texture2D rightSide)
            {
                Room = room;
                LeftSide = leftSide;
                RightSide = rightSide;
            }

            public Texture2D Room { get; }
            public Texture2D LeftSide { get; }
            public Texture2D RightSide { get; }
        }

        Scene[] scenes;
        MemoryFarmBarnInterior interior;
        RawImage whiteout;
        int shownScene = Barn;
        int finalSet;
        Coroutine change;

        // Adds it to host, or returns null when the barn or the wall is missing and every set then stays in the barn.
        // finalSet is the FINAL ROUND set's number, 0 when there is none.
        public static MemoryFarmSetScenery Install(GameObject host, MemoryFarmBarnInterior interior, RectTransform wall, int finalSet)
        {
            if (interior == null || wall == null) return null;

            var scenery = host.AddComponent<MemoryFarmSetScenery>();
            scenery.interior = interior;
            scenery.finalSet = finalSet;
            scenery.whiteout = NewWhiteout(wall);
            scenery.scenes = LoadScenes();
            return scenery;
        }

        static RawImage NewWhiteout(RectTransform wall)
        {
            var rect = UiThemeKit.Child(wall, "Scene Whiteout");
            UiThemeKit.Stretch(rect, 0);
            if (!rect.TryGetComponent(out RawImage image)) image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.gameObject.SetActive(false);
            return image;
        }

        static Scene[] LoadScenes()
        {
            var loaded = new Scene[SceneNames.Length];
            for (int i = 0; i < loaded.Length; i++) loaded[i] = LoadScene(SceneNames[i]);
            return loaded;
        }

        // Null when any of the scene's pictures is missing.
        static Scene LoadScene(string name)
        {
            var room = Resources.Load<Texture2D>(ArtFolder + "Wall_" + name);
            var left = Resources.Load<Texture2D>(ArtFolder + "DoorLeft_" + name);
            var right = Resources.Load<Texture2D>(ArtFolder + "DoorRight_" + name);
            return room == null || left == null || right == null ? null : new Scene(room, left, right);
        }

        int SceneFor(int set)
        {
            if (set <= 1) return Barn;
            int last = SceneNames.Length - 1;
            return finalSet > 0 && set >= finalSet ? last : Mathf.Min(set - 2, last);
        }

        // The name of the place a set takes place in: "Barn" for set 1, then the scene names.
        public string PlaceName(int set)
        {
            int scene = SceneFor(set);
            return scene == Barn ? "Barn" : SceneNames[scene];
        }

        // True when the given set takes place somewhere other than what is showing now.
        public bool ChangeDue(int set)
        {
            int wanted = SceneFor(set);
            return wanted != shownScene && wanted != Barn && scenes[wanted] != null;
        }

        // Plays the change to the given set's scene, then calls arrived. hidden is called while the wall is fully white, for
        // anything else that should change unseen with it (the floor). Cancel stops it, and arrived is then never called.
        public void Play(int set, Action arrived, Action hidden = null)
        {
            if (change != null) StopCoroutine(change);
            change = StartCoroutine(ChangeTo(SceneFor(set), arrived, hidden));
        }

        // Stops any change and forgets the scene, ready for a new game. MemoryFarmBarnInterior puts the barn's own pictures back.
        public void Cancel()
        {
            if (change != null) StopCoroutine(change);
            change = null;
            whiteout.gameObject.SetActive(false);
            shownScene = Barn;
        }

        IEnumerator ChangeTo(int sceneIndex, Action arrived, Action hidden)
        {
            SetWhite(0f);
            whiteout.gameObject.SetActive(true);
            whiteout.rectTransform.SetAsLastSibling();

            for (float time = 0f; time < WhiteRiseSeconds; time += Time.unscaledDeltaTime)
            {
                SetWhite(Mathf.SmoothStep(0f, 1f, time / WhiteRiseSeconds));
                yield return null;
            }

            SetWhite(1f);
            Scene scene = scenes[sceneIndex];
            interior.ShowPlace(scene.Room, scene.LeftSide, scene.RightSide);
            shownScene = sceneIndex;
            hidden?.Invoke();
            yield return new WaitForSecondsRealtime(WhiteHoldSeconds);

            for (float time = 0f; time < WhiteFadeSeconds; time += Time.unscaledDeltaTime)
            {
                SetWhite(1f - Mathf.SmoothStep(0f, 1f, time / WhiteFadeSeconds));
                yield return null;
            }

            whiteout.gameObject.SetActive(false);
            change = null;
            arrived?.Invoke();
        }

        void SetWhite(float alpha)
        {
            whiteout.color = new Color(1f, 1f, 1f, alpha);
        }
    }
}
