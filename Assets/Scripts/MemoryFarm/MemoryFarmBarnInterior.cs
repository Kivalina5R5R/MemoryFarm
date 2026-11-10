using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Deepspace
{
    // Takes the wall from the farm picture into the barn. The view travels down onto the dirt road, follows its bend up to the
    // barn's doorway while the wall turns white, holds there for a moment, and the room comes up out of the white. The room sits
    // right in front of the farm backdrop. Above it come the farmer's window, then the two doors, then the play UI, so a farmer
    // passes behind the doors and the doors never cover the UI. Room and doors always appear together, under the white.
    public sealed class MemoryFarmBarnInterior : MonoBehaviour
    {
        const string ArtFolder = "MemoryFarm/Background/";
        const float WallPictureWidth = 8192f;

        // The camera's way along the road on the farm picture: where the view's middle is (fractions with y = 0 at the bottom) and,
        // as z, how far it is zoomed in. It keeps looking ahead at the horizon and the barn, swinging left with the road and
        // back to the right round its bend, until the doorway fills the view.
        static readonly Vector3[] RoadRoute =
        {
            new(.5f, .5f, 1f),
            new(.43f, .40f, 1.45f),
            new(.46f, .33f, 2.1f),
            new(.54f, .30f, 3f),
            new(.601f, .287f, 4.5f),
        };

        const float RoadSeconds = 3.2f;
        // The white starts rising this long before the view has reached the doorway.
        const float WhiteRiseSeconds = .8f;
        const float WhiteHoldSeconds = .35f;
        const float WhiteFadeSeconds = .9f;
        static readonly Rect WholePicture = new(0f, 0f, 1f, 1f);

        RawImage farmPicture, room, leftDoor, rightDoor, whiteout;
        Texture2D barnRoom, barnLeftDoor, barnRightDoor;
        Coroutine entrance;

        // Adds it to host, or returns null when a picture or a wall panel is missing and the game then stays outside the barn.
        // uiPanel holds the play UI and, until now, farmerPanel; farmerPanel is the panel with the walking farmer's window.
        public static MemoryFarmBarnInterior Install(GameObject host, RectTransform wall, RawImage farmPicture, RectTransform uiPanel, RectTransform farmerPanel)
        {
            var roomArt = Resources.Load<Texture2D>(ArtFolder + "BGWall_BarnInside");
            var leftArt = Resources.Load<Texture2D>(ArtFolder + "BGWall_BarnDoorLeft");
            var rightArt = Resources.Load<Texture2D>(ArtFolder + "BGWall_BarnDoorRight");
            if (roomArt == null || leftArt == null || rightArt == null || wall == null || farmPicture == null || uiPanel == null || uiPanel.parent == null || farmerPanel == null)
            {
                Debug.LogWarning("[MemoryFarm] The barn interior is missing a picture or a wall panel; the game stays outside.", host);
                return null;
            }

            var interior = host.AddComponent<MemoryFarmBarnInterior>();
            interior.farmPicture = farmPicture;
            interior.Build(roomArt, leftArt, rightArt, uiPanel, farmerPanel, wall);
            return interior;
        }

        void Build(Texture2D roomArt, Texture2D leftArt, Texture2D rightArt, RectTransform uiPanel, RectTransform farmerPanel, RectTransform wall)
        {
            // The farmer's window leaves the UI panel and goes just below it, so the doors fit between the farmer and the UI:
            // a farmer passes behind the doors, and the doors never cover the UI. Its picture is empty when nobody walks.
            farmerPanel.SetParent(uiPanel.parent, false);
            farmerPanel.SetSiblingIndex(uiPanel.GetSiblingIndex());
            UiThemeKit.Stretch(farmerPanel, 0);

            barnRoom = roomArt;
            barnLeftDoor = leftArt;
            barnRightDoor = rightArt;
            var pictureParent = (RectTransform)farmPicture.transform.parent;
            var roomRect = UiThemeKit.Child(pictureParent, "Barn Inside");
            roomRect.SetSiblingIndex(farmPicture.transform.GetSiblingIndex() + 1);
            UiThemeKit.Stretch(roomRect, 0);
            room = Picture(roomRect, roomArt);

            leftDoor = Door(farmerPanel, "Barn Door Left", leftArt, 0f, leftArt.width / WallPictureWidth);
            rightDoor = Door(farmerPanel, "Barn Door Right", rightArt, 1f - rightArt.width / WallPictureWidth, 1f);

            var whiteRect = UiThemeKit.Child(wall, "Barn Whiteout");
            UiThemeKit.Stretch(whiteRect, 0);
            whiteout = Picture(whiteRect, null);
            whiteout.gameObject.SetActive(false);
            SetInsideVisible(false);
        }

        static RawImage Door(RectTransform farmerPanel, string name, Texture2D art, float left, float right)
        {
            var rect = UiThemeKit.Child((RectTransform)farmerPanel.parent, name);
            rect.SetSiblingIndex(farmerPanel.GetSiblingIndex() + 1);
            UiThemeKit.Place(rect, left, 0f, right, 1f);
            return Picture(rect, art);
        }

        static RawImage Picture(RectTransform rect, Texture2D art)
        {
            if (!rect.TryGetComponent(out RawImage image)) image = rect.gameObject.AddComponent<RawImage>();
            image.texture = art;
            image.raycastTarget = false;
            return image;
        }

        // Plays the way in, then calls arrived. ShowOutside cancels it, and arrived is then never called.
        public void PlayEntrance(Action arrived)
        {
            ShowOutside();
            entrance = StartCoroutine(Enter(arrived));
        }

        // Back to the plain farm picture at once.
        public void ShowOutside()
        {
            if (entrance != null) StopCoroutine(entrance);
            entrance = null;
            farmPicture.uvRect = WholePicture;
            whiteout.gameObject.SetActive(false);
            SetInsideVisible(false);
            ShowPlace(barnRoom, barnLeftDoor, barnRightDoor);
        }

        // Replaces the room and what stands in front of the farmers at each side. Each side piece is cut out, so a farmer shows
        // through its gaps, and it takes the width its picture has on the wall.
        public void ShowPlace(Texture2D placeArt, Texture2D leftArt, Texture2D rightArt)
        {
            room.texture = placeArt;
            leftDoor.texture = leftArt;
            rightDoor.texture = rightArt;
            UiThemeKit.Place(leftDoor.rectTransform, 0f, 0f, leftArt.width / WallPictureWidth, 1f);
            UiThemeKit.Place(rightDoor.rectTransform, 1f - rightArt.width / WallPictureWidth, 0f, 1f, 1f);
        }

        IEnumerator Enter(Action arrived)
        {
            SetWhite(0f);
            whiteout.gameObject.SetActive(true);
            whiteout.rectTransform.SetAsLastSibling();

            float whiteRisesFrom = RoadSeconds - WhiteRiseSeconds;
            for (float time = 0f; time < RoadSeconds; time += Time.unscaledDeltaTime)
            {
                FollowRoad(EaseInAndOut(time / RoadSeconds));
                float rise = Mathf.Clamp01((time - whiteRisesFrom) / WhiteRiseSeconds);
                SetWhite(rise * rise);
                yield return null;
            }

            // Everything changes behind the white.
            SetWhite(1f);
            farmPicture.uvRect = WholePicture;
            SetInsideVisible(true);
            yield return new WaitForSecondsRealtime(WhiteHoldSeconds);

            for (float time = 0f; time < WhiteFadeSeconds; time += Time.unscaledDeltaTime)
            {
                SetWhite(1f - Mathf.SmoothStep(0f, 1f, time / WhiteFadeSeconds));
                yield return null;
            }

            whiteout.gameObject.SetActive(false);
            entrance = null;
            arrived?.Invoke();
        }

        // Starts and stops with no jolt in speed or acceleration.
        static float EaseInAndOut(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        // Puts the view at amount (0-1) along a smooth curve through the route's points. The zoom is blended as a logarithm,
        // so closing in feels even all the way.
        void FollowRoad(float amount)
        {
            float along = amount * (RoadRoute.Length - 1);
            int segment = Mathf.Min(Mathf.FloorToInt(along), RoadRoute.Length - 2);
            Vector3 place = CurveThrough(RouteStop(segment - 1), RouteStop(segment), RouteStop(segment + 1), RouteStop(segment + 2), along - segment);

            float size = Mathf.Exp(-place.z);
            float x = Mathf.Clamp(place.x - size * .5f, 0f, 1f - size);
            float y = Mathf.Clamp(place.y - size * .5f, 0f, 1f - size);
            farmPicture.uvRect = new Rect(x, y, size, size);
        }

        // The route point at index, held at the first and last, with its zoom as a logarithm.
        static Vector3 RouteStop(int index)
        {
            Vector3 stop = RoadRoute[Mathf.Clamp(index, 0, RoadRoute.Length - 1)];
            stop.z = Mathf.Log(stop.z);
            return stop;
        }

        // A Catmull-Rom curve: passes through b at t = 0 and c at t = 1, steered by the points on either side.
        static Vector3 CurveThrough(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3);
        }

        void SetWhite(float alpha)
        {
            whiteout.color = new Color(1f, 1f, 1f, alpha);
        }

        void SetInsideVisible(bool visible)
        {
            room.gameObject.SetActive(visible);
            leftDoor.gameObject.SetActive(visible);
            rightDoor.gameObject.SetActive(visible);
        }
    }
}
