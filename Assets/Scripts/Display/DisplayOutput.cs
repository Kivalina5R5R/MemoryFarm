namespace Fortal.Display
{
    // Unity display slots for each installation role (Game view Display 1, 2).
    // Display 1 is the main window, on the LED floor; Display 2 is the wall.
    public static class DisplayOutput
    {
        public const int FloorDisplayIndex = 0;

        public const int WallDisplayIndex = 1;

        // The touch kiosk is retired; anything still aimed at it goes to Display 3, which is never activated.
        // The Editor previews the startup screen and its admin menu there.
        public const int RetiredKioskDisplayIndex = 2;

        // 2026-12-09, from BossSlayer: where the floor and the wall are drawn right now. A build with a 1920x1080
        // startup monitor keeps the main window (display 0) for that monitor and opens the floor and the wall as other
        // outputs (DisplayManager), so code that aims a camera or canvas by number reads these, not the constants.
        public static int Floor { get; private set; } = FloorDisplayIndex;
        public static int Wall { get; private set; } = WallDisplayIndex;

        public static void Set(int floor, int wall) { Floor = floor; Wall = wall; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Set(FloorDisplayIndex, WallDisplayIndex);
    }
}
