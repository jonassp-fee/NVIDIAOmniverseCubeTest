using System;
using OmniverseConnector.Native;

namespace OmniverseConnector;

/// <summary>
/// High-level wrapper for Omniverse Live Sessions
/// Provides proper resource management and a clean C# API
/// </summary>
public class OmniLiveSession : IDisposable
{
    private OmniConnectNative.ConnectStageHandle _stageHandle;
    private OmniConnectNative.ConnectLiveSessionHandle _sessionHandle;
    private bool _disposed = false;
    private string _stageUrl = string.Empty;
    private string _sessionName = string.Empty;
    private bool _batchMode = false;  // When true, don't auto-process after each update

    /// <summary>
    /// Initialize the Omniverse Connect SDK (call once at startup)
    /// </summary>
    public static OmniConnectNative.ConnectResult Initialize(bool verbose = false)
    {
        Console.WriteLine($"Initializing Omniverse Connect SDK (verbose: {verbose})...");
        var result = OmniConnectNative.ConnectCore_Initialize(verbose);
        
        if (result == OmniConnectNative.ConnectResult.Success)
        {
            Console.WriteLine("✓ Connect SDK initialized successfully");
        }
        else
        {
            Console.WriteLine($"✗ Connect SDK initialization failed: {result}");
        }
        
        return result;
    }

    /// <summary>
    /// Check if Connect SDK is initialized
    /// </summary>
    public static bool IsInitialized() => OmniConnectNative.ConnectCore_IsInitialized();

    /// <summary>
    /// Shutdown the Connect SDK (call once before exit)
    /// </summary>
    public static void Shutdown()
    {
        Console.WriteLine("Shutting down Omniverse Connect SDK...");
        OmniConnectNative.ConnectCore_Shutdown();
        Console.WriteLine("✓ Connect SDK shutdown complete");
    }

    /// <summary>
    /// Create a live session for an existing stage
    /// </summary>
    /// <param name="stageUrl">Full Omniverse URL (e.g., "omniverse://localhost/path/scene.usd")</param>
    /// <param name="sessionName">Name of the session to join/create</param>
    public static OmniLiveSession? Create(string stageUrl, string sessionName)
    {
        if (!IsInitialized())
        {
            throw new InvalidOperationException("Connect SDK not initialized. Call Initialize() first.");
        }

        var session = new OmniLiveSession
        {
            _stageUrl = stageUrl,
            _sessionName = sessionName
        };

        // Open the stage
        Console.WriteLine($"Opening stage: {stageUrl}");
        var openResult = OmniConnectNative.ConnectStage_Open(stageUrl, out session._stageHandle);
        
        if (openResult != OmniConnectNative.ConnectResult.Success)
        {
            Console.WriteLine($"✗ Failed to open stage: {openResult}");
            return null;
        }
        Console.WriteLine("✓ Stage opened successfully");

        // Create live session
        Console.WriteLine("Creating live session...");
        var createResult = OmniConnectNative.ConnectLiveSession_Create(
            session._stageHandle, 
            out session._sessionHandle);
        
        if (createResult != OmniConnectNative.ConnectResult.Success)
        {
            Console.WriteLine($"✗ Failed to create live session: {createResult}");
            OmniConnectNative.ConnectStage_Close(session._stageHandle);
            return null;
        }
        Console.WriteLine("✓ Live session created");

        // Join the session
        Console.WriteLine($"Joining session: {sessionName}");
        var joinResult = OmniConnectNative.ConnectLiveSession_Join(
            session._sessionHandle, 
            sessionName);
        
        if (joinResult != OmniConnectNative.ConnectResult.Success)
        {
            Console.WriteLine($"✗ Failed to join session: {joinResult}");
            session.Dispose();
            return null;
        }
        Console.WriteLine("✓ Session joined successfully");

        return session;
    }

    /// <summary>
    /// Set rotation of a prim (keeps position and scale)
    /// </summary>
    /// <param name="primPath">USD prim path (e.g., "/World/MyCube")</param>
    /// <param name="rotX">Rotation X in degrees</param>
    /// <param name="rotY">Rotation Y in degrees</param>
    /// <param name="rotZ">Rotation Z in degrees</param>
    public OmniConnectNative.ConnectResult SetRotation(
        string primPath, 
        double rotX, 
        double rotY, 
        double rotZ)
    {
        ThrowIfDisposed();

        var result = OmniConnectNative.ConnectPrim_SetRotation(
            _stageHandle, 
            primPath, 
            rotX, rotY, rotZ);

        if (result == OmniConnectNative.ConnectResult.Success && !_batchMode)
        {
            // Process live updates to broadcast changes (unless in batch mode)
            OmniConnectNative.ConnectLive_Process();
        }

        return result;
    }

    /// <summary>
    /// Set complete transform of a prim
    /// </summary>
    public OmniConnectNative.ConnectResult SetTransform(
        string primPath,
        double posX, double posY, double posZ,
        double rotX, double rotY, double rotZ,
        double scaleX = 1.0, double scaleY = 1.0, double scaleZ = 1.0)
    {
        ThrowIfDisposed();

        var result = OmniConnectNative.ConnectPrim_SetTransform(
            _stageHandle,
            primPath,
            posX, posY, posZ,
            rotX, rotY, rotZ,
            scaleX, scaleY, scaleZ);

        if (result == OmniConnectNative.ConnectResult.Success && !_batchMode)
        {
            // Process live updates to broadcast changes (unless in batch mode)
            OmniConnectNative.ConnectLive_Process();
        }

        return result;
    }
    
    /// <summary>
    /// Enable batch mode - updates won't be processed until you manually call ProcessUpdates()
    /// CRITICAL for performance when updating many objects!
    /// </summary>
    public void EnableBatchMode()
    {
        _batchMode = true;
    }
    
    /// <summary>
    /// Disable batch mode - updates will be processed immediately after each SetTransform
    /// </summary>
    public void DisableBatchMode()
    {
        _batchMode = false;
    }
    
    /// <summary>
    /// Check if batch mode is enabled
    /// </summary>
    public bool IsBatchModeEnabled => _batchMode;

    /// <summary>
    /// Manually process live updates
    /// </summary>
    public void ProcessUpdates()
    {
        ThrowIfDisposed();
        OmniConnectNative.ConnectLive_Process();
    }

    /// <summary>
    /// Wait for all pending live updates to complete
    /// </summary>
    public void WaitForPendingUpdates()
    {
        OmniConnectNative.ConnectLive_WaitForPendingUpdates();
    }

    /// <summary>
    /// Aggressively flush all pending updates with extended wait
    /// Use this when you need to ensure absolutely everything is processed
    /// </summary>
    public void FlushAllUpdates(int waitTimeMs = 3000)
    {
        Console.WriteLine($"    Aggressive flush: {waitTimeMs}ms wait time");
        
        // Multiple processing passes
        for (int i = 0; i < 5; i++)
        {
            OmniConnectNative.ConnectLive_Process();
            System.Threading.Thread.Sleep(100);
        }
        
        // Wait for pending
        OmniConnectNative.ConnectLive_WaitForPendingUpdates();
        
        // Extended wait for Nucleus
        System.Threading.Thread.Sleep(waitTimeMs);
        
        // Final pass
        OmniConnectNative.ConnectLive_Process();
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(OmniLiveSession));
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        Console.WriteLine("Disposing live session...");

        // CRITICAL: Flush all pending updates BEFORE closing
        // This prevents "ghost" updates from continuing after disposal
        Console.WriteLine("  - Processing remaining updates...");
        OmniConnectNative.ConnectLive_Process();
        
        Console.WriteLine("  - Waiting for pending updates (SDK queue)...");
        OmniConnectNative.ConnectLive_WaitForPendingUpdates();
        
        // Give Nucleus time to process its queue
        Console.WriteLine("  - Waiting for Nucleus to process queue (2 seconds)...");
        System.Threading.Thread.Sleep(2000);
        
        // Final processing pass
        Console.WriteLine("  - Final processing pass...");
        OmniConnectNative.ConnectLive_Process();
        System.Threading.Thread.Sleep(500);

        // Close session
        if (_sessionHandle.IsValid)
        {
            Console.WriteLine("  - Closing live session handle...");
            OmniConnectNative.ConnectLiveSession_Close(_sessionHandle);
            _sessionHandle = default;
        }

        // Close stage
        if (_stageHandle.IsValid)
        {
            Console.WriteLine("  - Closing stage handle...");
            OmniConnectNative.ConnectStage_Close(_stageHandle);
            _stageHandle = default;
        }

        _disposed = true;
        Console.WriteLine("✓ Live session fully closed and flushed");
    }
}
