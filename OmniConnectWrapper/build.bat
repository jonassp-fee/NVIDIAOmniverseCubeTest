@echo off
REM Build script for OmniConnectWrapper

echo Building OmniConnectWrapper...

REM Add Visual Studio CMake to PATH if needed
set "CMAKE_PATH=C:\Program Files\Microsoft Visual Studio\2022\Professional\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin"
if exist "%CMAKE_PATH%\cmake.exe" (
    echo Found CMake in Visual Studio 2022
    set "PATH=%CMAKE_PATH%;%PATH%"
) else (
    set "CMAKE_PATH=C:\Program Files\Microsoft Visual Studio\18\Professional\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin"
    if exist "%CMAKE_PATH%\cmake.exe" (
        echo Found CMake in Visual Studio 18
        set "PATH=%CMAKE_PATH%;%PATH%"
    )
)

REM Verify cmake is available
cmake --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: CMake not found!
    echo Please install CMake or Visual Studio with C++ tools
    pause
    exit /b 1
)

REM Create build directory
if not exist build mkdir build
cd build

REM Run CMake (try VS 2022 first, fall back to VS 2019)
cmake .. -G "Visual Studio 17 2022" -A x64
if errorlevel 1 (
    echo Trying Visual Studio 16 2019...
    cmake .. -G "Visual Studio 16 2019" -A x64
)
if errorlevel 1 (
    echo CMake configuration failed!
    pause
    exit /b 1
)

REM Build Release
cmake --build . --config Release
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)

cd ..

echo.
echo Build complete! DLL copied to src\OmniverseConnector\lib\connect\
echo.
pause
