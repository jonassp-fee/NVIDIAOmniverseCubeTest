cmake_minimum_required(VERSION 3.20)
project(OmniConnectWrapper)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Path to Connect SDK (adjust as needed)
set(CONNECT_SDK_PATH "${CMAKE_CURRENT_SOURCE_DIR}/connect-samples/_build/target-deps/omni_connect_sdk/release")
set(USD_PATH "${CMAKE_CURRENT_SOURCE_DIR}/connect-samples/_build/target-deps/usd/release")
set(OMNI_CLIENT_PATH "${CMAKE_CURRENT_SOURCE_DIR}/connect-samples/_build/target-deps/omni_client_library/release")

# Include directories
include_directories(
    ${CONNECT_SDK_PATH}/include
    ${USD_PATH}/include
    ${OMNI_CLIENT_PATH}/include
)

# Link directories
link_directories(
    ${CONNECT_SDK_PATH}/lib
    ${USD_PATH}/lib
    ${OMNI_CLIENT_PATH}/lib
)

# Define the wrapper DLL
add_library(OmniConnectWrapper SHARED
    OmniConnectWrapper.cpp
    OmniConnectWrapper.h
)

# Set export define
target_compile_definitions(OmniConnectWrapper PRIVATE OMNICONNECTWRAPPER_EXPORTS)

# Link against Connect SDK and USD libraries
target_link_libraries(OmniConnectWrapper
    # Connect SDK
    omni_connect_core
    omni_usd_live
    
    # USD Core libraries
    usd_usd
    usd_sdf
    usd_tf
    usd_vt
    usd_gf
    usd_usdGeom
    
    # Omni Client
    omniclient
)

# Copy output to lib folder
add_custom_command(TARGET OmniConnectWrapper POST_BUILD
    COMMAND ${CMAKE_COMMAND} -E copy
        $<TARGET_FILE:OmniConnectWrapper>
        ${CMAKE_CURRENT_SOURCE_DIR}/src/OmniverseConnector/lib/connect/OmniConnectWrapper.dll
)
