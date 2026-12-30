using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using Decomp.Core.IO;

namespace Decomp.Core.Shaders;

public static unsafe partial class ShaderDecompiler
{
    // ReSharper disable MemberCanBePrivate.Local
    // ReSharper disable FieldCanBeMadeReadOnly.Local
    // ReSharper disable InconsistentNaming
    [StructLayout(LayoutKind.Sequential)]
    private struct D3DPRESENT_PARAMETERS
    {
        public uint BackBufferWidth;
        public uint BackBufferHeight;
        public uint BackBufferFormat;
        public uint BackBufferCount;
        public uint MultiSampleType;
        public uint MultiSampleQuality;
        public uint SwapEffect;
        public IntPtr hDeviceWindow;
        [MarshalAs(UnmanagedType.Bool)]
        public bool Windowed;
        [MarshalAs(UnmanagedType.Bool)]
        public bool EnableAutoDepthStencil;
        public uint AutoDepthStencilFormat;
        public uint Flags;
        public uint FullScreen_RefreshRateInHz;
        public uint PresentationInterval;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct IDirect3D9
    {
        public IntPtr* lpVtbl;
        /*
        0 STDMETHOD(QueryInterface)(THIS_ REFIID riid, void** ppvObj) PURE;
        1 STDMETHOD_(ULONG,AddRef)(THIS) PURE;
        2 STDMETHOD_(ULONG,Release)(THIS) PURE;

        // IDirect3D9 methods
        3 STDMETHOD(RegisterSoftwareDevice)(THIS_ void* pInitializeFunction) PURE;
        4 STDMETHOD_(UINT, GetAdapterCount)(THIS) PURE;
        5 STDMETHOD(GetAdapterIdentifier)(THIS_ UINT Adapter,DWORD Flags,D3DADAPTER_IDENTIFIER9* pIdentifier) PURE;
        6 STDMETHOD_(UINT, GetAdapterModeCount)(THIS_ UINT Adapter,D3DFORMAT Format) PURE;
        7 STDMETHOD(EnumAdapterModes)(THIS_ UINT Adapter,D3DFORMAT Format,UINT Mode,D3DDISPLAYMODE* pMode) PURE;
        8 STDMETHOD(GetAdapterDisplayMode)(THIS_ UINT Adapter,D3DDISPLAYMODE* pMode) PURE;
        9 STDMETHOD(CheckDeviceType)(THIS_ UINT Adapter,D3DDEVTYPE DevType,D3DFORMAT AdapterFormat,D3DFORMAT BackBufferFormat,BOOL bWindowed) PURE;
        0 STDMETHOD(CheckDeviceFormat)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,D3DFORMAT AdapterFormat,DWORD Usage,D3DRESOURCETYPE RType,D3DFORMAT CheckFormat) PURE;
        1 STDMETHOD(CheckDeviceMultiSampleType)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,D3DFORMAT SurfaceFormat,BOOL Windowed,D3DMULTISAMPLE_TYPE MultiSampleType,DWORD* pQualityLevels) PURE;
        2 STDMETHOD(CheckDepthStencilMatch)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,D3DFORMAT AdapterFormat,D3DFORMAT RenderTargetFormat,D3DFORMAT DepthStencilFormat) PURE;
        3 STDMETHOD(CheckDeviceFormatConversion)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,D3DFORMAT SourceFormat,D3DFORMAT TargetFormat) PURE;
        4 STDMETHOD(GetDeviceCaps)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,D3DCAPS9* pCaps) PURE;
        5 STDMETHOD_(HMONITOR, GetAdapterMonitor)(THIS_ UINT Adapter) PURE;
        6 STDMETHOD(CreateDevice)(THIS_ UINT Adapter,D3DDEVTYPE DeviceType,HWND hFocusWindow,DWORD BehaviorFlags,D3DPRESENT_PARAMETERS* pPresentationParameters,IDirect3DDevice9** ppReturnedDeviceInterface) PURE;
        */
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct IDirect3DDevice9
    {
        public IntPtr* lpVtbl;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ID3DXEffect
    {
        public IntPtr* lpVtbl;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ID3DXBuffer
    {
        public IntPtr* lpVtbl;
        /*
        // IUnknown
        STDMETHOD(QueryInterface)(THIS_ REFIID iid, LPVOID *ppv) PURE;
        STDMETHOD_(ULONG, AddRef)(THIS) PURE;
        STDMETHOD_(ULONG, Release)(THIS) PURE;

        // ID3DXBuffer
        STDMETHOD_(LPVOID, GetBufferPointer)(THIS) PURE;
        STDMETHOD_(DWORD, GetBufferSize)(THIS) PURE;*/
    }

    [LibraryImport("d3d9.dll", EntryPoint = "Direct3DCreate9")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial IDirect3D9* Direct3DCreate9(
        uint SDKVersion
    );

    [LibraryImport("d3dx9_43.dll", EntryPoint = "D3DXCreateEffectFromFileW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int D3DXCreateEffectFromFile(
        IDirect3DDevice9* pDevice,
        [MarshalAs(UnmanagedType.LPWStr)]string pSrcFile,
        IntPtr pDefines,
        IntPtr pInclude,
        uint Flags,
        IntPtr pPool,
        out ID3DXEffect* ppEffect,
        out ID3DXBuffer* ppCompilationErrors
    );

    [LibraryImport("d3dx9_43.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static partial int D3DXDisassembleEffect(
        ID3DXEffect* pEffect,
        [MarshalAs(UnmanagedType.Bool)]bool EnableColorCode,
        out ID3DXBuffer* ppDisassembly
    );

    private const ushort D3D_SDK_VERSION = 32;
    private const uint D3DFMT_D24S8 = 75;
    private const uint D3DFMT_X8R8G8B8 = 22;
    private const uint D3DSWAPEFFECT_DISCARD = 1;
    private const uint D3DPRESENT_INTERVAL_IMMEDIATE = 0x80000000u;
    private const uint D3DDEVTYPE_NULLREF = 4;
    private const uint D3DCREATE_SOFTWARE_VERTEXPROCESSING = 0x00000020u;

    // ReSharper restore FieldCanBeMadeReadOnly.Local
    // ReSharper restore MemberCanBePrivate.Local
    // ReSharper restore InconsistentNaming

    [LibraryImport("User32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial IntPtr GetDesktopWindow();

    private static void Initialize(out IDirect3D9* pD3D, out IDirect3DDevice9* pD3DDevice)
    {
        var hWnd = GetDesktopWindow();

        pD3D = Direct3DCreate9(D3D_SDK_VERSION);
        if (pD3D == null)
            throw new InvalidOperationException("Direct3DCreate9 returned null.");

        var parameters = new D3DPRESENT_PARAMETERS
        {
            AutoDepthStencilFormat = D3DFMT_D24S8,
            BackBufferCount = 1,
            BackBufferFormat = D3DFMT_X8R8G8B8,
            BackBufferWidth = 32,
            BackBufferHeight = 32,
            EnableAutoDepthStencil = false,
            Flags = 0,
            FullScreen_RefreshRateInHz = 0,
            hDeviceWindow = hWnd,
            PresentationInterval = D3DPRESENT_INTERVAL_IMMEDIATE,
            SwapEffect = D3DSWAPEFFECT_DISCARD,
            Windowed = true
        };

        pD3DDevice = null;
        var pD3DPresentParams = &parameters;    //fixed (D3DPRESENT_PARAMETERS* pD3DPresentParams = &parameters)
        fixed (IDirect3DDevice9** ppD3DDevice = &pD3DDevice)
        {
            var hr = IDirect3D9_CreateDevice(
                pD3D,
                0,
                D3DDEVTYPE_NULLREF,
                hWnd,
                D3DCREATE_SOFTWARE_VERTEXPROCESSING,
                pD3DPresentParams,
                ppD3DDevice);
            
            if (hr < 0)
                throw new InvalidOperationException($"IDirect3D9::CreateDevice failed: int 0x{hr:X8}");
        }
    }

    private static int IDirect3D9_CreateDevice(IDirect3D9* p, uint adapter, uint deviceType, IntPtr hFocusWindow,
        uint behaviorFlags, D3DPRESENT_PARAMETERS* pPresentationParameters, IDirect3DDevice9** ppReturnedDeviceInterface)
    {
        var fn = (delegate* unmanaged[Stdcall]<IDirect3D9*, uint, uint, IntPtr, uint, D3DPRESENT_PARAMETERS*, IDirect3DDevice9**, int>)p->lpVtbl[16];
        return fn(p, adapter, deviceType, hFocusWindow, behaviorFlags, pPresentationParameters, ppReturnedDeviceInterface);
    }

    private static IntPtr ID3DXBuffer_GetBufferPointer(ID3DXBuffer* p)
    {
        var fn = (delegate* unmanaged[Stdcall]<ID3DXBuffer*, IntPtr>)p->lpVtbl[3];
        return fn(p);
    }

    private static uint ID3DXBuffer_GetBufferSize(ID3DXBuffer* p)
    {
        var fn = (delegate* unmanaged[Stdcall]<ID3DXBuffer*, uint>)p->lpVtbl[4];
        return fn(p);
    }

    [SupportedOSPlatform("windows")]
    public static void Decompile(DecompilationContext ctx, string sFileName)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Shader decompilation is supported only on Windows. " +
                                                    "Please use WinApps or Wine (Proton).");

        ID3DXEffect* pD3DEffect = null;
        ID3DXBuffer* pD3DError = null;
        ID3DXBuffer* pDisassembler = null;

        Initialize(out var pD3D, out var pD3DDevice);

        try
        {
            if (pD3DDevice == null)
                // ReSharper disable once StringLiteralTypo
                throw new InvalidOperationException("Failed to initialize Direct3D9 NULLREF device.");

            var hr = D3DXCreateEffectFromFile(pD3DDevice, sFileName, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero, out pD3DEffect, out pD3DError);
            if (hr < 0 || pD3DEffect == null)
            {
                var err = pD3DError != null
                    ? Marshal.PtrToStringAnsi(ID3DXBuffer_GetBufferPointer(pD3DError)) ?? $"int 0x{hr:X8}"
                    : $"int 0x{hr:X8}";
                throw new InvalidOperationException($"D3DXCreateEffectFromFile failed: {err}");
            }

            hr = D3DXDisassembleEffect(pD3DEffect, false, out pDisassembler);
            if (hr < 0 || pDisassembler == null)
                throw new InvalidOperationException($"D3DXDisassembleEffect failed: int 0x{hr:X8}");

            var bufPtr = (byte*)ID3DXBuffer_GetBufferPointer(pDisassembler);
            var bufLen = (int)ID3DXBuffer_GetBufferSize(pDisassembler);
            if (bufLen > 0 && bufPtr![bufLen - 1] == 0)
                bufLen--;

            var shaderBytes = new ReadOnlySpan<byte>(bufPtr, bufLen);

            var outDir = Path.Combine(ctx.OutputDirectory, "Shaders");
            Directory.CreateDirectory(outDir);

            var outFile = Path.Combine(outDir, "mb.fx");
            using var writer = new Utf8FileWriter(outFile);
            writer.Write(Header.Shaders);
            writer.Write(shaderBytes);
        }
        finally
        {
            SafeRelease(pDisassembler);
            SafeRelease(pD3DError);
            SafeRelease(pD3DEffect);
            SafeRelease(pD3DDevice);
            SafeRelease(pD3D);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SafeRelease(void* pUnk)
    {
        if (pUnk != null)
            Marshal.Release((IntPtr)pUnk);
    }
}