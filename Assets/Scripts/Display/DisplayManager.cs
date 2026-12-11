using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fortal.Display
{
    // Routes the installation outputs: the LED floor and the wall. In the Editor, and in a build with
    // no startup monitor, Display 1 (the main window) is the floor and Display 2 the wall. In a build
    // with a 1920x1080 startup monitor that is the Windows main display, the main window goes there
    // instead: it is the window that flashes white while the game loads, so the flash lands on that
    // screen, which then stays black under the admin menu, and the floor and the wall open as their
    // own outputs. The touch kiosk is retired: its camera and canvases stay wired for their settings
    // but are switched off and never drawn, and no window opens on its monitor.
    [DefaultExecutionOrder(-200)]
    public sealed class DisplayManager : MonoBehaviour
    {
        [Header("Retired - Kiosk (kept for its settings, never shown)")]
        [SerializeField] private Camera kioskCamera;
        [SerializeField] private Canvas[] kioskCanvases;
        [SerializeField] private Vector2Int kioskDisplayResolution = new Vector2Int(1080, 1920);
        [SerializeField] private string kioskMonitorName = "";

        [Header("Display 2 - Wall")]
        [SerializeField] private Camera sideCamera;
        [SerializeField] private Canvas[] sideCanvases;

        [Header("Display 1 - LED Floor (main window)")]
        [SerializeField] private Camera floorCamera;
        [SerializeField] private Canvas[] floorCanvases;

        [Header("Options")]
        // Activates the wall output on startup.
        [SerializeField] private bool activateSecondDisplayOnAwake = true;
        [SerializeField] private bool applyPaperArenaResolutionsInStandalone = true;
        // In a build, move the main window to the floor monitor and send the wall to the monitor
        // whose shape matches its resolution.
        [SerializeField] private bool placeOutputsOnMatchingMonitors = true;
        // Optional part of the floor monitor name as printed in Player.log. Leave empty to pick the
        // monitor whose shape matches floorDisplayResolution.
        [SerializeField] private string floorMonitorName = "";
        [SerializeField] private Vector2Int sideDisplayResolution = new Vector2Int(8192, 2160);
        [SerializeField] private Vector2Int floorDisplayResolution = new Vector2Int(2944, 1408);
        // บาส 2026-12-11 "จอพื้นไม่เต็ม มีขอบดำ": the floor is drawn at its monitor's own size and the floor picture is
        // stretched over all of it (the same fix as Deepspace / Boss Slayer / VolleyBall, 2026-12-09). Off = the old way:
        // drawn at floorDisplayResolution and fitted inside the monitor with black bars when the shapes differ.
        [SerializeField] private bool fillFloorMonitor = true;
        [SerializeField, Min(30)] private int refreshRate = 60;
        [SerializeField] private Color sideDisplayBackground = new Color(0.025f, 0.035f, 0.055f, 1f);

        [Header("Startup Monitor (white flash + admin menu)")]
        // The monitor that takes the main window (and its white loading flash) in a build. Matched by
        // shape; with no such monitor connected, the floor stays the main window as before.
        [SerializeField] private bool useStartupMonitor = true;
        [SerializeField] private Vector2Int startupDisplayResolution = new Vector2Int(1920, 1080);
        [SerializeField] private Color startupDisplayBackground = Color.black;

        public Vector2Int SideDisplayResolution => sideDisplayResolution;
        public Vector2Int FloorDisplayResolution => floorDisplayResolution;

        private int floorOutputWidth;
        private int floorOutputHeight;
        private int wallDisplayIndex = DisplayOutput.WallDisplayIndex;
        private int floorDisplayIndex = DisplayOutput.FloorDisplayIndex;
        // Clears the startup screen to its background; nothing in the scene is drawn there.
        private Camera startupCamera;
        // Where the admin menu draws: Display 3 in the Editor, the startup monitor (the main window) in a
        // build that has one, and otherwise a display that is never opened, so it stays hidden.
        private int adminDisplayIndex = DisplayOutput.RetiredKioskDisplayIndex;

        // A monitor counts as the startup monitor only this close to its aspect ratio.
        private const float StartupAspectTolerance = 0.05f;

        public int AdminDisplayIndex => adminDisplayIndex;
        // The Unity displays the floor and the wall draw on now. A build with a startup monitor moves them off
        // Display 1 and 2 a few frames after it opens.
        public int FloorDisplayIndex => floorDisplayIndex;
        public int WallDisplayIndex => wallDisplayIndex;

        private void Awake()
        {
            RetireKiosk();
            ConfigureOutputs();
            // The Editor previews the startup screen and its admin menu on Display 3.
            if (Application.isEditor) CreateStartupCamera(DisplayOutput.RetiredKioskDisplayIndex);

            if (placeOutputsOnMatchingMonitors && !Application.isEditor)
            {
                StartCoroutine(PlaceOutputsOnMatchingMonitors());
                return;
            }

            ApplyFloorResolution();

            if (activateSecondDisplayOnAwake)
            {
                ActivateDisplays();
            }
        }

        // The kiosk's camera and canvases stay in the scene with their settings but draw nothing.
        private void RetireKiosk()
        {
            if (kioskCamera != null) kioskCamera.enabled = false;
            if (kioskCanvases == null) return;

            foreach (Canvas canvas in kioskCanvases)
            {
                if (canvas != null) canvas.enabled = false;
            }
        }

        private IEnumerator PlaceOutputsOnMatchingMonitors()
        {
            // The window is not ready to move during the first Awake.
            yield return null;

            var layout = new List<DisplayInfo>();
            Screen.GetDisplayLayout(layout);
            for (int i = 0; i < layout.Count; i++)
            {
                Debug.Log($"[DisplayManager] Monitor {i}: \"{layout[i].name}\" {layout[i].width}x{layout[i].height}, " +
                    $"workArea={layout[i].workArea}", this);
            }

            // Unity numbers its displays once, when the game opens: display 0 is the monitor it opened on,
            // and moving the main window later does not renumber them. So the startup screen can only be
            // the monitor the game opened on (the Windows main display), and that monitor is never the
            // floor, even when the floor monitor has the same shape.
            int openedOn = FindMonitor(layout, Screen.mainWindowDisplayInfo);
            int startupMonitor = useStartupMonitor && openedOn >= 0 && IsStartupShaped(layout[openedOn]) ? openedOn : -1;
            int floorMonitor = FindFloorMonitor(layout, startupMonitor);
            int floorOutput = floorMonitor >= 0 ? FindOutputBySize(layout[floorMonitor]) : -1;
            if (useStartupMonitor && startupMonitor < 0)
            {
                Debug.LogWarning("[DisplayManager] The game did not open on a 1920x1080 monitor, so the floor is " +
                    "the main window. Set the 1920x1080 monitor as the Windows main display to open on it.", this);
            }
            // 2026-12-09, from BossSlayer: Unity opens on the monitor it saved when it last quit, not on the Windows main
            // display, so once it has quit on the floor it keeps opening there. Then the game starts itself again on the
            // PC monitor, once.
            int pcMonitor = useStartupMonitor && startupMonitor < 0 && floorMonitor >= 0
                ? FindStartupShapedMonitor(layout, floorMonitor) : -1;
            if (pcMonitor >= 0 && TryRelaunchOnMonitor(pcMonitor)) yield break;
            if (startupMonitor >= 0 && floorOutput < 1)
            {
                Debug.LogWarning("[DisplayManager] No other output matches the floor monitor, so the floor stays " +
                    "the main window.", this);
                startupMonitor = -1;
                floorMonitor = FindFloorMonitor(layout, -1);
            }
            bool floorIsMain = startupMonitor < 0;
            // If the game still opened on the floor, the PC monitor is an output of its own and takes the admin menu.
            int adminOutput = floorIsMain && pcMonitor >= 0 ? FindOutputBySize(layout[pcMonitor]) : -1;
            int mainMonitor = floorIsMain ? floorMonitor : startupMonitor;
            if (mainMonitor >= 0 && !layout[mainMonitor].Equals(Screen.mainWindowDisplayInfo))
            {
                DisplayInfo target = layout[mainMonitor];
                string role = floorIsMain ? "floor" : "startup";
                Debug.Log($"[DisplayManager] Moving main window to {role} monitor {mainMonitor} \"{target.name}\"", this);

                // Moving a fullscreen window is unreliable, so move it as a window and go fullscreen afterwards.
                if (Screen.fullScreenMode != FullScreenMode.Windowed)
                {
                    Screen.fullScreenMode = FullScreenMode.Windowed;
                    yield return null;
                }
                yield return Screen.MoveMainWindowTo(target, Vector2Int.zero);
                yield return null;
            }

            if (floorIsMain) ApplyFloorResolution();
            else ApplyStartupResolution();
            yield return null;
            Debug.Log($"[DisplayManager] Main window ({(floorIsMain ? "floor" : "startup")}) is on " +
                $"\"{Screen.mainWindowDisplayInfo.name}\"", this);

            if (!floorIsMain) adminDisplayIndex = DisplayOutput.FloorDisplayIndex;
            else if (adminOutput >= 1) adminDisplayIndex = adminOutput;
            FindOutputs(floorIsMain, floorOutput);
            // Before ConfigureOutputs: the cameras must still be on the old numbers to be matched.
            RetargetScene();
            ConfigureOutputs();
            if (!floorIsMain || adminOutput >= 1) CreateStartupCamera(adminDisplayIndex);

            if (activateSecondDisplayOnAwake)
            {
                ActivateDisplays();
            }

            StartCoroutine(KeepGameWindowsOnTop());
        }

        private void ApplyFloorResolution()
        {
            if (!applyPaperArenaResolutionsInStandalone || Application.isEditor) return;
            // The floor is the main window here, so its monitor is the one the main window is on.
            DisplayInfo monitor = Screen.mainWindowDisplayInfo;
            Vector2Int size = FloorOutputSize(monitor.width, monitor.height);
            Screen.SetResolution(size.x, size.y, FullScreenMode.FullScreenWindow, TargetRefreshRate);
        }

        // The size the floor output is drawn at: its monitor's own size, so Windows has nothing to fit inside the
        // monitor with black bars. floorDisplayResolution when the monitor's size is unknown or the fill is off.
        private Vector2Int FloorOutputSize(int monitorWidth, int monitorHeight)
        {
            return fillFloorMonitor && monitorWidth > 0 && monitorHeight > 0
                ? new Vector2Int(monitorWidth, monitorHeight)
                : floorDisplayResolution;
        }

        private void ApplyStartupResolution()
        {
            if (!applyPaperArenaResolutionsInStandalone || Application.isEditor) return;
            Screen.SetResolution(startupDisplayResolution.x, startupDisplayResolution.y,
                FullScreenMode.FullScreenWindow, TargetRefreshRate);
        }

        // Starts the game again with Unity's -monitor option (1-based, the same order as Screen.GetDisplayLayout)
        // and quits this copy. Never when this copy was itself started with -monitor, so it cannot loop.
        private bool TryRelaunchOnMonitor(int monitor)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            var passOn = new System.Text.StringBuilder();
            for (int i = 1; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-monitor", System.StringComparison.OrdinalIgnoreCase)) return false;
                passOn.Append(" \"").Append(args[i]).Append('"');
            }
            passOn.Append(" -monitor ").Append(monitor + 1);
            try
            {
                Debug.LogWarning($"[DisplayManager] Opened on the floor; starting again on PC monitor {monitor}", this);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(args[0], passOn.ToString().Trim())
                {
                    UseShellExecute = false,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(args[0])
                });
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[DisplayManager] Could not start again: {e.Message}", this);
                return false;
            }
            Application.Quit();
            return true;
        }

        // The first monitor shaped like the startup resolution, other than the excluded one (the floor), or -1.
        private int FindStartupShapedMonitor(List<DisplayInfo> layout, int excluded)
        {
            for (int i = 0; i < layout.Count; i++)
            {
                if (i != excluded && IsStartupShaped(layout[i])) return i;
            }
            return -1;
        }

        // True when the monitor is shaped like the startup resolution.
        private bool IsStartupShaped(DisplayInfo monitor)
        {
            if (startupDisplayResolution.x <= 0 || startupDisplayResolution.y <= 0) return false;
            if (monitor.width <= 0 || monitor.height <= 0) return false;
            float wanted = (float)startupDisplayResolution.x / startupDisplayResolution.y;
            return Mathf.Abs((float)monitor.width / monitor.height - wanted) <= StartupAspectTolerance;
        }

        // The layout entry for this monitor, or -1.
        private static int FindMonitor(List<DisplayInfo> layout, DisplayInfo monitor)
        {
            for (int i = 0; i < layout.Count; i++)
            {
                if (layout[i].Equals(monitor)) return i;
            }
            return -1;
        }

        // The startup screen shows only its background and the admin menu; nothing in the scene is
        // drawn there. In a build it is the main window, Unity display 0.
        private void CreateStartupCamera(int displayIndex)
        {
            if (startupCamera != null) return;
            var cameraObject = new GameObject("Startup Display Camera");
            cameraObject.transform.SetParent(transform, false);
            startupCamera = cameraObject.AddComponent<Camera>();
            startupCamera.cullingMask = 0;
            startupCamera.clearFlags = CameraClearFlags.SolidColor;
            startupCamera.backgroundColor = startupDisplayBackground;
            startupCamera.depth = -100f;
            startupCamera.targetDisplay = displayIndex;
        }

        private RefreshRate TargetRefreshRate => new RefreshRate
        {
            numerator = (uint)refreshRate,
            denominator = 1u
        };

        // New display windows appear a few frames after activation, and the launcher may still hold focus.
        private IEnumerator KeepGameWindowsOnTop()
        {
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                GameWindowsOnTop.Apply();
            }
        }

        // By name when floorMonitorName is set, otherwise the monitor shaped most like the floor.
        // The excluded monitor (the startup screen, or -1 for none) is never picked.
        private int FindFloorMonitor(List<DisplayInfo> layout, int excluded)
        {
            if (!string.IsNullOrWhiteSpace(floorMonitorName))
            {
                for (int i = 0; i < layout.Count; i++)
                {
                    if (i == excluded) continue;
                    if (layout[i].name != null &&
                        layout[i].name.IndexOf(floorMonitorName.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return i;
                    }
                }
                Debug.LogWarning($"[DisplayManager] No monitor name contains \"{floorMonitorName}\"; matching by shape", this);
            }

            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < layout.Count; i++)
            {
                if (i == excluded) continue;
                float score = MatchScore(layout[i].width, layout[i].height, floorDisplayResolution);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        // Display.displays[0] is the main window. When it is the floor, the wall takes the other output
        // closest to its shape, so a still-connected kiosk monitor is passed over; when it is the startup
        // monitor, the floor takes the output the same size as its monitor and the wall the closest of the rest.
        private void FindOutputs(bool floorIsMain, int floorOutput)
        {
            var displays = UnityEngine.Display.displays;
            for (int i = 0; i < displays.Length; i++)
            {
                Debug.Log($"[DisplayManager] Unity display {i}: {displays[i].systemWidth}x{displays[i].systemHeight}", this);
            }

            floorDisplayIndex = floorIsMain ? DisplayOutput.FloorDisplayIndex : floorOutput;
            wallDisplayIndex = FindOutput(sideDisplayResolution, floorDisplayIndex, adminDisplayIndex);
        }

        // 2026-12-09, from BossSlayer: the game's own cameras and canvases (the FloorDisplay canvas is not in
        // floorCanvases, and ArcadeJuice's reward overlays copy their area canvas's display) are aimed at the floor's or
        // the wall's display by number. Once a build has moved those outputs, each one still on the old number is sent
        // to the new one; later ones read DisplayOutput.Floor / Wall or copy an existing canvas.
        private void RetargetScene()
        {
            int oldFloor = DisplayOutput.Floor, oldWall = DisplayOutput.Wall;
            int newFloor = floorDisplayIndex, newWall = WallIndex;
            DisplayOutput.Set(newFloor, newWall);
            if (oldFloor == newFloor && oldWall == newWall) return;

            int moved = 0;
            foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (camera.gameObject.scene != gameObject.scene || camera == startupCamera) continue;
                if (Retarget(camera.targetDisplay, oldFloor, newFloor, oldWall, newWall, out int target))
                {
                    camera.targetDisplay = target;
                    moved++;
                }
            }
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.gameObject.scene != gameObject.scene || !canvas.isRootCanvas) continue;
                if (Retarget(canvas.targetDisplay, oldFloor, newFloor, oldWall, newWall, out int target))
                {
                    canvas.targetDisplay = target;
                    moved++;
                }
            }
            Debug.Log($"[DisplayManager] Floor display {oldFloor} -> {newFloor}, wall display {oldWall} -> {newWall}: " +
                $"{moved} cameras and canvases followed", this);
        }

        // True, with the new number, when display was the old floor's or the old wall's.
        private static bool Retarget(int display, int oldFloor, int newFloor, int oldWall, int newWall, out int target)
        {
            target = display == oldFloor ? newFloor : display == oldWall ? newWall : display;
            return target != display;
        }

        // The Unity display, other than the main window, whose monitor has exactly this monitor's size,
        // or -1 when there is none.
        private static int FindOutputBySize(DisplayInfo monitor)
        {
            var displays = UnityEngine.Display.displays;
            for (int i = 1; i < displays.Length; i++)
            {
                if (displays[i].systemWidth == monitor.width && displays[i].systemHeight == monitor.height) return i;
            }
            return -1;
        }

        // The output shaped most like resolution, skipping the main window and the ones already taken.
        private static int FindOutput(Vector2Int resolution, int taken, int alsoTaken = -1)
        {
            var displays = UnityEngine.Display.displays;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 1; i < displays.Length; i++)
            {
                if (i == taken || i == alsoTaken) continue;
                float score = MatchScore(displays[i].systemWidth, displays[i].systemHeight, resolution);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }

        // Lower is better. Aspect ratio decides the role; exact size only breaks ties.
        private static float MatchScore(int width, int height, Vector2Int resolution)
        {
            if (width <= 0 || height <= 0 || resolution.x <= 0 || resolution.y <= 0) return float.MaxValue;
            float aspectDifference = Mathf.Abs((float)width / height - (float)resolution.x / resolution.y);
            float sizeDifference = Mathf.Abs(width - resolution.x) + Mathf.Abs(height - resolution.y);
            return aspectDifference * 100000f + sizeDifference;
        }

        // Resolution changes complete after the current frame. Fit again when the floor output changes.
        private void LateUpdate()
        {
            if (Application.isEditor || !applyPaperArenaResolutionsInStandalone || floorCamera == null) return;
            if (floorDisplayIndex >= UnityEngine.Display.displays.Length) return;
            UnityEngine.Display floor = UnityEngine.Display.displays[floorDisplayIndex];
            int width = floor.renderingWidth;
            int height = floor.renderingHeight;
            if (width <= 0 || height <= 0 || floorDisplayResolution.x <= 0 || floorDisplayResolution.y <= 0) return;
            float referenceAspect = (float)floorDisplayResolution.x / floorDisplayResolution.y;
            if (fillFloorMonitor) KeepFloorCamerasInShape(referenceAspect);
            if (width == floorOutputWidth && height == floorOutputHeight) return;
            floorOutputWidth = width;
            floorOutputHeight = height;

            float outputAspect = (float)width / height;
            Rect viewport = new Rect(0f, 0f, 1f, 1f);
            if (fillFloorMonitor)
            {
                // The whole output is used; the camera keeps the layout's shape, so the picture (and the players'
                // rings, which are world objects in it) is stretched over the monitor instead of boxed inside it.
            }
            else if (outputAspect > referenceAspect)
            {
                viewport.width = referenceAspect / outputAspect;
                viewport.x = (1f - viewport.width) * 0.5f;
            }
            else
            {
                viewport.height = outputAspect / referenceAspect;
                viewport.y = (1f - viewport.height) * 0.5f;
            }
            floorCamera.rect = viewport;
            floorCamera.aspect = referenceAspect;
            Debug.Log($"[DisplayManager] Floor requested={floorDisplayResolution.x}x{floorDisplayResolution.y}, " +
                $"rendering={width}x{height}, monitor={floor.systemWidth}x{floor.systemHeight}, " +
                $"display={floorDisplayIndex}, displays={UnityEngine.Display.displays.Length}, viewport={viewport}", this);
        }

        private float nextFloorShapeCheck;

        // Every camera that draws straight onto the floor output keeps the floor layout's shape, also one made later
        // (an effect's overlay camera). Cameras that draw into a texture are left alone.
        private void KeepFloorCamerasInShape(float referenceAspect)
        {
            if (Time.unscaledTime < nextFloorShapeCheck) return;
            nextFloorShapeCheck = Time.unscaledTime + 0.5f;
            foreach (Camera camera in Camera.allCameras)
            {
                if (camera == startupCamera || camera.targetTexture != null || camera.targetDisplay != floorDisplayIndex) continue;
                if (Mathf.Abs(camera.aspect - referenceAspect) > 0.0005f) camera.aspect = referenceAspect;
            }
        }

        [ContextMenu("Configure Camera And Canvas Outputs")]
        public void ConfigureOutputs()
        {
            // A build may move the floor and the wall to whichever Unity displays match their monitors.
            if (floorCamera != null)
            {
                floorCamera.targetDisplay = floorDisplayIndex;
            }

            if (sideCamera != null)
            {
                sideCamera.targetDisplay = WallIndex;
                sideCamera.clearFlags = CameraClearFlags.SolidColor;
                sideCamera.backgroundColor = sideDisplayBackground;
            }

            // The retired kiosk is pointed at a display that is never activated, in case it is ever
            // switched back on by hand.
            if (kioskCamera != null)
            {
                kioskCamera.targetDisplay = DisplayOutput.RetiredKioskDisplayIndex;
            }

            SetCanvasDisplay(kioskCanvases, DisplayOutput.RetiredKioskDisplayIndex);
            // The kiosk's screen (its rain, its drops) never shows past the edge of the wall or the floor.
            HideFrom(sideCamera, kioskCanvases, sideCanvases);
            HideFrom(floorCamera, kioskCanvases, floorCanvases);
            SetCanvasDisplay(floorCanvases, floorDisplayIndex);
            SetCanvasDisplay(sideCanvases, WallIndex);
        }

        private int WallIndex => wallDisplayIndex >= 1 ? wallDisplayIndex : DisplayOutput.WallDisplayIndex;

        [ContextMenu("Activate Displays")]
        public void ActivateDisplays()
        {
            if (UnityEngine.Display.displays.Length < 2)
            {
                Debug.LogWarning("[DisplayManager] The OS reports only 1 display", this);
                return;
            }

            if (floorDisplayIndex != DisplayOutput.FloorDisplayIndex)
            {
                var outputs = UnityEngine.Display.displays;
                bool known = floorDisplayIndex >= 1 && floorDisplayIndex < outputs.Length;
                Vector2Int floorSize = known
                    ? FloorOutputSize(outputs[floorDisplayIndex].systemWidth, outputs[floorDisplayIndex].systemHeight)
                    : floorDisplayResolution;
                ActivateOutput(floorDisplayIndex, floorSize, "Floor");
            }
            ActivateOutput(wallDisplayIndex, sideDisplayResolution, "Wall");
            if (!Application.isEditor && adminDisplayIndex >= 1 && adminDisplayIndex != DisplayOutput.RetiredKioskDisplayIndex)
            {
                ActivateOutput(adminDisplayIndex, startupDisplayResolution, "Admin");
            }
        }

        private void ActivateOutput(int displayIndex, Vector2Int resolution, string role)
        {
            var displays = UnityEngine.Display.displays;
            if (displayIndex < 1 || displayIndex >= displays.Length)
            {
                Debug.LogWarning($"[DisplayManager] {role} output has no monitor (displays={displays.Length})", this);
                return;
            }

            if (applyPaperArenaResolutionsInStandalone && !Application.isEditor)
            {
                displays[displayIndex].Activate(resolution.x, resolution.y, TargetRefreshRate);
            }
            else
            {
                displays[displayIndex].Activate();
            }
            Debug.Log($"[DisplayManager] {role} output on Unity display {displayIndex} " +
                $"({displays[displayIndex].systemWidth}x{displays[displayIndex].systemHeight})", this);
        }

        // Takes the layers of hidden off what camera sees, keeping any layer one of its own canvases is on.
        private static void HideFrom(Camera camera, Canvas[] hidden, Canvas[] own)
        {
            if (camera == null || hidden == null)
            {
                return;
            }

            int keep = 0;
            if (own != null)
            {
                foreach (Canvas canvas in own)
                {
                    if (canvas != null) keep |= 1 << canvas.gameObject.layer;
                }
            }

            foreach (Canvas canvas in hidden)
            {
                if (canvas == null) continue;
                int layer = 1 << canvas.gameObject.layer;
                if ((keep & layer) == 0) camera.cullingMask &= ~layer;
            }
        }

        private static void SetCanvasDisplay(Canvas[] canvases, int displayIndex)
        {
            if (canvases == null)
            {
                return;
            }

            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null)
                {
                    canvases[i].targetDisplay = displayIndex;
                }
            }
        }
    }
}
