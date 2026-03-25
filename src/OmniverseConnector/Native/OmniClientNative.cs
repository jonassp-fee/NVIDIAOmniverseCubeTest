using System.Runtime.InteropServices;

namespace OmniverseConnector.Native;

/// <summary>
/// P/Invoke declarations for the Omniverse Client Library (omniclient.dll)
/// Based on OmniClient.h from the Omniverse Client Library C API
/// </summary>
public static class OmniClientNative
{
    private const string DllName = "omniclient";
    
    // Version constant for omniClientInitialize
    public const uint kOmniClientVersion = 0; // Try 0 to skip version check

    #region Enums

    /// <summary>
    /// Result codes returned by Omniverse Client Library functions
    /// </summary>
    public enum OmniClientResult
    {
        Ok = 0,
        Error,
        ErrorConnection,
        ErrorNotSupported,
        ErrorAccessDenied,
        ErrorNotFound,
        ErrorBadVersion,
        ErrorAlreadyExists
    }

    /// <summary>
    /// Connection status for the connection status callback
    /// </summary>
    public enum OmniClientConnectionStatus
    {
        Connecting = 0,
        Connected = 1,
        ConnectError = 2,
        Disconnected = 3,
        SignedOut = 4,
        NoUsername = 5,        // No longer used
        AuthAbort = 6,
        AuthCancelled = 7,
        AuthError = 8,
        AuthFailed = 9,
        ServerIncompatible = 10,
        InvalidHost = 11
    }

    /// <summary>
    /// Item flags returned by stat/list operations
    /// </summary>
    [Flags]
    public enum OmniClientItemFlags : uint
    {
        None = 0,
        Readable = 1 << 0,
        Writable = 1 << 1,
        IsFolder = 1 << 2,
        IsMount = 1 << 3,
        IsCheckpointed = 1 << 4,
        IsDeleted = 1 << 5
    }

    #endregion

    #region Structs

    /// <summary>
    /// Content buffer for reading/writing files
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OmniClientContent
    {
        public IntPtr Buffer;  // void*
        public ulong Size;
        public IntPtr Version; // char*
    }

    /// <summary>
    /// Credentials structure for authentication callback
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct OmniClientCredentials
    {
        [MarshalAs(UnmanagedType.I1)]
        public bool Abort;
        public IntPtr Token;    // char*
        public IntPtr Username; // char*
        public IntPtr Password; // char*
    }

    /// <summary>
    /// List entry returned by omniClientList
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OmniClientListEntry
    {
        public IntPtr RelativePath;  // const char*
        public OmniClientItemFlags Flags;
        public ulong Size;
        public ulong ModifiedTimeNs;
        public ulong CreatedTimeNs;
        public ulong AccessTimeNs;
        public IntPtr Hash;          // const char*
        public IntPtr Comment;       // const char*
        public IntPtr Version;       // const char*
    }

    /// <summary>
    /// Stat result structure
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OmniClientStatResult
    {
        public IntPtr Path;          // const char*
        public OmniClientItemFlags Flags;
        public ulong Size;
        public ulong ModifiedTimeNs;
        public ulong CreatedTimeNs;
        public ulong AccessTimeNs;
        public IntPtr Hash;          // const char*
        public IntPtr Comment;       // const char*
        public IntPtr Version;       // const char*
    }

    /// <summary>
    /// Server info structure
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OmniClientServerInfo
    {
        [MarshalAs(UnmanagedType.I1)]
        public bool AuthenticationRequired;
        public IntPtr Username;      // const char*
    }

    /// <summary>
    /// Retry behavior configuration
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct OmniClientRetryBehavior
    {
        public uint InitialDelayMs;
        public uint BackoffMultiplierMs;
        public uint MaxRetries;
    }

    #endregion

    #region Delegates

    /// <summary>
    /// Authentication callback delegate
    /// </summary>
    /// <param name="userData">User data passed to registration</param>
    /// <param name="serverUrl">URL prefix of the server</param>
    /// <param name="credentials">Credentials structure to fill in</param>
    /// <returns>True if credentials were provided, false to use default</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public delegate bool OmniClientAuthCallback(
        IntPtr userData,
        [MarshalAs(UnmanagedType.LPStr)] string serverUrl,
        ref OmniClientCredentials credentials);

    /// <summary>
    /// Connection status callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientConnectionStatusCallback(
        IntPtr userData,
        [MarshalAs(UnmanagedType.LPStr)] string url,
        OmniClientConnectionStatus status);

    /// <summary>
    /// Authentication message box callback delegate (to suppress GUI)
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public delegate bool OmniClientAuthenticationMessageBoxCallback(
        IntPtr userData,
        [MarshalAs(UnmanagedType.LPStr)] string serverUrl,
        [MarshalAs(UnmanagedType.LPStr)] string message);

    /// <summary>
    /// Device Flow callback for browser-based authentication
    /// Opens a browser for the user to authenticate, similar to how Python examples work
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientAuthDeviceFlowCallback(
        IntPtr userData,
        [MarshalAs(UnmanagedType.LPStr)] string url,
        [MarshalAs(UnmanagedType.LPStr)] string userCode,
        [MarshalAs(UnmanagedType.LPStr)] string verificationUrl);

    /// <summary>
    /// Write file callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientWriteFileCallback(
        IntPtr userData,
        OmniClientResult result);

    /// <summary>
    /// Read file callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientReadFileCallback(
        IntPtr userData,
        OmniClientResult result,
        [MarshalAs(UnmanagedType.LPStr)] string version,
        ref OmniClientContent content);

    /// <summary>
    /// Stat callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientStatCallback(
        IntPtr userData,
        OmniClientResult result,
        ref OmniClientStatResult stat);

    /// <summary>
    /// Get server info callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientGetServerInfoCallback(
        IntPtr userData,
        OmniClientResult result,
        ref OmniClientServerInfo serverInfo);

    /// <summary>
    /// List callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientListCallback(
        IntPtr userData,
        OmniClientResult result,
        uint numEntries,
        IntPtr entries); // OmniClientListEntry[]

    /// <summary>
    /// Create folder callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientCreateFolderCallback(
        IntPtr userData,
        OmniClientResult result);

    /// <summary>
    /// Delete callback delegate
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void OmniClientDeleteCallback(
        IntPtr userData,
        OmniClientResult result);

    #endregion

    #region Startup & Shutdown

    /// <summary>
    /// Initialize the Omniverse Client Library
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    public static extern bool omniClientInitialize(uint version);

    /// <summary>
    /// Set product information sent to Nucleus when connecting
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern void omniClientSetProductInfo(
        [MarshalAs(UnmanagedType.LPStr)] string productName,
        [MarshalAs(UnmanagedType.LPStr)] string productVersion);

    /// <summary>
    /// Shutdown the Omniverse Client Library
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientShutdown();

    #endregion

    #region Authentication & Connection

    /// <summary>
    /// Register an authentication callback
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint omniClientRegisterAuthCallback(
        IntPtr userData,
        OmniClientAuthCallback callback);

    /// <summary>
    /// Set authentication message box callback to suppress GUI auth dialogs
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientSetAuthenticationMessageBoxCallback(
        IntPtr userData,
        OmniClientAuthenticationMessageBoxCallback callback);

    /// <summary>
    /// Register the device flow callback for browser-based authentication
    /// This is the modern way to authenticate - opens a browser like the Python examples
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint omniClientRegisterAuthDeviceFlowCallback(
        IntPtr userData,
        OmniClientAuthDeviceFlowCallback callback);

    /// <summary>
    /// Register a connection status callback
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint omniClientRegisterConnectionStatusCallback(
        IntPtr userData,
        OmniClientConnectionStatusCallback callback);

    /// <summary>
    /// Unregister a callback
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientUnregisterCallback(uint handle);

    /// <summary>
    /// Set retry behavior
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern OmniClientRetryBehavior omniClientSetRetries(
        OmniClientRetryBehavior retryBehavior);

    /// <summary>
    /// Sign out from a server
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern void omniClientSignOut(
        [MarshalAs(UnmanagedType.LPStr)] string url);

    #endregion

    #region File Operations

    /// <summary>
    /// Write a file to Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientWriteFile(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        ref OmniClientContent content,
        IntPtr userData,
        OmniClientWriteFileCallback callback,
        [MarshalAs(UnmanagedType.LPStr)] string? message);

    /// <summary>
    /// Read a file from Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientReadFile(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientReadFileCallback callback);

    /// <summary>
    /// Delete a file or folder from Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientDelete(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientDeleteCallback callback);

    #endregion

    #region Directory Operations

    /// <summary>
    /// Create a folder on Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientCreateFolder(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientCreateFolderCallback callback);

    /// <summary>
    /// List files in a folder on Nucleus
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientList(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientListCallback callback);

    /// <summary>
    /// Get information about a file or folder
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientStat(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientStatCallback callback);

    /// <summary>
    /// Get server information
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    public static extern uint omniClientGetServerInfo(
        [MarshalAs(UnmanagedType.LPStr)] string url,
        IntPtr userData,
        OmniClientGetServerInfoCallback callback);

    #endregion

    #region Synchronization

    /// <summary>
    /// Wait for a specific request to complete
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern OmniClientResult omniClientWait(uint requestId);

    /// <summary>
    /// Process live updates (should be called regularly)
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientLiveProcess();

    /// <summary>
    /// Wait for all pending live updates to complete
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientLiveWaitForPendingUpdates();

    #endregion

    #region Memory Management

    /// <summary>
    /// Free content buffer allocated by the library
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void omniClientFreeContent(ref OmniClientContent content);

    /// <summary>
    /// Allocate content buffer
    /// </summary>
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern OmniClientContent omniClientAllocContent(ulong size);

    #endregion

    #region Helpers

    /// <summary>
    /// Helper to marshal a string pointer from unmanaged memory
    /// </summary>
    public static string? MarshalString(IntPtr ptr)
    {
        return ptr != IntPtr.Zero ? Marshal.PtrToStringAnsi(ptr) : null;
    }

    /// <summary>
    /// Helper to create OmniClientContent from a byte array
    /// </summary>
    public static OmniClientContent CreateContent(byte[] data)
    {
        var content = new OmniClientContent
        {
            Size = (ulong)data.Length,
            Buffer = Marshal.AllocHGlobal(data.Length),
            Version = IntPtr.Zero
        };
        Marshal.Copy(data, 0, content.Buffer, data.Length);
        return content;
    }

    /// <summary>
    /// Helper to free OmniClientContent created by CreateContent
    /// </summary>
    public static void FreeContent(ref OmniClientContent content)
    {
        if (content.Buffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(content.Buffer);
            content.Buffer = IntPtr.Zero;
        }
    }

    #endregion
}
