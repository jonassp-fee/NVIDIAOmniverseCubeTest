# OmniConnectWrapper - C Wrapper for Omniverse Connect SDK

This is a minimal C wrapper DLL around the Omniverse Connect SDK, designed to be easily consumed by C# via P/Invoke.

## Purpose

The Connect SDK is a C++ library with complex APIs. This wrapper provides a simple C API with:
- Simple function calls (no C++ classes)
- Opaque handles for lifetime management
- Error codes instead of exceptions
- Minimal surface area - just what's needed for live rotation

## Building

### Prerequisites

1. **Visual Studio 2019 or later** with C++ tools
2. **CMake 3.20+**
3. **Connect Samples built** (`connect-samples` project in parent directory)

### Build Steps

1. Open a command prompt in this directory
2. Run `build.bat`

This will:
- Configure the project with CMake
- Build the Release configuration
- Copy `OmniConnectWrapper.dll` to `src/OmniverseConnector/lib/connect/`

### Manual Build

```cmd
mkdir build
cd build
cmake .. -G "Visual Studio 16 2019" -A x64
cmake --build . --config Release
```

## API Overview

### Initialization
```c
ConnectResult ConnectCore_Initialize(bool verbose);
bool ConnectCore_IsInitialized();
void ConnectCore_Shutdown();
```

### Stage Operations
```c
ConnectResult ConnectStage_Open(const char* stageUrl, ConnectStageHandle* outHandle);
void ConnectStage_Close(ConnectStageHandle handle);
```

### Live Session
```c
ConnectResult ConnectLiveSession_Create(ConnectStageHandle stageHandle, ConnectLiveSessionHandle* outSessionHandle);
ConnectResult ConnectLiveSession_Join(ConnectLiveSessionHandle sessionHandle, const char* sessionName);
void ConnectLiveSession_Close(ConnectLiveSessionHandle sessionHandle);
```

### Transform
```c
ConnectResult ConnectPrim_SetRotation(ConnectStageHandle stageHandle, const char* primPath, 
                                      double rotX, double rotY, double rotZ);
ConnectResult ConnectPrim_SetTransform(ConnectStageHandle stageHandle, const char* primPath,
                                      double posX, double posY, double posZ,
                                      double rotX, double rotY, double rotZ,
                                      double scaleX, double scaleY, double scaleZ);
```

### Live Updates
```c
void ConnectLive_Process();
void ConnectLive_WaitForPendingUpdates();
```

## Error Codes

```c
CONNECT_SUCCESS = 0
CONNECT_ERROR_NOT_INITIALIZED = 1
CONNECT_ERROR_INVALID_HANDLE = 2
CONNECT_ERROR_INVALID_URI = 3
CONNECT_ERROR_SESSION_FAILED = 4
CONNECT_ERROR_PRIM_NOT_FOUND = 5
CONNECT_ERROR_GENERIC = 99
```

## Usage from C#

See `OmniConnectNative.cs` for P/Invoke declarations.
See `OmniLiveSession.cs` for high-level C# wrapper.

Example:
```csharp
// Initialize once
OmniLiveSession.Initialize(verbose: false);

// Create session
using var session = OmniLiveSession.Create(
    "omniverse://localhost/Projects/test/scene.usd",
    "my_session");

if (session == null) {
    Console.WriteLine("Failed to create session");
    return;
}

// Update rotation in loop
for (int i = 0; i < 360; i += 10) {
    session.SetRotation("/World/MyCube", 0, i, 0);
    await Task.Delay(100); // 10 FPS
}

// Cleanup is automatic (IDisposable)
```

## Dependencies

The wrapper links against:
- `omni_connect_core.dll` - Connect SDK core
- `omni_usd_live.dll` - Live session support
- `omniclient.dll` - Nucleus client
- USD libraries (`usd_*.dll`) - 20+ libraries
- `carb.dll` - Carbonite framework
- `tbb.dll` - Threading Building Blocks

All dependencies are copied from the connect-samples build.

## Notes

- This is a **minimal** wrapper - only essential functions for rotation
- Can be expanded later with more Connect SDK features
- Handles are opaque pointers - C# code never sees C++ objects
- Memory management is handled internally
- Thread-safe via internal mutexes
