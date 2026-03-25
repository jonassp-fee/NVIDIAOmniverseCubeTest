// OmniConnectWrapper.cpp
// Implementation of C wrapper around Omniverse Connect SDK

#include "OmniConnectWrapper.h"

// Connect SDK headers
#include <omni/connect/core/Core.h>
#include <omni/connect/core/LiveSession.h>
#include <omni/connect/core/XformAlgo.h>

// USD headers
#include <pxr/usd/usd/stage.h>
#include <pxr/usd/usd/prim.h>
#include <pxr/usd/usdGeom/xform.h>

// Omni Client
#include "OmniClient.h"

// Standard library
#include <memory>
#include <string>
#include <unordered_map>
#include <mutex>

PXR_NAMESPACE_USING_DIRECTIVE

//-----------------------------------------------------------------------------
// Internal handle management
//-----------------------------------------------------------------------------

struct StageData {
    UsdStageRefPtr stage;
    std::string url;
};

struct LiveSessionData {
    std::shared_ptr<omni::connect::core::LiveSession> session;
    ConnectStageHandle stageHandle;
};

// Global storage for handles
static std::unordered_map<ConnectStageHandle, std::unique_ptr<StageData>> g_stages;
static std::unordered_map<ConnectLiveSessionHandle, std::unique_ptr<LiveSessionData>> g_liveSessions;
static std::mutex g_handleMutex;
static size_t g_nextStageId = 1;
static size_t g_nextSessionId = 1;

// Helper to validate handles
static StageData* GetStageData(ConnectStageHandle handle) {
    std::lock_guard<std::mutex> lock(g_handleMutex);
    auto it = g_stages.find(handle);
    return (it != g_stages.end()) ? it->second.get() : nullptr;
}

static LiveSessionData* GetSessionData(ConnectLiveSessionHandle handle) {
    std::lock_guard<std::mutex> lock(g_handleMutex);
    auto it = g_liveSessions.find(handle);
    return (it != g_liveSessions.end()) ? it->second.get() : nullptr;
}

//-----------------------------------------------------------------------------
// Initialization
//-----------------------------------------------------------------------------

WRAPPER_API ConnectResult ConnectCore_Initialize(bool verbose) {
    try {
        // Initialize Carbonite framework
        if (!carb::getFramework()) {
            carb::acquireFrameworkAndRegisterBuiltins();
        }
        
        // Initialize Connect Core
        if (!omni::connect::core::startup()) {
            return CONNECT_ERROR_NOT_INITIALIZED;
        }

        // Set log level
        auto log = omniGetLogWithoutAcquire();
        if (log) {
            log->setLevel(verbose ? omni::log::Level::eVerbose : omni::log::Level::eInfo);
        }

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

WRAPPER_API bool ConnectCore_IsInitialized() {
    return omni::connect::core::initialized();
}

WRAPPER_API void ConnectCore_Shutdown() {
    // Clean up all sessions first
    {
        std::lock_guard<std::mutex> lock(g_handleMutex);
        g_liveSessions.clear();
        g_stages.clear();
    }
    
    // Wait for pending updates
    omniClientLiveWaitForPendingUpdates();
}

//-----------------------------------------------------------------------------
// Stage Operations
//-----------------------------------------------------------------------------

WRAPPER_API ConnectResult ConnectStage_Open(const char* stageUrl, ConnectStageHandle* outHandle) {
    if (!ConnectCore_IsInitialized()) {
        return CONNECT_ERROR_NOT_INITIALIZED;
    }
    
    if (!stageUrl || !outHandle) {
        return CONNECT_ERROR_INVALID_URI;
    }

    try {
        // Open the USD stage
        UsdStageRefPtr stage = UsdStage::Open(std::string(stageUrl));
        if (!stage) {
            return CONNECT_ERROR_INVALID_URI;
        }

        // Create stage data
        auto stageData = std::make_unique<StageData>();
        stageData->stage = stage;
        stageData->url = stageUrl;

        // Generate handle
        std::lock_guard<std::mutex> lock(g_handleMutex);
        ConnectStageHandle handle = reinterpret_cast<ConnectStageHandle>(g_nextStageId++);
        g_stages[handle] = std::move(stageData);
        *outHandle = handle;

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

WRAPPER_API void ConnectStage_Close(ConnectStageHandle handle) {
    std::lock_guard<std::mutex> lock(g_handleMutex);
    g_stages.erase(handle);
}

//-----------------------------------------------------------------------------
// Live Session Operations
//-----------------------------------------------------------------------------

WRAPPER_API ConnectResult ConnectLiveSession_Create(
    ConnectStageHandle stageHandle,
    ConnectLiveSessionHandle* outSessionHandle) {
    
    StageData* stageData = GetStageData(stageHandle);
    if (!stageData || !stageData->stage) {
        return CONNECT_ERROR_INVALID_HANDLE;
    }

    if (!outSessionHandle) {
        return CONNECT_ERROR_INVALID_HANDLE;
    }

    try {
        // Create live session
        auto liveSession = omni::connect::core::LiveSession::create(stageData->stage);
        if (!liveSession) {
            return CONNECT_ERROR_SESSION_FAILED;
        }

        // Create session data
        auto sessionData = std::make_unique<LiveSessionData>();
        sessionData->session = liveSession;
        sessionData->stageHandle = stageHandle;

        // Generate handle
        std::lock_guard<std::mutex> lock(g_handleMutex);
        ConnectLiveSessionHandle handle = reinterpret_cast<ConnectLiveSessionHandle>(g_nextSessionId++);
        g_liveSessions[handle] = std::move(sessionData);
        *outSessionHandle = handle;

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

WRAPPER_API ConnectResult ConnectLiveSession_Join(
    ConnectLiveSessionHandle sessionHandle,
    const char* sessionName) {
    
    LiveSessionData* sessionData = GetSessionData(sessionHandle);
    if (!sessionData || !sessionData->session) {
        return CONNECT_ERROR_INVALID_HANDLE;
    }

    if (!sessionName) {
        return CONNECT_ERROR_SESSION_FAILED;
    }

    try {
        // Join the session
        SdfLayerHandle liveLayer = sessionData->session->join(std::string(sessionName), true);
        if (!liveLayer) {
            return CONNECT_ERROR_SESSION_FAILED;
        }

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

WRAPPER_API void ConnectLiveSession_Close(ConnectLiveSessionHandle sessionHandle) {
    std::lock_guard<std::mutex> lock(g_handleMutex);
    g_liveSessions.erase(sessionHandle);
}

//-----------------------------------------------------------------------------
// Transform Operations
//-----------------------------------------------------------------------------

WRAPPER_API ConnectResult ConnectPrim_SetRotation(
    ConnectStageHandle stageHandle,
    const char* primPath,
    double rotX,
    double rotY,
    double rotZ) {
    
    StageData* stageData = GetStageData(stageHandle);
    if (!stageData || !stageData->stage) {
        return CONNECT_ERROR_INVALID_HANDLE;
    }

    if (!primPath) {
        return CONNECT_ERROR_PRIM_NOT_FOUND;
    }

    try {
        // Get the prim
        UsdPrim prim = stageData->stage->GetPrimAtPath(SdfPath(primPath));
        if (!prim.IsValid()) {
            return CONNECT_ERROR_PRIM_NOT_FOUND;
        }

        // Get current transform components
        GfVec3d position(0);
        GfVec3d pivot(0);
        GfVec3f currentRot(0);
        omni::connect::core::RotationOrder rotOrder;
        GfVec3f scale(1);

        omni::connect::core::getLocalTransformComponents(
            prim, position, pivot, currentRot, rotOrder, scale);

        // Set new rotation (keeping position and scale)
        GfVec3f newRot(static_cast<float>(rotX), static_cast<float>(rotY), static_cast<float>(rotZ));
        omni::connect::core::setLocalTransform(
            prim, position, pivot, newRot, rotOrder, scale);

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

WRAPPER_API ConnectResult ConnectPrim_SetTransform(
    ConnectStageHandle stageHandle,
    const char* primPath,
    double posX, double posY, double posZ,
    double rotX, double rotY, double rotZ,
    double scaleX, double scaleY, double scaleZ) {
    
    StageData* stageData = GetStageData(stageHandle);
    if (!stageData || !stageData->stage) {
        return CONNECT_ERROR_INVALID_HANDLE;
    }

    if (!primPath) {
        return CONNECT_ERROR_PRIM_NOT_FOUND;
    }

    try {
        // Get the prim
        UsdPrim prim = stageData->stage->GetPrimAtPath(SdfPath(primPath));
        if (!prim.IsValid()) {
            return CONNECT_ERROR_PRIM_NOT_FOUND;
        }

        // Set complete transform
        GfVec3d position(posX, posY, posZ);
        GfVec3d pivot(0);
        GfVec3f rotation(static_cast<float>(rotX), static_cast<float>(rotY), static_cast<float>(rotZ));
        GfVec3f scale(static_cast<float>(scaleX), static_cast<float>(scaleY), static_cast<float>(scaleZ));
        
        omni::connect::core::setLocalTransform(
            prim, position, pivot, rotation, 
            omni::connect::core::RotationOrder::eXyz, scale);

        return CONNECT_SUCCESS;
    }
    catch (...) {
        return CONNECT_ERROR_GENERIC;
    }
}

//-----------------------------------------------------------------------------
// Live Update Processing
//-----------------------------------------------------------------------------

WRAPPER_API void ConnectLive_Process() {
    omniClientLiveProcess();
}

WRAPPER_API void ConnectLive_WaitForPendingUpdates() {
    omniClientLiveWaitForPendingUpdates();
}
