// DolfTask - a small mouse & keyboard macro recorder for Windows.
// Build: build.bat  (uses the .NET Framework 4 compiler that ships with Windows)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DolfTask
{
    #region Win32

    internal static class Native
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;

        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int WM_XBUTTONUP = 0x020C;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_MOUSEHWHEEL = 0x020E;

        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int WM_HOTKEY = 0x0312;

        public const uint LLMHF_INJECTED = 0x00000001;
        public const uint LLKHF_EXTENDED = 0x00000001;
        public const uint LLKHF_INJECTED = 0x00000010;

        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_XDOWN = 0x0080;
        public const uint MOUSEEVENTF_XUP = 0x0100;
        public const uint MOUSEEVENTF_WHEEL = 0x0800;
        public const uint MOUSEEVENTF_HWHEEL = 0x1000;
        public const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;
        public const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_SCANCODE = 0x0008;

        public const int SM_XVIRTUALSCREEN = 76;
        public const int SM_YVIRTUALSCREEN = 77;
        public const int SM_CXVIRTUALSCREEN = 78;
        public const int SM_CYVIRTUALSCREEN = 79;

        public const int MOD_ALT = 0x0001;
        public const int MOD_CONTROL = 0x0002;
        public const int MOD_SHIFT = 0x0004;

        // Tag placed on every event we synthesize, so the hooks can ignore them.
        public static readonly IntPtr SelfTag = new IntPtr(0x444F4C46); // 'DOLF'

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct INPUTUNION
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public const uint MAPVK_VK_TO_VSC = 0;

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessDPIAware();

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);
    }

    #endregion

    #region Macro model

    internal enum EvKind : byte
    {
        MouseMove = 0,   // a = x, b = y (virtual-desktop pixels)
        MouseButton = 1, // a = MOUSEEVENTF_* flag, b = mouseData (X button index)
        MouseWheel = 2,  // a = MOUSEEVENTF_WHEEL/HWHEEL, b = signed delta
        KeyDown = 3,     // a = vk, b = scan code, c = 1 if extended key
        KeyUp = 4
    }

    internal struct MacroEvent
    {
        public EvKind Kind;
        public int Delay; // milliseconds to wait before this event
        public int A, B, C;

        public MacroEvent(EvKind kind, int delay, int a, int b, int c)
        {
            Kind = kind; Delay = delay; A = a; B = b; C = c;
        }
    }

    internal static class MacroFile
    {
        private const uint Magic = 0x314B5444; // "DTK1"

        public static void Save(string path, List<MacroEvent> events)
        {
            using (var fs = File.Create(path))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(Magic);
                w.Write(events.Count);
                foreach (var e in events)
                {
                    w.Write((byte)e.Kind);
                    w.Write(e.Delay);
                    w.Write(e.A);
                    w.Write(e.B);
                    w.Write(e.C);
                }
            }
        }

        public static List<MacroEvent> Load(string path)
        {
            using (var fs = File.OpenRead(path))
            using (var r = new BinaryReader(fs))
            {
                if (r.ReadUInt32() != Magic)
                    throw new InvalidDataException("Not a DolfTask recording (.rec) file.");
                int count = r.ReadInt32();
                if (count < 0) throw new InvalidDataException("Corrupt recording file.");
                var list = new List<MacroEvent>(count);
                for (int i = 0; i < count; i++)
                {
                    var kind = (EvKind)r.ReadByte();
                    int delay = r.ReadInt32();
                    int a = r.ReadInt32();
                    int b = r.ReadInt32();
                    int c = r.ReadInt32();
                    list.Add(new MacroEvent(kind, delay, a, b, c));
                }
                return list;
            }
        }
    }

    #endregion

    #region Playback

    internal sealed class Player
    {
        private readonly List<MacroEvent> _events;
        private readonly int _repeat;      // 0 = until stopped
        private readonly double _speed;    // 0 = no delays at all
        private readonly bool _useScanCodes;
        private volatile bool _stop;
        private Thread _thread;
        private readonly HashSet<int> _keysDown = new HashSet<int>();

        public event Action<int> LoopStarted;  // 1-based iteration
        public event Action Finished;

        public Player(List<MacroEvent> events, int repeat, double speed, bool useScanCodes)
        {
            _events = events;
            _repeat = repeat;
            _speed = speed;
            _useScanCodes = useScanCodes;
        }

        public bool IsRunning { get { return _thread != null && _thread.IsAlive; } }

        public void Start()
        {
            _stop = false;
            _thread = new Thread(Run);
            _thread.IsBackground = true;
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();
        }

        public void Stop() { _stop = true; }

        private void Run()
        {
            Native.timeBeginPeriod(1);
            try
            {
                // Let the user finish releasing the mouse/key that triggered playback.
                PreciseSleep(250);

                for (int iteration = 1; !_stop && (_repeat == 0 || iteration <= _repeat); iteration++)
                {
                    var started = LoopStarted;
                    if (started != null) started(iteration);

                    foreach (var e in _events)
                    {
                        if (_stop) break;
                        if (_speed > 0 && e.Delay > 0) PreciseSleep(e.Delay / _speed);
                        if (_stop) break;
                        Send(e);
                    }
                }
            }
            finally
            {
                ReleaseHeldKeys();
                Native.timeEndPeriod(1);
                var done = Finished;
                if (done != null) done();
            }
        }

        private void Send(MacroEvent e)
        {
            switch (e.Kind)
            {
                case EvKind.MouseMove:
                    SendMouse(Native.MOUSEEVENTF_MOVE | Native.MOUSEEVENTF_ABSOLUTE | Native.MOUSEEVENTF_VIRTUALDESK,
                              0, e.A, e.B);
                    break;
                case EvKind.MouseButton:
                    // A move event is always recorded immediately before a click,
                    // so the button press only needs the flag and the X-button index.
                    SendMouse((uint)e.A, (uint)e.B, 0, 0, absolute: false);
                    break;
                case EvKind.MouseWheel:
                    SendMouse((uint)e.A, unchecked((uint)e.B), 0, 0, absolute: false);
                    break;
                case EvKind.KeyDown:
                    SendKey(e, false);
                    _keysDown.Add(e.A);
                    break;
                case EvKind.KeyUp:
                    SendKey(e, true);
                    _keysDown.Remove(e.A);
                    break;
            }
        }

        private static void SendMouse(uint flags, uint data, int x, int y, bool absolute = true)
        {
            var input = new Native.INPUT { type = Native.INPUT_MOUSE };
            input.u.mi = new Native.MOUSEINPUT
            {
                dx = absolute ? Normalize(x, Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN), Native.GetSystemMetrics(Native.SM_CXVIRTUALSCREEN)) : 0,
                dy = absolute ? Normalize(y, Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN), Native.GetSystemMetrics(Native.SM_CYVIRTUALSCREEN)) : 0,
                mouseData = data,
                dwFlags = flags,
                time = 0,
                dwExtraInfo = Native.SelfTag
            };
            Native.SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        private static int Normalize(int value, int origin, int size)
        {
            if (size <= 1) return 0;
            long n = ((long)(value - origin) * 65535) / (size - 1);
            if (n < 0) n = 0;
            if (n > 65535) n = 65535;
            return (int)n;
        }

        private void SendKey(MacroEvent e, bool up)
        {
            uint flags = 0;
            if (up) flags |= Native.KEYEVENTF_KEYUP;
            if (e.C != 0) flags |= Native.KEYEVENTF_EXTENDEDKEY;
            if (_useScanCodes && e.B != 0) flags |= Native.KEYEVENTF_SCANCODE;

            var input = new Native.INPUT { type = Native.INPUT_KEYBOARD };
            input.u.ki = new Native.KEYBDINPUT
            {
                wVk = (flags & Native.KEYEVENTF_SCANCODE) != 0 ? (ushort)0 : (ushort)e.A,
                wScan = (ushort)e.B,
                dwFlags = flags,
                time = 0,
                dwExtraInfo = Native.SelfTag
            };
            Native.SendInput(1, new[] { input }, Marshal.SizeOf(typeof(Native.INPUT)));
        }

        // If playback is aborted mid-macro, don't leave Ctrl/Alt/Shift/etc. stuck down.
        private void ReleaseHeldKeys()
        {
            foreach (int vk in new List<int>(_keysDown))
                SendKey(new MacroEvent(EvKind.KeyUp, 0, vk, 0, 0), true);
            _keysDown.Clear();
        }

        private void PreciseSleep(double ms)
        {
            if (ms <= 0) return;
            var sw = Stopwatch.StartNew();
            while (!_stop)
            {
                double remaining = ms - sw.Elapsed.TotalMilliseconds;
                if (remaining <= 0) break;
                if (remaining > 25) Thread.Sleep(10);
                else if (remaining > 2) Thread.Sleep(1);
                else Thread.SpinWait(100);
            }
        }
    }

    #endregion

    internal sealed class MainForm : Form
    {
        private const int HOTKEY_RECORD = 1;
        private const int HOTKEY_PLAY = 2;
        private const int VK_F9 = 0x78;
        private const int VK_F10 = 0x79;
        private const int VK_ESCAPE = 0x1B;

        private IntPtr _mouseHook, _keyboardHook;
        private Native.HookProc _mouseProc, _keyboardProc; // kept alive against the GC
        private readonly Stopwatch _clock = new Stopwatch();
        private long _lastEventTime;

        private List<MacroEvent> _events = new List<MacroEvent>();
        private bool _recording;
        private Player _player;
        private string _currentFile;
        private Point _lastRecordedPos = new Point(int.MinValue, int.MinValue);

        private Button _btnRecord, _btnPlay, _btnActions, _btnOpen, _btnSave;
        private bool _modalOpen;
        private NumericUpDown _numRepeat;
        private ComboBox _cboSpeed;
        private CheckBox _chkMoves, _chkTopMost, _chkScanCodes;
        private Label _lblStatus, _lblInfo;

        public MainForm()
        {
            BuildUi();
            InstallHooks();
            RegisterHotkeys();
            UpdateUi();
        }

        #region UI

        private void BuildUi()
        {
            Text = "DolfTask";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(414, 196);
            TopMost = true;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(246, 246, 248);

            _btnRecord = MakeButton("● Record", 10, 10, 84);
            _btnRecord.ForeColor = Color.FromArgb(178, 34, 34);
            _btnRecord.Click += (s, e) => ToggleRecord();

            _btnPlay = MakeButton("▶ Play", 100, 10, 72);
            _btnPlay.ForeColor = Color.FromArgb(20, 110, 40);
            _btnPlay.Click += (s, e) => TogglePlay();

            _btnActions = MakeButton("Actions…", 178, 10, 78);
            _btnActions.Click += (s, e) => EditActions();

            _btnOpen = MakeButton("Open…", 262, 10, 68);
            _btnOpen.Click += (s, e) => OpenFile();

            _btnSave = MakeButton("Save…", 336, 10, 68);
            _btnSave.Click += (s, e) => SaveFile();

            Controls.Add(new Label
            {
                Text = "Repeat",
                Location = new Point(12, 60),
                AutoSize = true
            });
            _numRepeat = new NumericUpDown
            {
                Location = new Point(62, 57),
                Width = 60,
                Minimum = 0,
                Maximum = 100000,
                Value = 1
            };
            Controls.Add(_numRepeat);
            Controls.Add(new Label { Text = "(0 = loop forever)", Location = new Point(126, 60), AutoSize = true, ForeColor = Color.Gray });

            Controls.Add(new Label { Text = "Speed", Location = new Point(12, 90), AutoSize = true });
            _cboSpeed = new ComboBox
            {
                Location = new Point(62, 87),
                Width = 70,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cboSpeed.Items.AddRange(new object[] { "0.5x", "1x", "2x", "4x", "Max" });
            _cboSpeed.SelectedIndex = 1;
            Controls.Add(_cboSpeed);

            _chkMoves = new CheckBox
            {
                Text = "Record mouse movement",
                Location = new Point(146, 88),
                AutoSize = true,
                Checked = true
            };
            Controls.Add(_chkMoves);

            _chkTopMost = new CheckBox
            {
                Text = "Always on top",
                Location = new Point(12, 116),
                AutoSize = true,
                Checked = true
            };
            _chkTopMost.CheckedChanged += (s, e) => TopMost = _chkTopMost.Checked;
            Controls.Add(_chkTopMost);

            _chkScanCodes = new CheckBox
            {
                Text = "Game mode (scan codes)",
                Location = new Point(146, 116),
                AutoSize = true
            };
            Controls.Add(_chkScanCodes);

            _lblInfo = new Label
            {
                Text = "F9 record  •  F10 play  •  Esc stops playback",
                Location = new Point(12, 144),
                AutoSize = true,
                ForeColor = Color.Gray
            };
            Controls.Add(_lblInfo);

            _lblStatus = new Label
            {
                Text = "Ready",
                Location = new Point(12, 166),
                Size = new Size(390, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            Controls.Add(_lblStatus);
        }

        private Button MakeButton(string text, int x, int y, int width)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 36),
                FlatStyle = FlatStyle.System
            };
            Controls.Add(b);
            return b;
        }

        private void UpdateUi()
        {
            bool playing = _player != null && _player.IsRunning;
            _btnRecord.Text = _recording ? "■ Stop" : "● Record";
            _btnPlay.Text = playing ? "■ Stop" : "▶ Play";
            bool idle = !_recording && !playing;
            _btnRecord.Enabled = !playing;
            _btnPlay.Enabled = !_recording && _events.Count > 0;
            _btnOpen.Enabled = idle;
            _btnSave.Enabled = idle && _events.Count > 0;
            _btnActions.Enabled = idle && _events.Count > 0;

            if (_recording) SetStatus("Recording… " + _events.Count + " events (F9 to stop)", Color.FromArgb(178, 34, 34));
            else if (playing) SetStatus("Playing…", Color.FromArgb(20, 110, 40));
            else if (_events.Count == 0) SetStatus("Ready — press F9 to record", Color.DimGray);
            else SetStatus(_events.Count + " events" + (_currentFile == null ? "" : "  —  " + Path.GetFileName(_currentFile)), Color.Black);
        }

        private void SetStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }

        #endregion

        #region Hooks / recording

        private void InstallHooks()
        {
            _mouseProc = MouseHookProc;
            _keyboardProc = KeyboardHookProc;
            IntPtr module = Native.GetModuleHandle(null);
            _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseProc, module, 0);
            _keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _keyboardProc, module, 0);
        }

        private void RegisterHotkeys()
        {
            bool a = Native.RegisterHotKey(Handle, HOTKEY_RECORD, 0, VK_F9);
            bool b = Native.RegisterHotKey(Handle, HOTKEY_PLAY, 0, VK_F10);
            if (!a || !b)
                _lblInfo.Text = "Hotkey in use by another app — use the buttons instead.";
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && !_modalOpen)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_RECORD) ToggleRecord();
                else if (id == HOTKEY_PLAY) TogglePlay();
            }
            base.WndProc(ref m);
        }

        private int NextDelay()
        {
            long now = _clock.ElapsedMilliseconds;
            int delay = (int)(now - _lastEventTime);
            _lastEventTime = now;
            return delay < 0 ? 0 : delay;
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _recording)
            {
                var data = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                bool injected = (data.flags & Native.LLMHF_INJECTED) != 0 || data.dwExtraInfo == Native.SelfTag;
                if (!injected) RecordMouse(wParam.ToInt32(), data);
            }
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void RecordMouse(int msg, Native.MSLLHOOKSTRUCT data)
        {
            int mouseData = unchecked((int)data.mouseData);
            short wheelDelta = (short)((mouseData >> 16) & 0xFFFF);
            int xButton = (mouseData >> 16) & 0xFFFF;

            switch (msg)
            {
                case Native.WM_MOUSEMOVE:
                    if (!_chkMoves.Checked) return;
                    AddMove(data.pt.x, data.pt.y);
                    return;

                case Native.WM_MOUSEWHEEL:
                    _events.Add(new MacroEvent(EvKind.MouseWheel, NextDelay(), (int)Native.MOUSEEVENTF_WHEEL, wheelDelta, 0));
                    return;
                case Native.WM_MOUSEHWHEEL:
                    _events.Add(new MacroEvent(EvKind.MouseWheel, NextDelay(), (int)Native.MOUSEEVENTF_HWHEEL, wheelDelta, 0));
                    return;
            }

            uint flag;
            uint extra = 0;
            switch (msg)
            {
                case Native.WM_LBUTTONDOWN: flag = Native.MOUSEEVENTF_LEFTDOWN; break;
                case Native.WM_LBUTTONUP: flag = Native.MOUSEEVENTF_LEFTUP; break;
                case Native.WM_RBUTTONDOWN: flag = Native.MOUSEEVENTF_RIGHTDOWN; break;
                case Native.WM_RBUTTONUP: flag = Native.MOUSEEVENTF_RIGHTUP; break;
                case Native.WM_MBUTTONDOWN: flag = Native.MOUSEEVENTF_MIDDLEDOWN; break;
                case Native.WM_MBUTTONUP: flag = Native.MOUSEEVENTF_MIDDLEUP; break;
                case Native.WM_XBUTTONDOWN: flag = Native.MOUSEEVENTF_XDOWN; extra = (uint)xButton; break;
                case Native.WM_XBUTTONUP: flag = Native.MOUSEEVENTF_XUP; extra = (uint)xButton; break;
                default: return;
            }

            // Always pin the click to the exact spot it happened, even if moves aren't recorded.
            if (_lastRecordedPos.X != data.pt.x || _lastRecordedPos.Y != data.pt.y)
                AddMove(data.pt.x, data.pt.y, force: true);

            _events.Add(new MacroEvent(EvKind.MouseButton, NextDelay(), (int)flag, (int)extra, 0));
        }

        private void AddMove(int x, int y, bool force = false)
        {
            if (!force && _lastRecordedPos.X == x && _lastRecordedPos.Y == y) return;

            // Collapse a burst of moves into one event so recordings stay small.
            int count = _events.Count;
            if (!force && count > 0 && _events[count - 1].Kind == EvKind.MouseMove)
            {
                long sinceLast = _clock.ElapsedMilliseconds - _lastEventTime;
                if (sinceLast < 8)
                {
                    var prev = _events[count - 1];
                    prev.A = x; prev.B = y;
                    _events[count - 1] = prev;
                    _lastRecordedPos = new Point(x, y);
                    return;
                }
            }

            _events.Add(new MacroEvent(EvKind.MouseMove, NextDelay(), x, y, 0));
            _lastRecordedPos = new Point(x, y);
        }

        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var data = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                bool injected = (data.flags & Native.LLKHF_INJECTED) != 0 || data.dwExtraInfo == Native.SelfTag;
                int msg = wParam.ToInt32();
                bool isDown = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;

                // A real Escape keypress aborts playback.
                if (!injected && isDown && data.vkCode == VK_ESCAPE && _player != null && _player.IsRunning)
                {
                    BeginInvoke((Action)StopPlayback);
                }
                else if (_recording && !injected && data.vkCode != VK_F9 && data.vkCode != VK_F10)
                {
                    bool extended = (data.flags & Native.LLKHF_EXTENDED) != 0;
                    _events.Add(new MacroEvent(
                        isDown ? EvKind.KeyDown : EvKind.KeyUp,
                        NextDelay(),
                        (int)data.vkCode,
                        (int)data.scanCode,
                        extended ? 1 : 0));
                }
            }
            return Native.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        #endregion

        #region Actions

        private void ToggleRecord()
        {
            if (_player != null && _player.IsRunning) return;

            if (_recording)
            {
                _recording = false;
                _clock.Stop();
                TrimTrailingMoves();
            }
            else
            {
                _events = new List<MacroEvent>();
                _currentFile = null;
                _lastRecordedPos = new Point(int.MinValue, int.MinValue);
                _lastEventTime = 0;
                _clock.Restart();
                _recording = true;
            }
            UpdateUi();
        }

        // The mouse travel back to the Stop button isn't part of the macro.
        private void TrimTrailingMoves()
        {
            while (_events.Count > 0 && _events[_events.Count - 1].Kind == EvKind.MouseMove)
                _events.RemoveAt(_events.Count - 1);
        }

        private void TogglePlay()
        {
            if (_recording) return;

            if (_player != null && _player.IsRunning)
            {
                StopPlayback();
                return;
            }
            if (_events.Count == 0) return;

            double speed;
            switch (_cboSpeed.SelectedIndex)
            {
                case 0: speed = 0.5; break;
                case 2: speed = 2; break;
                case 3: speed = 4; break;
                case 4: speed = 0; break; // no delays
                default: speed = 1; break;
            }

            _player = new Player(_events, (int)_numRepeat.Value, speed, _chkScanCodes.Checked);
            _player.LoopStarted += i => BeginInvoke((Action)(() =>
                SetStatus("Playing… pass " + i + (_numRepeat.Value == 0 ? "" : " of " + _numRepeat.Value) + "   (Esc to stop)",
                          Color.FromArgb(20, 110, 40))));
            _player.Finished += () => BeginInvoke((Action)(() => UpdateUi()));
            _player.Start();
            UpdateUi();
        }

        private void StopPlayback()
        {
            if (_player != null) _player.Stop();
            UpdateUi();
        }

        private void EditActions()
        {
            if (_recording || (_player != null && _player.IsRunning) || _events.Count == 0) return;

            _modalOpen = true;
            try
            {
                using (var dlg = new ActionsForm(new List<MacroEvent>(_events)))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        _events = dlg.EditedEvents;
                }
            }
            finally { _modalOpen = false; }

            UpdateUi();
        }

        private void OpenFile()
        {
            _modalOpen = true;
            try { OpenFileCore(); }
            finally { _modalOpen = false; }
        }

        private void OpenFileCore()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "DolfTask recording (*.rec)|*.rec|All files (*.*)|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _events = MacroFile.Load(dlg.FileName);
                    _currentFile = dlg.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Open failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                UpdateUi();
            }
        }

        private void SaveFile()
        {
            _modalOpen = true;
            try { SaveFileCore(); }
            finally { _modalOpen = false; }
        }

        private void SaveFileCore()
        {
            if (_events.Count == 0) return;
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "DolfTask recording (*.rec)|*.rec";
                dlg.DefaultExt = "rec";
                dlg.FileName = _currentFile != null ? Path.GetFileName(_currentFile) : "macro.rec";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    MacroFile.Save(dlg.FileName, _events);
                    _currentFile = dlg.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                UpdateUi();
            }
        }

        #endregion

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_player != null) _player.Stop();
            Native.UnregisterHotKey(Handle, HOTKEY_RECORD);
            Native.UnregisterHotKey(Handle, HOTKEY_PLAY);
            if (_mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(_mouseHook);
            if (_keyboardHook != IntPtr.Zero) Native.UnhookWindowsHookEx(_keyboardHook);
            base.OnFormClosing(e);
        }
    }

    #region Actions editor

    // Translates between MacroEvents and the human-readable rows shown in the editor.
    internal static class ActionNames
    {
        public const string Move = "Mouse Move";
        public const string Wheel = "Wheel";
        public const string HWheel = "Wheel (horiz)";
        public const string KeyDown = "Key Down";
        public const string KeyUp = "Key Up";

        public static readonly string[] All =
        {
            Move,
            "Left Down", "Left Up",
            "Right Down", "Right Up",
            "Middle Down", "Middle Up",
            "X1 Down", "X1 Up",
            "X2 Down", "X2 Up",
            Wheel, HWheel,
            KeyDown, KeyUp
        };

        public static string Of(MacroEvent e)
        {
            switch (e.Kind)
            {
                case EvKind.MouseMove: return Move;
                case EvKind.KeyDown: return KeyDown;
                case EvKind.KeyUp: return KeyUp;
                case EvKind.MouseWheel:
                    return (uint)e.A == Native.MOUSEEVENTF_HWHEEL ? HWheel : Wheel;
                case EvKind.MouseButton:
                    switch ((uint)e.A)
                    {
                        case Native.MOUSEEVENTF_LEFTDOWN: return "Left Down";
                        case Native.MOUSEEVENTF_LEFTUP: return "Left Up";
                        case Native.MOUSEEVENTF_RIGHTDOWN: return "Right Down";
                        case Native.MOUSEEVENTF_RIGHTUP: return "Right Up";
                        case Native.MOUSEEVENTF_MIDDLEDOWN: return "Middle Down";
                        case Native.MOUSEEVENTF_MIDDLEUP: return "Middle Up";
                        case Native.MOUSEEVENTF_XDOWN: return e.B == 2 ? "X2 Down" : "X1 Down";
                        case Native.MOUSEEVENTF_XUP: return e.B == 2 ? "X2 Up" : "X1 Up";
                    }
                    break;
            }
            return Move;
        }

        // Sets Kind/A/B on the event to match the chosen action name.
        public static void Apply(ref MacroEvent e, string name)
        {
            switch (name)
            {
                case Move: e.Kind = EvKind.MouseMove; break;
                case KeyDown: e.Kind = EvKind.KeyDown; break;
                case KeyUp: e.Kind = EvKind.KeyUp; break;
                case Wheel: e.Kind = EvKind.MouseWheel; e.A = (int)Native.MOUSEEVENTF_WHEEL; break;
                case HWheel: e.Kind = EvKind.MouseWheel; e.A = (int)Native.MOUSEEVENTF_HWHEEL; break;
                default:
                    e.Kind = EvKind.MouseButton;
                    e.B = 0;
                    switch (name)
                    {
                        case "Left Down": e.A = (int)Native.MOUSEEVENTF_LEFTDOWN; break;
                        case "Left Up": e.A = (int)Native.MOUSEEVENTF_LEFTUP; break;
                        case "Right Down": e.A = (int)Native.MOUSEEVENTF_RIGHTDOWN; break;
                        case "Right Up": e.A = (int)Native.MOUSEEVENTF_RIGHTUP; break;
                        case "Middle Down": e.A = (int)Native.MOUSEEVENTF_MIDDLEDOWN; break;
                        case "Middle Up": e.A = (int)Native.MOUSEEVENTF_MIDDLEUP; break;
                        case "X1 Down": e.A = (int)Native.MOUSEEVENTF_XDOWN; e.B = 1; break;
                        case "X2 Down": e.A = (int)Native.MOUSEEVENTF_XDOWN; e.B = 2; break;
                        case "X1 Up": e.A = (int)Native.MOUSEEVENTF_XUP; e.B = 1; break;
                        case "X2 Up": e.A = (int)Native.MOUSEEVENTF_XUP; e.B = 2; break;
                    }
                    break;
            }
        }

        public static bool IsMove(string n) { return n == Move; }
        public static bool IsKey(string n) { return n == KeyDown || n == KeyUp; }
        public static bool IsWheel(string n) { return n == Wheel || n == HWheel; }
    }

    internal static class KeyInfo
    {
        private static readonly int[] ExtendedVks =
        {
            0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, // PgUp/PgDn/End/Home/arrows
            0x2D, 0x2E,                                     // Insert, Delete
            0x90, 0x6F,                                     // NumLock, Divide
            0xA3, 0xA5, 0x5B, 0x5C, 0x5D                    // RCtrl, RAlt, LWin, RWin, Apps
        };

        public static bool IsExtended(int vk)
        {
            foreach (int v in ExtendedVks) if (v == vk) return true;
            return false;
        }

        public static int ScanCode(int vk)
        {
            return (int)Native.MapVirtualKey((uint)vk, Native.MAPVK_VK_TO_VSC);
        }

        public static string Name(int vk)
        {
            if (vk <= 0 || vk > 255) return vk.ToString();
            return ((Keys)vk).ToString();
        }

        public static int Parse(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            try { return (int)(Keys)Enum.Parse(typeof(Keys), name, true); }
            catch
            {
                int n;
                return int.TryParse(name, out n) ? n : 0;
            }
        }

        // Every single-byte virtual key, for the drop-down.
        public static List<string> AllNames()
        {
            var names = new List<string>();
            foreach (string n in Enum.GetNames(typeof(Keys)))
            {
                int v = (int)(Keys)Enum.Parse(typeof(Keys), n);
                if (v > 0 && v <= 255) names.Add(n);
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            names.Insert(0, "");
            return names;
        }
    }

    internal sealed class ActionsForm : Form
    {
        private static readonly Color DisabledBack = Color.FromArgb(245, 245, 247);
        private static readonly Color EdgeColor = Color.FromArgb(20, 90, 170);

        private readonly DataGridView _grid = new DataGridView();
        private Font _edgeFont;
        private DataGridViewComboBoxColumn _colKey;
        private Label _lblSummary;
        private bool _loading;

        /// <summary>The edited list, valid once the dialog returns OK.</summary>
        public List<MacroEvent> EditedEvents { get; private set; }

        public ActionsForm(List<MacroEvent> events)
        {
            EditedEvents = events;
            BuildUi();
            LoadRows(events);
            UpdateSummary();
        }

        private void BuildUi()
        {
            Text = "DolfTask — Actions";
            ClientSize = new Size(700, 440);
            MinimumSize = new Size(600, 320);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(246, 246, 248);
            _edgeFont = new Font(Font, FontStyle.Bold);
            FormClosed += (s, e) => { if (_edgeFont != null) _edgeFont.Dispose(); };

            _grid.Location = new Point(10, 10);
            _grid.Size = new Size(ClientSize.Width - 20, ClientSize.Height - 92);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.FixedSingle;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            AddTextColumn("idx", "#", 76, readOnly: true);
            var colAct = new DataGridViewComboBoxColumn
            {
                Name = "act",
                HeaderText = "Action",
                Width = 118,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colAct.Items.AddRange(ActionNames.All);
            _grid.Columns.Add(colAct);

            AddTextColumn("x", "X", 64, false);
            AddTextColumn("y", "Y", 64, false);

            _colKey = new DataGridViewComboBoxColumn
            {
                Name = "key",
                HeaderText = "Key",
                Width = 130,
                FlatStyle = FlatStyle.Flat,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            _colKey.Items.AddRange(KeyInfo.AllNames().ToArray());
            _grid.Columns.Add(_colKey);

            AddTextColumn("wheel", "Wheel", 64, false);
            AddTextColumn("wait", "Wait (ms)", 76, false);

            _grid.CellValueChanged += Grid_CellValueChanged;
            _grid.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (_grid.IsCurrentCellDirty)
                    _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grid.DataError += (s, e) => { e.ThrowException = false; };
            _grid.UserDeletedRow += (s, e) => { Renumber(); UpdateSummary(); };
            Controls.Add(_grid);

            int y = ClientSize.Height - 72;
            AddButton("Insert", 10, y, 70, (s, e) => InsertRow()).Anchor = BottomLeft;
            AddButton("Delete", 86, y, 70, (s, e) => DeleteRows()).Anchor = BottomLeft;
            AddButton("▲", 162, y, 38, (s, e) => MoveRow(-1)).Anchor = BottomLeft;
            AddButton("▼", 204, y, 38, (s, e) => MoveRow(1)).Anchor = BottomLeft;

            var btnCancel = AddButton("Cancel", ClientSize.Width - 176, y, 80, (s, e) => { DialogResult = DialogResult.Cancel; Close(); });
            btnCancel.Anchor = BottomRight;
            var btnApply = AddButton("Apply", ClientSize.Width - 90, y, 80, (s, e) => Apply());
            btnApply.Anchor = BottomRight;

            AcceptButton = btnApply;
            CancelButton = btnCancel;

            _lblSummary = new Label
            {
                Location = new Point(12, ClientSize.Height - 28),
                Size = new Size(ClientSize.Width - 24, 20),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.Gray
            };
            Controls.Add(_lblSummary);
        }

        private const AnchorStyles BottomLeft = AnchorStyles.Bottom | AnchorStyles.Left;
        private const AnchorStyles BottomRight = AnchorStyles.Bottom | AnchorStyles.Right;

        private void AddTextColumn(string name, string header, int width, bool readOnly)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                ReadOnly = readOnly,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private Button AddButton(string text, int x, int y, int width, EventHandler onClick)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 28),
                FlatStyle = FlatStyle.System
            };
            b.Click += onClick;
            Controls.Add(b);
            return b;
        }

        #region Rows

        private void LoadRows(List<MacroEvent> events)
        {
            _loading = true;
            _grid.Rows.Clear();
            foreach (var e in events) AppendRow(e);
            Renumber();
            _loading = false;
        }

        private int AppendRow(MacroEvent e)
        {
            int index = _grid.Rows.Add();
            FillRow(_grid.Rows[index], e);
            return index;
        }

        private void FillRow(DataGridViewRow row, MacroEvent e)
        {
            string action = ActionNames.Of(e);
            row.Tag = e; // keeps the original scan code unless the key is changed
            row.Cells["act"].Value = action;
            row.Cells["wait"].Value = e.Delay;

            if (e.Kind == EvKind.MouseMove)
            {
                row.Cells["x"].Value = e.A;
                row.Cells["y"].Value = e.B;
            }
            else if (e.Kind == EvKind.KeyDown || e.Kind == EvKind.KeyUp)
            {
                string name = KeyInfo.Name(e.A);
                if (!_colKey.Items.Contains(name)) _colKey.Items.Add(name);
                row.Cells["key"].Value = name;
            }
            else if (e.Kind == EvKind.MouseWheel)
            {
                row.Cells["wheel"].Value = e.B;
            }

            StyleRow(row);
        }

        // Greys out the cells that don't apply to this action type.
        private void StyleRow(DataGridViewRow row)
        {
            string action = Convert.ToString(row.Cells["act"].Value);
            SetEnabled(row.Cells["x"], ActionNames.IsMove(action));
            SetEnabled(row.Cells["y"], ActionNames.IsMove(action));
            SetEnabled(row.Cells["key"], ActionNames.IsKey(action));
            SetEnabled(row.Cells["wheel"], ActionNames.IsWheel(action));
        }

        private static void SetEnabled(DataGridViewCell cell, bool enabled)
        {
            cell.ReadOnly = !enabled;
            cell.Style.BackColor = enabled ? Color.White : DisabledBack;
            if (!enabled) cell.Value = cell is DataGridViewComboBoxCell ? (object)"" : null;
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_loading || e.RowIndex < 0) return;
            var row = _grid.Rows[e.RowIndex];

            if (_grid.Columns[e.ColumnIndex].Name == "act")
            {
                string action = Convert.ToString(row.Cells["act"].Value);
                StyleRow(row);

                // Give the newly relevant cells a usable starting value.
                if (ActionNames.IsKey(action) && IsBlank(row.Cells["key"].Value))
                    row.Cells["key"].Value = "A";
                if (ActionNames.IsWheel(action) && IsBlank(row.Cells["wheel"].Value))
                    row.Cells["wheel"].Value = 120;
                if (ActionNames.IsMove(action))
                {
                    if (IsBlank(row.Cells["x"].Value)) row.Cells["x"].Value = 0;
                    if (IsBlank(row.Cells["y"].Value)) row.Cells["y"].Value = 0;
                }
            }

            UpdateSummary();
        }

        private static bool IsBlank(object value)
        {
            return value == null || string.IsNullOrEmpty(value.ToString());
        }

        // Numbers the rows and flags where the macro starts and stops.
        private void Renumber()
        {
            int last = _grid.Rows.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                var cell = _grid.Rows[i].Cells["idx"];
                bool edge = i == 0 || i == last;

                string mark = "";
                if (last == 0) mark = "  only";
                else if (i == 0) mark = "  first";
                else if (i == last) mark = "  last";

                cell.Value = (i + 1) + mark;
                cell.Style.Font = edge ? _edgeFont : null;
                cell.Style.ForeColor = edge ? EdgeColor : Color.Gray;
            }
        }

        private void InsertRow()
        {
            int at = _grid.CurrentRow != null ? _grid.CurrentRow.Index + 1 : _grid.Rows.Count;
            _loading = true;
            _grid.Rows.Insert(at, 1);
            FillRow(_grid.Rows[at], new MacroEvent(EvKind.MouseButton, 100, (int)Native.MOUSEEVENTF_LEFTDOWN, 0, 0));
            _grid.Rows[at].Tag = null; // brand new, nothing to preserve
            _loading = false;
            Renumber();
            UpdateSummary();
            _grid.CurrentCell = _grid.Rows[at].Cells["act"];
        }

        private void DeleteRows()
        {
            var doomed = new List<DataGridViewRow>();
            foreach (DataGridViewRow row in _grid.SelectedRows) doomed.Add(row);
            if (doomed.Count == 0 && _grid.CurrentRow != null) doomed.Add(_grid.CurrentRow);
            foreach (var row in doomed) _grid.Rows.Remove(row);
            Renumber();
            UpdateSummary();
        }

        private void MoveRow(int direction)
        {
            if (_grid.CurrentRow == null) return;
            int from = _grid.CurrentRow.Index;
            int to = from + direction;
            if (to < 0 || to >= _grid.Rows.Count) return;

            var row = _grid.Rows[from];
            _loading = true;
            _grid.Rows.RemoveAt(from);
            _grid.Rows.Insert(to, row);
            _loading = false;
            Renumber();
            _grid.CurrentCell = _grid.Rows[to].Cells["act"];
            _grid.Rows[to].Selected = true;
        }

        #endregion

        private void UpdateSummary()
        {
            long total = 0;
            foreach (DataGridViewRow row in _grid.Rows) total += ReadInt(row.Cells["wait"].Value, 0);
            _lblSummary.Text = string.Format(
                "{0} actions  •  {1:0.00} s total  •  edit any cell directly; Wait is the pause before that action",
                _grid.Rows.Count, total / 1000.0);
        }

        private static int ReadInt(object value, int fallback)
        {
            if (value == null) return fallback;
            int n;
            return int.TryParse(value.ToString().Trim(), out n) ? n : fallback;
        }

        private void Apply()
        {
            _grid.EndEdit();
            var list = new List<MacroEvent>(_grid.Rows.Count);

            foreach (DataGridViewRow row in _grid.Rows)
            {
                var original = row.Tag is MacroEvent ? (MacroEvent)row.Tag : new MacroEvent();
                var ev = new MacroEvent { Delay = Math.Max(0, ReadInt(row.Cells["wait"].Value, 0)) };

                string action = Convert.ToString(row.Cells["act"].Value);
                if (string.IsNullOrEmpty(action)) action = ActionNames.Move;
                ActionNames.Apply(ref ev, action);

                if (ev.Kind == EvKind.MouseMove)
                {
                    ev.A = ReadInt(row.Cells["x"].Value, 0);
                    ev.B = ReadInt(row.Cells["y"].Value, 0);
                }
                else if (ev.Kind == EvKind.MouseWheel)
                {
                    ev.B = ReadInt(row.Cells["wheel"].Value, 120);
                }
                else if (ev.Kind == EvKind.KeyDown || ev.Kind == EvKind.KeyUp)
                {
                    int vk = KeyInfo.Parse(Convert.ToString(row.Cells["key"].Value));
                    if (vk == 0) continue; // a key row with no key selected is dropped
                    ev.A = vk;

                    bool sameKey = (original.Kind == EvKind.KeyDown || original.Kind == EvKind.KeyUp)
                                   && original.A == vk;
                    if (sameKey)
                    {
                        ev.B = original.B; // keep the scan code exactly as recorded
                        ev.C = original.C;
                    }
                    else
                    {
                        ev.B = KeyInfo.ScanCode(vk);
                        ev.C = KeyInfo.IsExtended(vk) ? 1 : 0;
                    }
                }

                list.Add(ev);
            }

            EditedEvents = list;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    #endregion

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var form = new MainForm();
            Application.Run(form);
        }
    }
}
