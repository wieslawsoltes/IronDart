using System.Runtime.InteropServices;
using IronDart.Flutter.Engine;

namespace IronDart.Flutter.Window;

/// <summary>
/// Win32-based Flutter window implementation.
/// </summary>
public sealed class Win32FlutterWindow : FlutterWindow
{
    private readonly FlutterWindowOptions _options;
    private IntPtr _hwnd;
    private IntPtr _hdc;
    private IntPtr _hglrc;
    private string _title;
    private bool _isVisible;
    private int _width;
    private int _height;
    private double _pixelRatio = 1.0;
    private bool _running;
    
    // Track pointer state
    private bool _pointerAdded;
    
    /// <inheritdoc />
    public override int Width => _width;
    
    /// <inheritdoc />
    public override int Height => _height;
    
    /// <inheritdoc />
    public override double PixelRatio => _pixelRatio;
    
    /// <inheritdoc />
    public override bool IsVisible => _isVisible;
    
    /// <inheritdoc />
    public override string Title
    {
        get => _title;
        set
        {
            _title = value;
            if (_hwnd != IntPtr.Zero)
                Win32.SetWindowText(_hwnd, value);
        }
    }
    
    /// <summary>
    /// Creates a new Win32 Flutter window.
    /// </summary>
    public Win32FlutterWindow(FlutterWindowOptions options)
    {
        _options = options;
        _title = options.Title;
        _width = options.Width;
        _height = options.Height;
        
        CreateWindow();
    }
    
    private void CreateWindow()
    {
        var className = $"FlutterWindow_{Guid.NewGuid():N}";
        
        _wndProc = WndProc;
        _wndProcHandle = GCHandle.Alloc(_wndProc);
        
        var wndClass = new Win32.WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<Win32.WNDCLASSEX>(),
            style = Win32.CS_HREDRAW | Win32.CS_VREDRAW | Win32.CS_OWNDC,
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = Win32.GetModuleHandle(null),
            hCursor = Win32.LoadCursor(IntPtr.Zero, Win32.IDC_ARROW),
            lpszClassName = className,
        };
        
        Win32.RegisterClassEx(ref wndClass);
        
        var style = Win32.WS_OVERLAPPEDWINDOW;
        if (!_options.Resizable)
            style &= ~(Win32.WS_THICKFRAME | Win32.WS_MAXIMIZEBOX);
        
        var rect = new Win32.RECT
        {
            left = 0,
            top = 0,
            right = _width,
            bottom = _height,
        };
        Win32.AdjustWindowRect(ref rect, style, false);
        
        _hwnd = Win32.CreateWindowEx(
            0,
            className,
            _title,
            style,
            Win32.CW_USEDEFAULT,
            Win32.CW_USEDEFAULT,
            rect.right - rect.left,
            rect.bottom - rect.top,
            IntPtr.Zero,
            IntPtr.Zero,
            Win32.GetModuleHandle(null),
            IntPtr.Zero);
        
        if (_hwnd == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create window");
        
        // Get DPI
        _pixelRatio = GetDpiScale();
        
        // Set up OpenGL if not using software renderer
        if (!_options.UseSoftwareRenderer)
        {
            SetupOpenGL();
        }
    }
    
    private double GetDpiScale()
    {
        var dpi = Win32.GetDpiForWindow(_hwnd);
        return dpi / 96.0;
    }
    
    private void SetupOpenGL()
    {
        _hdc = Win32.GetDC(_hwnd);
        
        var pfd = new Win32.PIXELFORMATDESCRIPTOR
        {
            nSize = (ushort)Marshal.SizeOf<Win32.PIXELFORMATDESCRIPTOR>(),
            nVersion = 1,
            dwFlags = Win32.PFD_DRAW_TO_WINDOW | Win32.PFD_SUPPORT_OPENGL | Win32.PFD_DOUBLEBUFFER,
            iPixelType = Win32.PFD_TYPE_RGBA,
            cColorBits = 32,
            cDepthBits = 24,
            cStencilBits = 8,
            iLayerType = Win32.PFD_MAIN_PLANE,
        };
        
        var format = Win32.ChoosePixelFormat(_hdc, ref pfd);
        Win32.SetPixelFormat(_hdc, format, ref pfd);
        
        _hglrc = Win32.wglCreateContext(_hdc);
        Win32.wglMakeCurrent(_hdc, _hglrc);
    }
    
    private Win32.WNDPROC _wndProc = null!;
    private GCHandle _wndProcHandle;
    
    private IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case Win32.WM_SIZE:
                _width = Win32.LOWORD(lParam);
                _height = Win32.HIWORD(lParam);
                OnResized(_width, _height, _pixelRatio);
                return IntPtr.Zero;
            
            case Win32.WM_DPICHANGED:
                _pixelRatio = Win32.HIWORD(wParam) / 96.0;
                OnResized(_width, _height, _pixelRatio);
                return IntPtr.Zero;
            
            case Win32.WM_MOUSEMOVE:
                HandlePointerMove(lParam);
                return IntPtr.Zero;
            
            case Win32.WM_LBUTTONDOWN:
            case Win32.WM_RBUTTONDOWN:
            case Win32.WM_MBUTTONDOWN:
                HandlePointerDown(msg, lParam);
                return IntPtr.Zero;
            
            case Win32.WM_LBUTTONUP:
            case Win32.WM_RBUTTONUP:
            case Win32.WM_MBUTTONUP:
                HandlePointerUp(msg, lParam);
                return IntPtr.Zero;
            
            case Win32.WM_MOUSEWHEEL:
                HandleScroll(wParam, lParam);
                return IntPtr.Zero;
            
            case Win32.WM_KEYDOWN:
            case Win32.WM_SYSKEYDOWN:
                HandleKeyDown(wParam, lParam);
                return IntPtr.Zero;
            
            case Win32.WM_KEYUP:
            case Win32.WM_SYSKEYUP:
                HandleKeyUp(wParam, lParam);
                return IntPtr.Zero;
            
            case Win32.WM_CLOSE:
                OnClosing();
                _running = false;
                return IntPtr.Zero;
            
            case Win32.WM_DESTROY:
                Win32.PostQuitMessage(0);
                return IntPtr.Zero;
        }
        
        return Win32.DefWindowProc(hwnd, msg, wParam, lParam);
    }
    
    private void HandlePointerMove(IntPtr lParam)
    {
        var x = Win32.LOWORD(lParam);
        var y = Win32.HIWORD(lParam);
        
        if (!_pointerAdded)
        {
            _pointerAdded = true;
            var addEvt = FlutterPointerEvent.Create(FlutterPointerPhase.Add, x, y);
            OnPointerEvent(addEvt);
        }
        
        var buttons = GetMouseButtons();
        var phase = buttons != 0 ? FlutterPointerPhase.Move : FlutterPointerPhase.Hover;
        var evt = FlutterPointerEvent.Create(phase, x, y, buttons: (long)buttons);
        OnPointerEvent(evt);
    }
    
    private void HandlePointerDown(uint msg, IntPtr lParam)
    {
        var x = Win32.LOWORD(lParam);
        var y = Win32.HIWORD(lParam);
        var buttons = GetMouseButtons();
        
        Win32.SetCapture(_hwnd);
        
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Down, x, y, buttons: (long)buttons);
        OnPointerEvent(evt);
    }
    
    private void HandlePointerUp(uint msg, IntPtr lParam)
    {
        var x = Win32.LOWORD(lParam);
        var y = Win32.HIWORD(lParam);
        var buttons = GetMouseButtons();
        
        Win32.ReleaseCapture();
        
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Up, x, y, buttons: (long)buttons);
        OnPointerEvent(evt);
    }
    
    private void HandleScroll(IntPtr wParam, IntPtr lParam)
    {
        var x = Win32.LOWORD(lParam);
        var y = Win32.HIWORD(lParam);
        var delta = Win32.HIWORD(wParam);
        
        var evt = FlutterPointerEvent.CreateScroll(x, y, 0, -delta);
        OnPointerEvent(evt);
    }
    
    private void HandleKeyDown(IntPtr wParam, IntPtr lParam)
    {
        var vk = (uint)wParam.ToInt64();
        var scanCode = (uint)((lParam.ToInt64() >> 16) & 0xFF);
        
        var evt = FlutterKeyEvent.Create(
            FlutterKeyEventType.Down,
            scanCode,
            vk);
        OnKeyEvent(evt);
    }
    
    private void HandleKeyUp(IntPtr wParam, IntPtr lParam)
    {
        var vk = (uint)wParam.ToInt64();
        var scanCode = (uint)((lParam.ToInt64() >> 16) & 0xFF);
        
        var evt = FlutterKeyEvent.Create(
            FlutterKeyEventType.Up,
            scanCode,
            vk);
        OnKeyEvent(evt);
    }
    
    private FlutterPointerButtons GetMouseButtons()
    {
        var buttons = FlutterPointerButtons.None;
        if ((Win32.GetAsyncKeyState(Win32.VK_LBUTTON) & 0x8000) != 0)
            buttons |= FlutterPointerButtons.Primary;
        if ((Win32.GetAsyncKeyState(Win32.VK_RBUTTON) & 0x8000) != 0)
            buttons |= FlutterPointerButtons.Secondary;
        if ((Win32.GetAsyncKeyState(Win32.VK_MBUTTON) & 0x8000) != 0)
            buttons |= FlutterPointerButtons.Middle;
        return buttons;
    }
    
    /// <inheritdoc />
    public override void Show()
    {
        Win32.ShowWindow(_hwnd, _options.Maximized ? Win32.SW_SHOWMAXIMIZED : Win32.SW_SHOW);
        Win32.UpdateWindow(_hwnd);
        _isVisible = true;
    }
    
    /// <inheritdoc />
    public override void Hide()
    {
        Win32.ShowWindow(_hwnd, Win32.SW_HIDE);
        _isVisible = false;
    }
    
    /// <inheritdoc />
    public override void Close()
    {
        Win32.DestroyWindow(_hwnd);
    }
    
    /// <inheritdoc />
    public override void RunEventLoop()
    {
        _running = true;
        var msg = new Win32.MSG();
        
        while (_running)
        {
            while (Win32.PeekMessage(out msg, IntPtr.Zero, 0, 0, Win32.PM_REMOVE))
            {
                if (msg.message == Win32.WM_QUIT)
                {
                    _running = false;
                    break;
                }
                Win32.TranslateMessage(ref msg);
                Win32.DispatchMessage(ref msg);
            }
            
            if (_running)
            {
                OnFrameRequested();
            }
        }
    }
    
    /// <inheritdoc />
    public override void RequestFrame()
    {
        Win32.InvalidateRect(_hwnd, IntPtr.Zero, false);
    }
    
    /// <inheritdoc />
    public override void SetCursor(CursorType cursor)
    {
        var cursorId = cursor switch
        {
            CursorType.Arrow => Win32.IDC_ARROW,
            CursorType.IBeam => Win32.IDC_IBEAM,
            CursorType.Hand => Win32.IDC_HAND,
            CursorType.Crosshair => Win32.IDC_CROSS,
            CursorType.ResizeLeftRight => Win32.IDC_SIZEWE,
            CursorType.ResizeUpDown => Win32.IDC_SIZENS,
            CursorType.Wait => Win32.IDC_WAIT,
            CursorType.Forbidden => Win32.IDC_NO,
            CursorType.None => IntPtr.Zero,
            _ => Win32.IDC_ARROW,
        };
        
        var hCursor = cursorId != IntPtr.Zero ? Win32.LoadCursor(IntPtr.Zero, cursorId) : IntPtr.Zero;
        Win32.SetCursor(hCursor);
    }
    
    /// <inheritdoc />
    public override bool MakeCurrent()
    {
        return Win32.wglMakeCurrent(_hdc, _hglrc);
    }
    
    /// <inheritdoc />
    public override bool ClearCurrent()
    {
        return Win32.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
    }
    
    /// <inheritdoc />
    public override bool Present()
    {
        return Win32.SwapBuffers(_hdc);
    }
    
    /// <inheritdoc />
    public override uint GetFboId() => 0;
    
    /// <inheritdoc />
    public override IntPtr GetProcAddress(string procName)
    {
        var ptr = Win32.wglGetProcAddress(procName);
        if (ptr == IntPtr.Zero)
            ptr = Win32.GetProcAddress(Win32.GetModuleHandle("opengl32.dll"), procName);
        return ptr;
    }
    
    /// <inheritdoc />
    protected override void DisposeCore()
    {
        if (_hglrc != IntPtr.Zero)
        {
            Win32.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
            Win32.wglDeleteContext(_hglrc);
        }
        
        if (_hdc != IntPtr.Zero && _hwnd != IntPtr.Zero)
        {
            Win32.ReleaseDC(_hwnd, _hdc);
        }
        
        if (_hwnd != IntPtr.Zero)
        {
            Win32.DestroyWindow(_hwnd);
        }
        
        if (_wndProcHandle.IsAllocated)
            _wndProcHandle.Free();
    }
}

/// <summary>
/// Win32 P/Invoke declarations.
/// </summary>
internal static class Win32
{
    public const uint CS_HREDRAW = 0x0002;
    public const uint CS_VREDRAW = 0x0001;
    public const uint CS_OWNDC = 0x0020;
    
    public const int CW_USEDEFAULT = unchecked((int)0x80000000);
    
    public const uint WS_OVERLAPPEDWINDOW = 0x00CF0000;
    public const uint WS_THICKFRAME = 0x00040000;
    public const uint WS_MAXIMIZEBOX = 0x00010000;
    
    public const int SW_SHOW = 5;
    public const int SW_SHOWMAXIMIZED = 3;
    public const int SW_HIDE = 0;
    
    public const uint WM_SIZE = 0x0005;
    public const uint WM_DPICHANGED = 0x02E0;
    public const uint WM_MOUSEMOVE = 0x0200;
    public const uint WM_LBUTTONDOWN = 0x0201;
    public const uint WM_LBUTTONUP = 0x0202;
    public const uint WM_RBUTTONDOWN = 0x0204;
    public const uint WM_RBUTTONUP = 0x0205;
    public const uint WM_MBUTTONDOWN = 0x0207;
    public const uint WM_MBUTTONUP = 0x0208;
    public const uint WM_MOUSEWHEEL = 0x020A;
    public const uint WM_KEYDOWN = 0x0100;
    public const uint WM_KEYUP = 0x0101;
    public const uint WM_SYSKEYDOWN = 0x0104;
    public const uint WM_SYSKEYUP = 0x0105;
    public const uint WM_CLOSE = 0x0010;
    public const uint WM_DESTROY = 0x0002;
    public const uint WM_QUIT = 0x0012;
    
    public const uint PM_REMOVE = 0x0001;
    
    public const int VK_LBUTTON = 0x01;
    public const int VK_RBUTTON = 0x02;
    public const int VK_MBUTTON = 0x04;
    
    public static readonly IntPtr IDC_ARROW = new IntPtr(32512);
    public static readonly IntPtr IDC_IBEAM = new IntPtr(32513);
    public static readonly IntPtr IDC_WAIT = new IntPtr(32514);
    public static readonly IntPtr IDC_CROSS = new IntPtr(32515);
    public static readonly IntPtr IDC_HAND = new IntPtr(32649);
    public static readonly IntPtr IDC_SIZEWE = new IntPtr(32644);
    public static readonly IntPtr IDC_SIZENS = new IntPtr(32645);
    public static readonly IntPtr IDC_NO = new IntPtr(32648);
    
    public const uint PFD_DRAW_TO_WINDOW = 0x00000004;
    public const uint PFD_SUPPORT_OPENGL = 0x00000020;
    public const uint PFD_DOUBLEBUFFER = 0x00000001;
    public const byte PFD_TYPE_RGBA = 0;
    public const byte PFD_MAIN_PLANE = 0;
    
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASSEX
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }
    
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }
    
    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int pt_x;
        public int pt_y;
    }
    
    [StructLayout(LayoutKind.Sequential)]
    public struct PIXELFORMATDESCRIPTOR
    {
        public ushort nSize;
        public ushort nVersion;
        public uint dwFlags;
        public byte iPixelType;
        public byte cColorBits;
        public byte cRedBits;
        public byte cRedShift;
        public byte cGreenBits;
        public byte cGreenShift;
        public byte cBlueBits;
        public byte cBlueShift;
        public byte cAlphaBits;
        public byte cAlphaShift;
        public byte cAccumBits;
        public byte cAccumRedBits;
        public byte cAccumGreenBits;
        public byte cAccumBlueBits;
        public byte cAccumAlphaBits;
        public byte cDepthBits;
        public byte cStencilBits;
        public byte cAuxBuffers;
        public byte iLayerType;
        public byte bReserved;
        public uint dwLayerMask;
        public uint dwVisibleMask;
        public uint dwDamageMask;
    }
    
    public delegate IntPtr WNDPROC(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern ushort RegisterClassEx(ref WNDCLASSEX wndClass);
    
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateWindowEx(
        uint exStyle, string className, string windowName, uint style,
        int x, int y, int width, int height,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    
    [DllImport("user32.dll")]
    public static extern bool DestroyWindow(IntPtr hwnd);
    
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hwnd, int cmdShow);
    
    [DllImport("user32.dll")]
    public static extern bool UpdateWindow(IntPtr hwnd);
    
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool SetWindowText(IntPtr hwnd, string text);
    
    [DllImport("user32.dll")]
    public static extern bool AdjustWindowRect(ref RECT rect, uint style, bool menu);
    
    [DllImport("user32.dll")]
    public static extern bool PeekMessage(out MSG msg, IntPtr hwnd, uint min, uint max, uint remove);
    
    [DllImport("user32.dll")]
    public static extern bool TranslateMessage(ref MSG msg);
    
    [DllImport("user32.dll")]
    public static extern IntPtr DispatchMessage(ref MSG msg);
    
    [DllImport("user32.dll")]
    public static extern void PostQuitMessage(int exitCode);
    
    [DllImport("user32.dll")]
    public static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    
    [DllImport("user32.dll")]
    public static extern IntPtr LoadCursor(IntPtr instance, IntPtr cursorName);
    
    [DllImport("user32.dll")]
    public static extern IntPtr SetCursor(IntPtr cursor);
    
    [DllImport("user32.dll")]
    public static extern IntPtr SetCapture(IntPtr hwnd);
    
    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();
    
    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int vKey);
    
    [DllImport("user32.dll")]
    public static extern bool InvalidateRect(IntPtr hwnd, IntPtr rect, bool erase);
    
    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr hwnd);
    
    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr hwnd);
    
    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr GetModuleHandle(string? moduleName);
    
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
    public static extern IntPtr GetProcAddress(IntPtr module, string procName);
    
    [DllImport("gdi32.dll")]
    public static extern int ChoosePixelFormat(IntPtr hdc, ref PIXELFORMATDESCRIPTOR pfd);
    
    [DllImport("gdi32.dll")]
    public static extern bool SetPixelFormat(IntPtr hdc, int format, ref PIXELFORMATDESCRIPTOR pfd);
    
    [DllImport("gdi32.dll")]
    public static extern bool SwapBuffers(IntPtr hdc);
    
    [DllImport("opengl32.dll")]
    public static extern IntPtr wglCreateContext(IntPtr hdc);
    
    [DllImport("opengl32.dll")]
    public static extern bool wglDeleteContext(IntPtr hglrc);
    
    [DllImport("opengl32.dll")]
    public static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);
    
    [DllImport("opengl32.dll", CharSet = CharSet.Ansi)]
    public static extern IntPtr wglGetProcAddress(string procName);
    
    public static int LOWORD(IntPtr value) => (short)(value.ToInt64() & 0xFFFF);
    public static int HIWORD(IntPtr value) => (short)((value.ToInt64() >> 16) & 0xFFFF);
}
