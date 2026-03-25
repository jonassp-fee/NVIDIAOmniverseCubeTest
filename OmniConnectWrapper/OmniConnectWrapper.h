// OmniConnectWrapper.h
// Minimal C wrapper around Omniverse Connect SDK for C# P/Invoke

#pragma once

#ifdef OMNICONNECTWRAPPER_EXPORTS
#define WRAPPER_API __declspec(dllexport)
#else
#define WRAPPER_API __declspec(dllimport)
#endif

#ifdef __cplusplus
extern "C" {
#endif

// Opaque handles for C++ objects
typedef void* ConnectStageHandle;
typedef void* ConnectLiveSessionHandle;

// Result codes
typedef enum {
    CONNECT_SUCCESS = 0,
    CONNECT_ERROR_NOT_INITIALIZED = 1,
    CONNECT_ERROR_INVALID_HANDLE = 2,
    CONNECT_ERROR_INVALID_URI = 3,
    CONNECT_ERROR_SESSION_FAILED = 4,
    CONNECT_ERROR_PRIM_NOT_FOUND = 5,
    CONNECT_ERROR_GENERIC = 99
} ConnectResult;

//-----------------------------------------------------------------------------
// Initialization
//-----------------------------------------------------------------------------

/// Initialize the Omniverse Connect SDK
/// Returns: CONNECT_SUCCESS on success, error code otherwise
WRAPPER_API ConnectResult ConnectCore_Initialize(bool verbose);

/// Check if initialized
WRAPPER_API bool ConnectCore_IsInitialized();

/// Shutdown the Connect SDK (call on exit)
WRAPPER_API void ConnectCore_Shutdown();

//-----------------------------------------------------------------------------
// Stage Operations
//-----------------------------------------------------------------------------

/// Open a USD stage from Nucleus
/// @param stageUrl: Full Omniverse URL (e.g., "omniverse://localhost/path/to/scene.usd")
/// @param outHandle: Receives the stage handle
/// Returns: CONNECT_SUCCESS on success
WRAPPER_API ConnectResult ConnectStage_Open(const char* stageUrl, ConnectStageHandle* outHandle);

/// Close a stage and release resources
WRAPPER_API void ConnectStage_Close(ConnectStageHandle handle);

//-----------------------------------------------------------------------------
// Live Session Operations
//-----------------------------------------------------------------------------

/// Create a live session for the stage
/// @param stageHandle: Valid stage handle
/// @param outSessionHandle: Receives the live session handle
/// Returns: CONNECT_SUCCESS on success
WRAPPER_API ConnectResult ConnectLiveSession_Create(
    ConnectStageHandle stageHandle, 
    ConnectLiveSessionHandle* outSessionHandle);

/// Join or create a live session
/// @param sessionHandle: Valid session handle
/// @param sessionName: Name of the session to join/create
/// Returns: CONNECT_SUCCESS on success
WRAPPER_API ConnectResult ConnectLiveSession_Join(
    ConnectLiveSessionHandle sessionHandle,
    const char* sessionName);

/// Leave and clean up the live session
WRAPPER_API void ConnectLiveSession_Close(ConnectLiveSessionHandle sessionHandle);

//-----------------------------------------------------------------------------
// Transform Operations
//-----------------------------------------------------------------------------

/// Set a prim's local transform (rotation only, keeps position/scale)
/// @param stageHandle: Valid stage handle
/// @param primPath: USD prim path (e.g., "/World/MyCube")
/// @param rotX, rotY, rotZ: Rotation in degrees (XYZ Euler angles)
/// Returns: CONNECT_SUCCESS on success
WRAPPER_API ConnectResult ConnectPrim_SetRotation(
    ConnectStageHandle stageHandle,
    const char* primPath,
    double rotX,
    double rotY,
    double rotZ);

/// Set a prim's complete local transform
/// @param stageHandle: Valid stage handle  
/// @param primPath: USD prim path
/// @param posX, posY, posZ: Translation
/// @param rotX, rotY, rotZ: Rotation in degrees
/// @param scaleX, scaleY, scaleZ: Scale
/// Returns: CONNECT_SUCCESS on success
WRAPPER_API ConnectResult ConnectPrim_SetTransform(
    ConnectStageHandle stageHandle,
    const char* primPath,
    double posX, double posY, double posZ,
    double rotX, double rotY, double rotZ,
    double scaleX, double scaleY, double scaleZ);

//-----------------------------------------------------------------------------
// Live Update Processing
//-----------------------------------------------------------------------------

/// Process live updates - call this after making changes
/// This broadcasts changes to other clients
WRAPPER_API void ConnectLive_Process();

/// Wait for all pending live updates to complete
WRAPPER_API void ConnectLive_WaitForPendingUpdates();

#ifdef __cplusplus
}
#endif
