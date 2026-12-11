using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CapsLang
{
    internal static class Program
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int WM_INPUTLANGCHANGEREQUEST = 0x0050;
        private const int INPUTLANGCHANGE_FORWARD = 0x0002;

        private const int VK_CAPITAL = 0x14;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;

        private const uint LLKHF_INJECTED = 0x10;

        private static IntPtr _hookId = IntPtr.Zero;
        private static LowLevelKeyboardProc _proc = HookCallback;
        private static bool _capsDown = false;
        private static bool _swallowCaps = false;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "CapsLang_SingleInstance_Mutex_v1", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                _hookId = SetHook(_proc);
                if (_hookId == IntPtr.Zero)
                {
                    return;
                }

                Icon trayIconImg = CreateTrayIcon();
                NotifyIcon trayIcon = new NotifyIcon
                {
                    Icon = trayIconImg,
                    Visible = true,
                    Text = "CapsLang: CapsLock — раскладка, Shift+CapsLock — Caps"
                };

                ContextMenuStrip menu = new ContextMenuStrip();
                ToolStripMenuItem infoItem = new ToolStripMenuItem("CapsLock → смена раскладки") { Enabled = false };
                ToolStripMenuItem shiftItem = new ToolStripMenuItem("Shift+CapsLock → Caps Lock") { Enabled = false };
                ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
                exitItem.Click += (s, e) =>
                {
                    trayIcon.Visible = false;
                    Application.Exit();
                };

                menu.Items.Add(infoItem);
                menu.Items.Add(shiftItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(exitItem);
                trayIcon.ContextMenuStrip = menu;

                try
                {
                    Application.Run();
                }
                finally
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                    if (_hookId != IntPtr.Zero)
                    {
                        UnhookWindowsHookEx(_hookId);
                        _hookId = IntPtr.Zero;
                    }
                }
            }
        }

        private static Icon CreateTrayIcon()
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(0, 120, 212));
                using (Font font = new Font("Segoe UI", 8.5f, FontStyle.Bold, GraphicsUnit.Point))
                using (Brush brush = new SolidBrush(Color.White))
                {
                    StringFormat sf = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    g.DrawString("A", font, brush, new RectangleF(0, 0, 16, 16), sf);
                }
                IntPtr hIcon = bmp.GetHicon();
                Icon icon = (Icon)Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
                return icon;
            }
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private static bool IsKeyPressed(int vKey)
        {
            return (GetAsyncKeyState(vKey) & 0x8000) != 0;
        }

        private static void SwitchLayout()
        {
            IntPtr target = IntPtr.Zero;

            GUITHREADINFO gui = new GUITHREADINFO();
            gui.cbSize = Marshal.SizeOf(typeof(GUITHREADINFO));
            if (GetGUIThreadInfo(0, ref gui) && gui.hwndFocus != IntPtr.Zero)
            {
                target = gui.hwndFocus;
            }
            else
            {
                target = GetForegroundWindow();
            }

            if (target != IntPtr.Zero)
            {
                PostMessage(target, WM_INPUTLANGCHANGEREQUEST, (IntPtr)INPUTLANGCHANGE_FORWARD, IntPtr.Zero);
            }
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT kb = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));

                if (kb.vkCode == VK_CAPITAL && (kb.flags & LLKHF_INJECTED) == 0)
                {
                    int msg = wParam.ToInt32();

                    if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    {
                        bool anyModifier = IsKeyPressed(VK_SHIFT) ||
                                           IsKeyPressed(VK_CONTROL) ||
                                           IsKeyPressed(VK_MENU) ||
                                           IsKeyPressed(VK_LWIN) ||
                                           IsKeyPressed(VK_RWIN);

                        if (!anyModifier)
                        {
                            if (!_capsDown)
                            {
                                _capsDown = true;
                                _swallowCaps = true;
                                SwitchLayout();
                            }
                            return (IntPtr)1;
                        }
                        else
                        {
                            _swallowCaps = false;
                        }
                    }
                    else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                    {
                        _capsDown = false;
                        if (_swallowCaps)
                        {
                            _swallowCaps = false;
                            return (IntPtr)1;
                        }
                    }
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }
    }
}
