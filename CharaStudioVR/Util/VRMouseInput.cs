using System.Runtime.InteropServices;
using VRGIN.Native;

namespace KK_VR.Util
{
    // One instance per logical button and input source.
    internal sealed class VRMouseInput
    {
        private const int SM_SWAPBUTTON = 23;
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private static readonly int[] held = new int[2];
        private readonly bool logicalRight;
        private int physicalButton = -1;

        public VRMouseInput(bool logicalRight)
        {
            this.logicalRight = logicalRight;
        }

        private int ResolveButton()
        {
            return logicalRight ^ (GetSystemMetrics(SM_SWAPBUTTON) != 0) ? 1 : 0;
        }

        private static void Send(int button, bool down)
        {
            MouseOperations.MouseEvent(button == 0
                ? (down ? WindowsInterop.MouseEventFlags.LeftDown : WindowsInterop.MouseEventFlags.LeftUp)
                : (down ? WindowsInterop.MouseEventFlags.RightDown : WindowsInterop.MouseEventFlags.RightUp));
        }

        // Unity main thread only. Retain the mapping until release.
        public void Down()
        {
            if (physicalButton >= 0) return;
            int button = ResolveButton();
            if (held[button] == 0) Send(button, true);
            held[button]++;
            physicalButton = button;
        }

        public void Up()
        {
            if (physicalButton < 0) return;
            int button = physicalButton;
            if (held[button] == 1) Send(button, false);
            held[button]--;
            physicalButton = -1;
        }

        public void Click()
        {
            if (physicalButton >= 0 || held[ResolveButton()] != 0) return;
            Down();
            Up();
        }
    }
}
