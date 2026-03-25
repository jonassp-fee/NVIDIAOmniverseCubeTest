using System;
using System.Runtime.InteropServices;

namespace OmniverseConnector.Native;

/// <summary>
/// P/Invoke declarations for OmniConnectWrapper.dll
/// Minimal wrapper around Omniverse Connect SDK for live session support
/// </summary>
public static class OmniConnectNative
{
    private const string DllName = "OmniConnectWrapper.dll";

    // Opaque handles
    public struct ConnectStageHandle
    {
        public IntPtr Handle;
        public bool IsValid => Handle != IntPtr.Zero;
    }

    public struct ConnectLiveSessionHandle
    {
        public IntPtr Handle;
        public bool IsValid => Handle != IntPtr.Zero;
    }

    // Result codes
    public enum ConnectResult
    {
        Success = 0,
        ErrorNotInitialized = 1,
        ErrorInvalidHandle = 2,
        ErrorInvalidUri = 3,
        ErrorSessionFailed = 4,
        ErrorPrimNotFound = 5,
        ErrorGeneric = 99
    }

    #region Initialization

    /// <summary>
    /// Initialize the Omniverse Connect SDK
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern ConnectResult ConnectCore_Initialize(bool verbose);

    /// <summary>
    /// Check if the Connect SDK is initialized
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool ConnectCore_IsInitialized();

    /// <summary>
    /// Shutdown the Connect SDK
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void ConnectCore_Shutdown();

    #endregion

    #region Stage Operations

    /// <summary>
    /// Open a USD stage from Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern ConnectResult ConnectStage_Open(
        [MarshalAs(UnmanagedType.LPStr)] string stageUrl,
        out ConnectStageHandle outHandle);

    /// <summary>
    /// Close a stage and release resources
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void ConnectStage_Close(ConnectStageHandle handle);

    #endregion

    #region Live Session Operations

    /// <summary>
    /// Create a live session for the stage
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern ConnectResult ConnectLiveSession_Create(
        ConnectStageHandle stageHandle,
        out ConnectLiveSessionHandle outSessionHandle);

    /// <summary>
    /// Join or create a live session
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern ConnectResult ConnectLiveSession_Join(
        ConnectLiveSessionHandle sessionHandle,
        [MarshalAs(UnmanagedType.LPStr)] string sessionName);

    /// <summary>
    /// Leave and clean up the live session
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void ConnectLiveSession_Close(ConnectLiveSessionHandle sessionHandle);

    #endregion

    #region Transform Operations

    /// <summary>
    /// Set a prim's rotation (keeps position and scale)
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern ConnectResult ConnectPrim_SetRotation(
        ConnectStageHandle stageHandle,
        [MarshalAs(UnmanagedType.LPStr)] string primPath,
        double rotX,
        double rotY,
        double rotZ);

    /// <summary>
    /// Set a prim's complete transform
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern ConnectResult ConnectPrim_SetTransform(
        ConnectStageHandle stageHandle,
        [MarshalAs(UnmanagedType.LPStr)] string primPath,
        double posX, double posY, double posZ,
        double rotX, double rotY, double rotZ,
        double scaleX, double scaleY, double scaleZ);

    #endregion

    #region Live Update Processing

    /// <summary>
    /// Process live updates - broadcasts changes to other clients
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void ConnectLive_Process();

    /// <summary>
    /// Wait for all pending live updates to complete
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void ConnectLive_WaitForPendingUpdates();

    #endregion
}
