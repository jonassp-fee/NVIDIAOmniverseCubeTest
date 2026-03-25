using System.Runtime.InteropServices;
using System.Text;
using OmniverseConnector.Native;

namespace OmniverseConnector;

/// <summary>
/// High-level wrapper for the Omniverse Client Library providing a clean, async-friendly API
/// </summary>
public class OmniverseClient : IDisposable
{
    private bool _initialized = false;
    private bool _disposed = false;
    private readonly object _lock = new();
    
    // Keep references to delegates to prevent garbage collection
    private OmniClientNative.OmniClientAuthCallback? _authCallback;
    private OmniClientNative.OmniClientConnectionStatusCallback? _connectionStatusCallback;
    private OmniClientNative.OmniClientAuthenticationMessageBoxCallback? _authMessageBoxCallback;
    private OmniClientNative.OmniClientAuthDeviceFlowCallback? _authDeviceFlowCallback;
    private uint _authCallbackHandle;
    private uint _connectionStatusCallbackHandle;
    private uint _deviceFlowCallbackHandle;
    
    private string? _username;
    private string? _password;
    private string? _token;
    
    // Connection tracking
    private readonly Dictionary<string, OmniClientNative.OmniClientConnectionStatus> _connectionStatus = new();
    private readonly Dictionary<string, TaskCompletionSource<bool>> _connectionWaiters = new();

    /// <summary>
    /// Event raised when connection status changes
    /// </summary>
    public event EventHandler<ConnectionStatusEventArgs>? ConnectionStatusChanged;

    /// <summary>
    /// Initialize the Omniverse Client Library
    /// </summary>
    /// <param name="productName">Name of your application</param>
    /// <param name="productVersion">Version of your application</param>
    /// <param name="disableHub">If true, disables Omniverse Hub dependency</param>
    public void Initialize(string productName, string productVersion, bool disableHub = true)
    {
        lock (_lock)
        {
            if (_initialized)
            {
                return;
            }

            // Disable Hub if requested (useful when Hub is not installed)
            if (disableHub)
            {
                Environment.SetEnvironmentVariable("OMNICLIENT_HUB_MODE", "0");
            }

            Console.WriteLine($"Initializing Omniverse Client Library (Kit SDK version)");
            
            // Try initialization - Kit SDK might auto-initialize or use different version scheme
            try
            {
                // Some versions auto-initialize on first use, so we'll try without checking return value
                OmniClientNative.omniClientInitialize(OmniClientNative.kOmniClientVersion);
                OmniClientNative.omniClientSetProductInfo(productName, productVersion);
                Console.WriteLine("Library initialization called (auto-init may occur on first operation)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Initialize call failed ({ex.Message}), proceeding anyway (library may auto-initialize)");
            }

            // Suppress GUI authentication dialogs to force programmatic auth
            _authMessageBoxCallback = OnAuthMessageBoxCallback;
            try
            {
                OmniClientNative.omniClientSetAuthenticationMessageBoxCallback(IntPtr.Zero, _authMessageBoxCallback);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Warning: Could not set auth message box callback: {ex.Message}");
            }

            // Configure retry behavior for faster failure on invalid servers
            var retryBehavior = new OmniClientNative.OmniClientRetryBehavior
            {
                InitialDelayMs = 1000,
                BackoffMultiplierMs = 500,
                MaxRetries = 3
            };
            OmniClientNative.omniClientSetRetries(retryBehavior);

            _initialized = true;
            Console.WriteLine("Omniverse Client Library initialized successfully");
        }
    }

    /// <summary>
    /// Set authentication token (JWT) for authentication
    /// </summary>
    public void SetAuthToken(string token)
    {
        _token = token;
        _username = null;
        _password = null;

        if (_authCallback == null)
        {
            // Create and register the authentication callback
            _authCallback = OnAuthCallback;
            _authCallbackHandle = OmniClientNative.omniClientRegisterAuthCallback(IntPtr.Zero, _authCallback);
        }

        if (_connectionStatusCallback == null)
        {
            // Register connection status callback
            _connectionStatusCallback = OnConnectionStatusCallback;
            _connectionStatusCallbackHandle = OmniClientNative.omniClientRegisterConnectionStatusCallback(IntPtr.Zero, _connectionStatusCallback);
        }
        
        // Process any pending callbacks to ensure authentication is registered
        OmniClientNative.omniClientLiveProcess();
        Thread.Sleep(500);
        OmniClientNative.omniClientLiveProcess();
    }

    /// <summary>
    /// Enable browser-based authentication (Device Flow)
    /// This opens a browser window for the user to login, just like the Python examples!
    /// </summary>
    public void EnableBrowserAuthentication()
    {
        Console.WriteLine("Enabling browser-based authentication...");
        
        if (_authDeviceFlowCallback == null)
        {
            _authDeviceFlowCallback = OnDeviceFlowCallback;
            _deviceFlowCallbackHandle = OmniClientNative.omniClientRegisterAuthDeviceFlowCallback(IntPtr.Zero, _authDeviceFlowCallback);
        }

        if (_connectionStatusCallback == null)
        {
            _connectionStatusCallback = OnConnectionStatusCallback;
            _connectionStatusCallbackHandle = OmniClientNative.omniClientRegisterConnectionStatusCallback(IntPtr.Zero, _connectionStatusCallback);
        }

        Console.WriteLine("✓ Browser authentication enabled");
        Console.WriteLine("  When you try to access the server, a browser will open for you to login");
        
        // Process any pending callbacks
        OmniClientNative.omniClientLiveProcess();
    }

    /// <summary>
    /// Device flow callback - opens browser for authentication
    /// </summary>
    private void OnDeviceFlowCallback(IntPtr userData, string url, string userCode, string verificationUrl)
    {
        Console.WriteLine();
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ BROWSER AUTHENTICATION REQUIRED                                              ║");
        Console.WriteLine("╠══════════════════════════════════════════════════════════════════════════════╣");
        Console.WriteLine($"║ Opening browser for authentication...                                        ║");
        Console.WriteLine($"║                                                                              ║");
        Console.WriteLine($"║ URL: {verificationUrl.PadRight(58)} ║");
        Console.WriteLine($"║ User Code: {userCode.PadRight(55)} ║");
        Console.WriteLine($"║                                                                              ║");
        Console.WriteLine($"║ Please login in the browser window that just opened.                        ║");
        Console.WriteLine($"║ If the browser didn't open, visit the URL above manually.                   ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        try
        {
            // Open browser for authentication
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = verificationUrl,
                UseShellExecute = true
            });
            Console.WriteLine("✓ Browser opened successfully");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Could not automatically open browser: {ex.Message}");
            Console.WriteLine($"  Please manually visit: {verificationUrl}");
            Console.WriteLine($"  And enter code: {userCode}");
        }
    }

    /// <summary>
    /// Set credentials for authentication
    /// </summary>
    public void SetCredentials(string username, string password)
    {
        _username = username;
        _password = password;

        if (_authCallback == null)
        {
            // Create and register the authentication callback
            _authCallback = OnAuthCallback;
            _authCallbackHandle = OmniClientNative.omniClientRegisterAuthCallback(IntPtr.Zero, _authCallback);
        }

        if (_connectionStatusCallback == null)
        {
            // Register connection status callback
            _connectionStatusCallback = OnConnectionStatusCallback;
            _connectionStatusCallbackHandle = OmniClientNative.omniClientRegisterConnectionStatusCallback(IntPtr.Zero, _connectionStatusCallback);
        }
        
        // Process any pending callbacks to ensure authentication is registered
        OmniClientNative.omniClientLiveProcess();
        
        // Give callbacks time to be fully registered
        Thread.Sleep(500);
        OmniClientNative.omniClientLiveProcess();
    }
    
    /// <summary>
    /// Test basic connectivity without requiring authentication callback
    /// </summary>
    public async Task<bool> TestConnectivityAsync(string serverUrl)
    {
        ThrowIfNotInitialized();
        
        Console.WriteLine($"Testing basic connectivity to: {serverUrl}");
        
        // Try a simple list operation on the root
        var (result, _) = await ListAsync($"{serverUrl}/");
        
        Console.WriteLine($"Test result: {result}");
        
        return result == OmniClientNative.OmniClientResult.Ok || 
               result == OmniClientNative.OmniClientResult.ErrorNotFound;
    }

    /// <summary>
    /// Wait for connection to a server to be established
    /// </summary>
    /// <param name="serverUrl">The server URL (e.g., "omniverse://[::1]")</param>
    /// <param name="timeoutMs">Timeout in milliseconds (default: 10000ms = 10 seconds)</param>
    public async Task<bool> WaitForConnectionAsync(string serverUrl, int timeoutMs = 10000)
    {
        ThrowIfNotInitialized();
        
        lock (_lock)
        {
            // Check if already connected
            if (_connectionStatus.TryGetValue(serverUrl, out var status))
            {
                if (status == OmniClientNative.OmniClientConnectionStatus.Connected)
                {
                    Console.WriteLine($"Already connected to {serverUrl}");
                    return true;
                }
            }
            
            // Create a waiter if not exists
            if (!_connectionWaiters.ContainsKey(serverUrl))
            {
                _connectionWaiters[serverUrl] = new TaskCompletionSource<bool>();
            }
        }
        
        Console.WriteLine($"Waiting for connection to {serverUrl} (timeout: {timeoutMs}ms)...");
        
        // Trigger connection by attempting a stat operation on the root
        // This will initiate authentication if needed
        _ = Task.Run(async () => 
        {
            try
            {
                await StatAsync($"{serverUrl}/");
            }
            catch
            {
                // Ignore errors - we just want to trigger the connection
            }
        });
        
        // Process callbacks periodically while waiting
        var processingTask = Task.Run(async () =>
        {
            var waiter = _connectionWaiters[serverUrl];
            while (!waiter.Task.IsCompleted)
            {
                OmniClientNative.omniClientLiveProcess();
                await Task.Delay(100);
            }
        });
        
        try
        {
            // Wait for connection with timeout
            using var cts = new CancellationTokenSource(timeoutMs);
            var waiter = _connectionWaiters[serverUrl];
            
            // Register cancellation
            cts.Token.Register(() => 
            {
                waiter.TrySetException(new TimeoutException($"Connection to {serverUrl} timed out after {timeoutMs}ms"));
            });
            
            bool result = await waiter.Task;
            Console.WriteLine($"✓ Connection to {serverUrl} established");
            return result;
        }
        catch (TimeoutException)
        {
            Console.WriteLine($"⚠ Connection timeout for {serverUrl}");
            lock (_lock)
            {
                _connectionWaiters.Remove(serverUrl);
            }
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"⚠ Connection error for {serverUrl}: {ex.Message}");
            lock (_lock)
            {
                _connectionWaiters.Remove(serverUrl);
            }
            throw;
        }
    }

    /// <summary>
    /// Authentication message box callback - suppress GUI and force programmatic auth
    /// </summary>
    private bool OnAuthMessageBoxCallback(IntPtr userData, string serverUrl, string message)
    {
        Console.WriteLine($"Auth message box suppressed for: {serverUrl}");
        // Return false to suppress GUI and use programmatic auth callback instead
        return false;
    }

    /// <summary>
    /// Authentication callback implementation
    /// </summary>
    private bool OnAuthCallback(IntPtr userData, string serverUrl, ref OmniClientNative.OmniClientCredentials credentials)
    {
        // Prefer token over username/password if available
        if (!string.IsNullOrEmpty(_token))
        {
            credentials.Token = Marshal.StringToHGlobalAnsi(_token);
            credentials.Username = IntPtr.Zero;
            credentials.Password = IntPtr.Zero;
            credentials.Abort = false;
            
            Console.WriteLine($"✓ Providing JWT token authentication");
            return true;
        }
        
        if (string.IsNullOrEmpty(_username) || string.IsNullOrEmpty(_password))
        {
            Console.WriteLine("⚠ No credentials configured - authentication will fail");
            return false;
        }

        // Allocate unmanaged memory for username and password
        credentials.Username = Marshal.StringToHGlobalAnsi(_username);
        credentials.Password = Marshal.StringToHGlobalAnsi(_password);
        credentials.Token = IntPtr.Zero;
        credentials.Abort = false;

        Console.WriteLine($"✓ Providing credentials for user: {_username}");
        return true;
    }

    /// <summary>
    /// Connection status callback implementation
    /// </summary>
    private void OnConnectionStatusCallback(IntPtr userData, string url, OmniClientNative.OmniClientConnectionStatus status)
    {
        string statusMsg = status switch
        {
            OmniClientNative.OmniClientConnectionStatus.Connecting => "Connecting",
            OmniClientNative.OmniClientConnectionStatus.Connected => "✓ CONNECTED!",
            OmniClientNative.OmniClientConnectionStatus.ConnectError => "✗ Connection Error",
            OmniClientNative.OmniClientConnectionStatus.Disconnected => "Disconnected",
            OmniClientNative.OmniClientConnectionStatus.SignedOut => "Signed Out",
            OmniClientNative.OmniClientConnectionStatus.AuthAbort => "✗ Auth Aborted",
            OmniClientNative.OmniClientConnectionStatus.AuthCancelled => "✗ Auth Cancelled",
            OmniClientNative.OmniClientConnectionStatus.AuthError => "✗ Auth Error",
            OmniClientNative.OmniClientConnectionStatus.AuthFailed => "✗ AUTH FAILED - Server rejected credentials!",
            OmniClientNative.OmniClientConnectionStatus.ServerIncompatible => "✗ Server Incompatible",
            OmniClientNative.OmniClientConnectionStatus.InvalidHost => "✗ Invalid Host",
            _ => $"Unknown status: {(int)status}"
        };
        
        Console.WriteLine($"Connection status for {url}: {statusMsg}");
        
        lock (_lock)
        {
            _connectionStatus[url] = status;
            
            // If connection is established, notify any waiters
            if (status == OmniClientNative.OmniClientConnectionStatus.Connected)
            {
                if (_connectionWaiters.TryGetValue(url, out var waiter))
                {
                    waiter.TrySetResult(true);
                    _connectionWaiters.Remove(url);
                }
            }
            else if (status == OmniClientNative.OmniClientConnectionStatus.ConnectError ||
                     status == OmniClientNative.OmniClientConnectionStatus.AuthError ||
                     status == OmniClientNative.OmniClientConnectionStatus.AuthFailed ||
                     status == OmniClientNative.OmniClientConnectionStatus.AuthAbort ||
                     status == OmniClientNative.OmniClientConnectionStatus.AuthCancelled ||
                     status == OmniClientNative.OmniClientConnectionStatus.ServerIncompatible ||
                     status == OmniClientNative.OmniClientConnectionStatus.InvalidHost)
            {
                if (_connectionWaiters.TryGetValue(url, out var waiter))
                {
                    waiter.TrySetException(new InvalidOperationException($"Connection to {url} failed: {status}"));
                    _connectionWaiters.Remove(url);
                }
            }
        }
        
        ConnectionStatusChanged?.Invoke(this, new ConnectionStatusEventArgs(url, status));
    }

    /// <summary>
    /// Write a file to Nucleus (async wrapper)
    /// </summary>
    public async Task<OmniClientNative.OmniClientResult> WriteFileAsync(string url, byte[] content, string? commitMessage = null)
    {
        ThrowIfNotInitialized();

        // Try the operation, with retry logic for authentication delays
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var tcs = new TaskCompletionSource<OmniClientNative.OmniClientResult>();
            var omniContent = OmniClientNative.CreateContent(content);

            try
            {
                OmniClientNative.OmniClientWriteFileCallback callback = (IntPtr userData, OmniClientNative.OmniClientResult result) =>
                {
                    try
                    {
                        Console.WriteLine($"Write file result: {result}");
                        tcs.SetResult(result);
                    }
                    finally
                    {
                        OmniClientNative.FreeContent(ref omniContent);
                    }
                };

                // Keep the callback alive with GCHandle
                var handle = GCHandle.Alloc(callback);
                try
                {
                    if (attempt == 0)
                    {
                        Console.WriteLine($"Writing file to: {url}");
                    }
                    else
                    {
                        Console.WriteLine($"Retrying file write (attempt {attempt + 1}/3)...");
                    }
                    
                    uint requestId = OmniClientNative.omniClientWriteFile(url, ref omniContent, IntPtr.Zero, callback, commitMessage);
                    
                    if (requestId == 0)
                    {
                        OmniClientNative.FreeContent(ref omniContent);
                        throw new InvalidOperationException("Failed to initiate write request");
                    }
                    
                    // Wait for the result
                    var result = await tcs.Task;
                    
                    // Process live updates to broadcast changes to connected viewers
                    if (result == OmniClientNative.OmniClientResult.Ok)
                    {
                        OmniClientNative.omniClientLiveProcess();
                    }
                    
                    // If access denied on first attempt, it might be because authentication hasn't completed yet
                    if (result == OmniClientNative.OmniClientResult.ErrorAccessDenied && attempt < 2)
                    {
                        Console.WriteLine("Access denied - waiting for authentication to complete...");
                        await Task.Delay(2000); // Wait 2 seconds for authentication
                        OmniClientNative.omniClientLiveProcess(); // Process pending callbacks
                        continue; // Retry
                    }
                    
                    return result;
                }
                finally
                {
                    handle.Free();
                }
            }
            catch (Exception ex)
            {
                OmniClientNative.FreeContent(ref omniContent);
                if (attempt == 2) throw;
                
                Console.WriteLine($"Write error: {ex.Message} - retrying...");
                await Task.Delay(2000);
                OmniClientNative.omniClientLiveProcess();
            }
        }

        return OmniClientNative.OmniClientResult.ErrorAccessDenied;
    }

    /// <summary>
    /// Read a file from Nucleus (async wrapper)
    /// </summary>
    public Task<(OmniClientNative.OmniClientResult Result, byte[]? Data)> ReadFileAsync(string url)
    {
        ThrowIfNotInitialized();

        var tcs = new TaskCompletionSource<(OmniClientNative.OmniClientResult, byte[]?)>();

        OmniClientNative.OmniClientReadFileCallback callback = 
            (IntPtr userData, OmniClientNative.OmniClientResult result, string version, ref OmniClientNative.OmniClientContent content) =>
        {
            try
            {
                Console.WriteLine($"Read file result: {result}");
                
                if (result == OmniClientNative.OmniClientResult.Ok && content.Size > 0)
                {
                    byte[] data = new byte[content.Size];
                    Marshal.Copy(content.Buffer, data, 0, (int)content.Size);
                    tcs.SetResult((result, data));
                }
                else
                {
                    tcs.SetResult((result, null));
                }
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        };

        var handle = GCHandle.Alloc(callback);
        try
        {
            Console.WriteLine($"Reading file from: {url}");
            uint requestId = OmniClientNative.omniClientReadFile(url, IntPtr.Zero, callback);
            
            if (requestId == 0)
            {
                tcs.SetException(new InvalidOperationException("Failed to initiate read request"));
            }
        }
        finally
        {
            _ = tcs.Task.ContinueWith(_ => handle.Free());
        }

        return tcs.Task;
    }

    /// <summary>
    /// Create a folder on Nucleus (async wrapper)
    /// </summary>
    public async Task<OmniClientNative.OmniClientResult> CreateFolderAsync(string url)
    {
        ThrowIfNotInitialized();

        // Try the operation, with retry logic for authentication delays
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var tcs = new TaskCompletionSource<OmniClientNative.OmniClientResult>();

            OmniClientNative.OmniClientCreateFolderCallback callback = (IntPtr userData, OmniClientNative.OmniClientResult result) =>
            {
                Console.WriteLine($"Create folder result: {result}");
                tcs.SetResult(result);
            };

            var handle = GCHandle.Alloc(callback);
            try
            {
                if (attempt == 0)
                {
                    Console.WriteLine($"Creating folder: {url}");
                }
                else
                {
                    Console.WriteLine($"Retrying folder creation (attempt {attempt + 1}/3)...");
                }
                
                uint requestId = OmniClientNative.omniClientCreateFolder(url, IntPtr.Zero, callback);
                
                if (requestId == 0)
                {
                    throw new InvalidOperationException("Failed to initiate create folder request");
                }
                
                // Wait for the result
                var result = await tcs.Task;
                
                // If access denied on first attempt, it might be because authentication hasn't completed yet
                if (result == OmniClientNative.OmniClientResult.ErrorAccessDenied && attempt < 2)
                {
                    Console.WriteLine("Access denied - waiting for authentication to complete...");
                    await Task.Delay(2000); // Wait 2 seconds for authentication
                    OmniClientNative.omniClientLiveProcess(); // Process pending callbacks
                    continue; // Retry
                }
                
                return result;
            }
            finally
            {
                handle.Free();
            }
        }

        return OmniClientNative.OmniClientResult.ErrorAccessDenied;
    }

    /// <summary>
    /// Delete a file or folder from Nucleus (async wrapper)
    /// </summary>
    public Task<OmniClientNative.OmniClientResult> DeleteAsync(string url)
    {
        ThrowIfNotInitialized();

        var tcs = new TaskCompletionSource<OmniClientNative.OmniClientResult>();

        OmniClientNative.OmniClientDeleteCallback callback = (IntPtr userData, OmniClientNative.OmniClientResult result) =>
        {
            Console.WriteLine($"Delete result: {result}");
            tcs.SetResult(result);
        };

        var handle = GCHandle.Alloc(callback);
        try
        {
            Console.WriteLine($"Deleting: {url}");
            uint requestId = OmniClientNative.omniClientDelete(url, IntPtr.Zero, callback);
            
            if (requestId == 0)
            {
                tcs.SetException(new InvalidOperationException("Failed to initiate delete request"));
            }
        }
        finally
        {
            _ = tcs.Task.ContinueWith(_ => handle.Free());
        }

        return tcs.Task;
    }

    /// <summary>
    /// List files in a folder on Nucleus (async wrapper)
    /// </summary>
    public Task<(OmniClientNative.OmniClientResult Result, List<FileEntry>? Entries)> ListAsync(string url)
    {
        ThrowIfNotInitialized();

        var tcs = new TaskCompletionSource<(OmniClientNative.OmniClientResult, List<FileEntry>?)>();

        OmniClientNative.OmniClientListCallback callback = (IntPtr userData, OmniClientNative.OmniClientResult result, uint numEntries, IntPtr entriesPtr) =>
        {
            try
            {
                Console.WriteLine($"List result: {result}, entries: {numEntries}");
                
                if (result == OmniClientNative.OmniClientResult.Ok && numEntries > 0)
                {
                    var entries = new List<FileEntry>();
                    int structSize = Marshal.SizeOf<OmniClientNative.OmniClientListEntry>();
                    
                    for (int i = 0; i < numEntries; i++)
                    {
                        IntPtr entryPtr = IntPtr.Add(entriesPtr, i * structSize);
                        var entry = Marshal.PtrToStructure<OmniClientNative.OmniClientListEntry>(entryPtr);
                        
                        entries.Add(new FileEntry
                        {
                            RelativePath = OmniClientNative.MarshalString(entry.RelativePath) ?? "",
                            Flags = entry.Flags,
                            Size = entry.Size,
                            ModifiedTime = DateTimeOffset.FromUnixTimeMilliseconds((long)(entry.ModifiedTimeNs / 1_000_000)),
                            IsFolder = (entry.Flags & OmniClientNative.OmniClientItemFlags.IsFolder) != 0
                        });
                    }
                    
                    tcs.SetResult((result, entries));
                }
                else
                {
                    tcs.SetResult((result, null));
                }
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        };

        var handle = GCHandle.Alloc(callback);
        try
        {
            Console.WriteLine($"Listing folder: {url}");
            uint requestId = OmniClientNative.omniClientList(url, IntPtr.Zero, callback);
            
            if (requestId == 0)
            {
                tcs.SetException(new InvalidOperationException("Failed to initiate list request"));
            }
        }
        finally
        {
            _ = tcs.Task.ContinueWith(_ => handle.Free());
        }

        return tcs.Task;
    }

    /// <summary>
    /// Get server information
    /// </summary>
    public Task<(OmniClientNative.OmniClientResult Result, ServerInfo? Info)> GetServerInfoAsync(string url)
    {
        ThrowIfNotInitialized();

        var tcs = new TaskCompletionSource<(OmniClientNative.OmniClientResult, ServerInfo?)>();

        OmniClientNative.OmniClientGetServerInfoCallback callback = 
            (IntPtr userData, OmniClientNative.OmniClientResult result, ref OmniClientNative.OmniClientServerInfo serverInfo) =>
        {
            try
            {
                Console.WriteLine($"Get server info result: {result}");
                
                if (result == OmniClientNative.OmniClientResult.Ok)
                {
                    try
                    {
                        var info = new ServerInfo
                        {
                            AuthenticationRequired = serverInfo.AuthenticationRequired,
                            Username = OmniClientNative.MarshalString(serverInfo.Username) ?? "unknown"
                        };
                        tcs.SetResult((result, info));
                    }
                    catch (Exception innerEx)
                    {
                        Console.WriteLine($"Error marshaling server info: {innerEx.Message}");
                        tcs.SetResult((result, null));
                    }
                }
                else
                {
                    tcs.SetResult((result, null));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Server info callback exception: {ex.Message}");
                tcs.SetException(ex);
            }
        };

        var handle = GCHandle.Alloc(callback);
        try
        {
            Console.WriteLine($"Getting server info for: {url}");
            uint requestId = OmniClientNative.omniClientGetServerInfo(url, IntPtr.Zero, callback);
            
            if (requestId == 0)
            {
                tcs.SetException(new InvalidOperationException("Failed to initiate get server info request"));
            }
        }
        finally
        {
            _ = tcs.Task.ContinueWith(_ => handle.Free());
        }

        return tcs.Task;
    }

    /// <summary>
    /// Get information about a file or folder
    /// </summary>
    public Task<(OmniClientNative.OmniClientResult Result, FileEntry? Entry)> StatAsync(string url)
    {
        ThrowIfNotInitialized();

        var tcs = new TaskCompletionSource<(OmniClientNative.OmniClientResult, FileEntry?)>();

        OmniClientNative.OmniClientStatCallback callback = 
            (IntPtr userData, OmniClientNative.OmniClientResult result, ref OmniClientNative.OmniClientStatResult stat) =>
        {
            try
            {
                Console.WriteLine($"Stat result: {result}");
                
                if (result == OmniClientNative.OmniClientResult.Ok)
                {
                    var entry = new FileEntry
                    {
                        RelativePath = OmniClientNative.MarshalString(stat.Path) ?? "",
                        Flags = stat.Flags,
                        Size = stat.Size,
                        ModifiedTime = DateTimeOffset.FromUnixTimeMilliseconds((long)(stat.ModifiedTimeNs / 1_000_000)),
                        IsFolder = (stat.Flags & OmniClientNative.OmniClientItemFlags.IsFolder) != 0
                    };
                    
                    tcs.SetResult((result, entry));
                }
                else
                {
                    tcs.SetResult((result, null));
                }
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        };

        var handle = GCHandle.Alloc(callback);
        try
        {
            Console.WriteLine($"Getting stats for: {url}");
            
            uint requestId = OmniClientNative.omniClientStat(url, IntPtr.Zero, callback);
            
            if (requestId == 0)
            {
                tcs.SetException(new InvalidOperationException("Failed to initiate stat request"));
            }
        }
        finally
        {
            _ = tcs.Task.ContinueWith(_ => handle.Free());
        }

        return tcs.Task;
    }

    private void ThrowIfNotInitialized()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("OmniverseClient is not initialized. Call Initialize() first.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_lock)
        {
            if (_initialized)
            {
                Console.WriteLine("Shutting down Omniverse Client Library");
                
                // Wait for pending updates
                OmniClientNative.omniClientLiveWaitForPendingUpdates();

                // Unregister callbacks
                if (_authCallbackHandle != 0)
                {
                    OmniClientNative.omniClientUnregisterCallback(_authCallbackHandle);
                }
                if (_connectionStatusCallbackHandle != 0)
                {
                    OmniClientNative.omniClientUnregisterCallback(_connectionStatusCallbackHandle);
                }
                if (_deviceFlowCallbackHandle != 0)
                {
                    OmniClientNative.omniClientUnregisterCallback(_deviceFlowCallbackHandle);
                }

                OmniClientNative.omniClientShutdown();
                _initialized = false;
                _disposed = true;
                
                Console.WriteLine("Omniverse Client Library shut down");
            }
        }
    }
}

/// <summary>
/// Represents a file or folder entry on Nucleus
/// </summary>
public class FileEntry
{
    public required string RelativePath { get; init; }
    public OmniClientNative.OmniClientItemFlags Flags { get; init; }
    public ulong Size { get; init; }
    public DateTimeOffset ModifiedTime { get; init; }
    public bool IsFolder { get; init; }

    public override string ToString()
    {
        string type = IsFolder ? "[DIR]" : "[FILE]";
        return $"{type} {RelativePath} ({Size} bytes, modified: {ModifiedTime})";
    }
}

/// <summary>
/// Server information
/// </summary>
public class ServerInfo
{
    public bool AuthenticationRequired { get; init; }
    public string? Username { get; init; }
}

/// <summary>
/// Event args for connection status changes
/// </summary>
public class ConnectionStatusEventArgs : EventArgs
{
    public string Url { get; }
    public OmniClientNative.OmniClientConnectionStatus Status { get; }

    public ConnectionStatusEventArgs(string url, OmniClientNative.OmniClientConnectionStatus status)
    {
        Url = url;
        Status = status;
    }
}
