using OmniverseConnector;
using OmniverseConnector.Native;
using System.Runtime.InteropServices;

[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
static extern bool SetDllDirectory(string lpPathName);

Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine("F.EE Omniverse Live Session - 1000 Animated Cubes Demo");
Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine();

// ── DLL setup ────────────────────────────────────────────────────────────────

string connectLibPath = Path.Combine(AppContext.BaseDirectory, "lib", "connect");

if (!Directory.Exists(connectLibPath))
{
    Console.WriteLine($"⚠ WARNING: lib/connect directory not found at: {connectLibPath}");
    Console.WriteLine("Please ensure native DLLs are copied to the output directory.");
}

if (SetDllDirectory(connectLibPath))
    Console.WriteLine($"✓ DLL search path: {connectLibPath}");
else
    Console.WriteLine("⚠ Failed to set DLL search path");

string currentPath = Environment.GetEnvironmentVariable("PATH") ?? "";
Environment.SetEnvironmentVariable("PATH", $"{connectLibPath};{currentPath}");
Environment.SetEnvironmentVariable("CARB_APP_PATH", connectLibPath);
Console.WriteLine($"✓ CARB_APP_PATH set");
Console.WriteLine();

// ── Configuration ─────────────────────────────────────────────────────────────

const string nucleusServer = "omniverse://localhost";
const string projectFolder  = "/Projects/FEE_Test";
const string sceneFile      = "test_1000_cubes.usda";
const int    NUM_CUBES           = 1000;
const int    TARGET_FPS          = 8;
// How many cube transforms to queue before flushing to Nucleus as one broadcast.
// Higher = fewer network calls per frame, lower = updates arrive sooner per batch.
const int    PROCESS_BATCH_SIZE  = 250;

string sceneUrl   = $"{nucleusServer}{projectFolder}/{sceneFile}";
string folderUrl  = $"{nucleusServer}{projectFolder}";

OmniverseClient? client = null;

try
{
    // ── Step 1: Initialize client ─────────────────────────────────────────────

    Console.WriteLine("Step 1: Initializing Omniverse client...");
    Console.WriteLine();

    client = new OmniverseClient();
    client.Initialize("FEE.OmniverseConnector", "1.0.0", disableHub: true);
    client.EnableBrowserAuthentication();

    Console.WriteLine("✓ Client initialized");
    Console.WriteLine();

    // ── Step 2: Connect (browser auth will open if needed) ────────────────────

    Console.WriteLine("Step 2: Testing connection (browser login may open)...");
    await Task.Delay(1000);

    var (testResult, _) = await client.StatAsync($"{nucleusServer}/");

    if (testResult != OmniClientNative.OmniClientResult.Ok)
    {
        Console.WriteLine($"⚠ Initial connection: {testResult} — waiting for browser auth...");
        Console.WriteLine();

        for (int i = 0; i < 60; i++)
        {
            await Task.Delay(1000);
            OmniClientNative.omniClientLiveProcess();

            var (retryResult, _) = await client.StatAsync($"{nucleusServer}/");
            if (retryResult == OmniClientNative.OmniClientResult.Ok)
            {
                Console.WriteLine("✓ Authentication successful!");
                Console.WriteLine();
                testResult = retryResult;
                break;
            }

            if (i % 5 == 0 && i > 0)
                Console.Write(".");
        }
    }
    else
    {
        Console.WriteLine("✓ Connection successful!");
        Console.WriteLine();
    }

    if (testResult != OmniClientNative.OmniClientResult.Ok)
    {
        Console.WriteLine();
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ AUTHENTICATION TIMEOUT                                                       ║");
        Console.WriteLine("╠══════════════════════════════════════════════════════════════════════════════╣");
        Console.WriteLine("║ The browser authentication did not complete in time.                        ║");
        Console.WriteLine("║ Please ensure:                                                               ║");
        Console.WriteLine("║  1. You completed the login in the browser                                  ║");
        Console.WriteLine("║  2. Your Nucleus server is running and accessible                           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        return;
    }

    // ── Step 3: Create project folder ────────────────────────────────────────

    Console.WriteLine($"Step 3: Creating project folder: {projectFolder}");
    var createResult = await client.CreateFolderAsync(folderUrl);

    Console.WriteLine(createResult switch
    {
        OmniClientNative.OmniClientResult.Ok                  => "✓ Folder created",
        OmniClientNative.OmniClientResult.ErrorAlreadyExists  => "✓ Folder already exists",
        _                                                      => $"⚠ Folder result: {createResult}"
    });
    Console.WriteLine();

    // ── Step 4: Generate USD scene ────────────────────────────────────────────

    Console.WriteLine($"Step 4: Generating USD scene with {NUM_CUBES} cubes...");
    string usdContent = UsdGenerator.GenerateMultipleCubesScene(
        cubeSize: 30.0, spacing: 100.0, numCubes: NUM_CUBES);

    Console.WriteLine($"✓ Generated {usdContent.Length:N0} characters — {NUM_CUBES} cubes in a 10x10x10 grid");
    Console.WriteLine();
    Console.WriteLine("─".PadRight(80, '─'));
    Console.WriteLine(string.Join(Environment.NewLine, usdContent.Split(Environment.NewLine).Take(15)));
    Console.WriteLine("... (truncated)");
    Console.WriteLine("─".PadRight(80, '─'));
    Console.WriteLine();

    // ── Step 5: Upload scene ──────────────────────────────────────────────────

    Console.WriteLine("Step 5a: Checking for existing file...");
    var (existsResult, _) = await client.StatAsync(sceneUrl);
    if (existsResult == OmniClientNative.OmniClientResult.Ok)
    {
        Console.WriteLine("Found existing file — deleting for fresh upload...");
        var deleteResult = await client.DeleteAsync(sceneUrl);
        Console.WriteLine(deleteResult == OmniClientNative.OmniClientResult.Ok
            ? "✓ Old file deleted"
            : $"⚠ Delete result: {deleteResult}");
    }
    else
    {
        Console.WriteLine("No existing file found (normal for first run)");
    }
    Console.WriteLine();

    Console.WriteLine($"Step 5b: Uploading scene to {sceneUrl}");
    byte[] sceneBytes = UsdGenerator.ToBytes(usdContent);

    var writeResult = await client.WriteFileAsync(
        sceneUrl, sceneBytes, commitMessage: "1000 cubes scene");

    if (writeResult != OmniClientNative.OmniClientResult.Ok)
    {
        Console.WriteLine($"✗ Upload failed: {writeResult}");
        return;
    }

    Console.WriteLine($"✓ Scene uploaded ({sceneBytes.Length:N0} bytes)");
    Console.WriteLine();

    // ── Step 6: Verify upload ─────────────────────────────────────────────────

    Console.WriteLine("Step 6: Verifying uploaded file...");
    var (statResult, fileEntry) = await client.StatAsync(sceneUrl);

    if (statResult == OmniClientNative.OmniClientResult.Ok && fileEntry != null)
    {
        Console.WriteLine($"✓ File on server: {fileEntry.RelativePath} ({fileEntry.Size:N0} bytes)");
    }
    else
    {
        Console.WriteLine($"⚠ Could not verify file: {statResult}");
    }
    Console.WriteLine();

    // ── Step 7: List project folder ───────────────────────────────────────────

    Console.WriteLine($"Step 7: Listing {projectFolder}...");
    var (listResult, entries) = await client.ListAsync(folderUrl);

    if (listResult == OmniClientNative.OmniClientResult.Ok && entries != null)
    {
        Console.WriteLine($"✓ {entries.Count} item(s) found:");
        foreach (var entry in entries)
            Console.WriteLine($"  {(entry.IsFolder ? "📁" : "📄")} {entry.RelativePath} ({entry.Size:N0} bytes)");
    }
    else
    {
        Console.WriteLine($"⚠ Could not list folder: {listResult}");
    }
    Console.WriteLine();

    // ── Step 8: Initialize Connect SDK ────────────────────────────────────────

    Console.WriteLine("=".PadRight(80, '='));
    Console.WriteLine("Step 8: Initializing Connect SDK for live sessions");
    Console.WriteLine("=".PadRight(80, '='));
    Console.WriteLine();

    var connectInitResult = OmniLiveSession.Initialize(verbose: false);
    if (connectInitResult != OmniConnectNative.ConnectResult.Success)
    {
        Console.WriteLine($"✗ Failed to initialize Connect SDK: {connectInitResult}");
        return;
    }
    Console.WriteLine();

    // ── Step 9: Create live session ───────────────────────────────────────────

    Console.WriteLine("Step 9: Creating live session...");
    const string sessionName = "FEE_1000CubesSession";

    using var liveSession = OmniLiveSession.Create(sceneUrl, sessionName);

    if (liveSession == null)
    {
        Console.WriteLine("✗ Failed to create live session");
        return;
    }

    liveSession.EnableBatchMode();
    Console.WriteLine($"✓ Live session created (batch size: {PROCESS_BATCH_SIZE} cubes per flush)");
    Console.WriteLine();

    // ── Step 10: Animate ──────────────────────────────────────────────────────

    Console.WriteLine("=".PadRight(80, '='));
    Console.WriteLine("Step 10: Starting LIVE animation");
    Console.WriteLine("=".PadRight(80, '='));
    Console.WriteLine();
    Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
    Console.WriteLine("║ OPEN USD COMPOSER NOW!                                                       ║");
    Console.WriteLine("╠══════════════════════════════════════════════════════════════════════════════╣");
    Console.WriteLine($"║ 1. Open USD Composer                                                         ║");
    Console.WriteLine($"║ 2. Open scene: {sceneUrl.PadRight(56)} ║");
    Console.WriteLine($"║ 3. Watch all {NUM_CUBES} cubes move in real-time with no reload prompts!        ║");
    Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
    Console.WriteLine();
    Console.WriteLine("Press Enter when USD Composer is ready, or type 'q' to skip...");

    string? input = Console.ReadLine();
    if (string.Equals(input, "q", StringComparison.InvariantCultureIgnoreCase))
    {
        Console.WriteLine("Animation skipped.");
        return;
    }

    Console.WriteLine();
    Console.WriteLine($"Starting animation — target {TARGET_FPS} FPS — press Ctrl+C to stop");
    Console.WriteLine();

    // Pre-calculate per-cube motion parameters with a fixed seed for consistency
    var motionParams = BuildMotionParams(NUM_CUBES);

    int  animationStep = 0;
    bool isRunning     = true;
    bool stopRequested = false;

    var frameTimes = new Queue<long>(60);
    var stopwatch  = System.Diagnostics.Stopwatch.StartNew();

    Console.CancelKeyPress += (_, e) =>
    {
        if (!stopRequested)
        {
            e.Cancel = true;
            stopRequested = true;
            isRunning = false;
            Console.WriteLine();
            Console.WriteLine("⚠ Ctrl+C received — stopping...");
        }
    };

    int targetFrameMs = 1000 / TARGET_FPS;

    while (isRunning)
    {
        // Restart at the top of the frame — timing covers compute AND sleep,
        // so the reported FPS reflects the true animation rate, not raw compute speed.
        stopwatch.Restart();

        int successCount = 0;
        int errorCount   = 0;

        for (int cubeIndex = 1; cubeIndex <= NUM_CUBES; cubeIndex++)
        {
            var (posX, posY, posZ, rotX, rotY, rotZ) =
                CalculateCubeTransform(cubeIndex, animationStep, motionParams);

            var result = liveSession.SetTransform(
                $"/World/Cube_{cubeIndex:D4}",
                posX, posY, posZ,
                rotX, rotY, rotZ,
                1.0, 1.0, 1.0);

            if (result == OmniConnectNative.ConnectResult.Success)
                successCount++;
            else
            {
                errorCount++;
                if (animationStep == 0)
                    Console.WriteLine($"⚠ Failed /World/Cube_{cubeIndex:D4}: {result}");
            }

            // Flush accumulated transforms to Nucleus every PROCESS_BATCH_SIZE cubes.
            // This sends multiple SetTransform calls as one broadcast instead of individually.
            if (cubeIndex % PROCESS_BATCH_SIZE == 0)
                liveSession.ProcessUpdates();
        }

        // Flush any remaining cubes that didn't fill a full batch
        if (NUM_CUBES % PROCESS_BATCH_SIZE != 0)
            liveSession.ProcessUpdates();

        long computeMs = stopwatch.ElapsedMilliseconds;

        int delay = Math.Max(1, targetFrameMs - (int)computeMs);
        await Task.Delay(delay);

        // Measure total frame duration (compute + sleep) for accurate FPS display
        long totalFrameMs = stopwatch.ElapsedMilliseconds;

        frameTimes.Enqueue(totalFrameMs);
        if (frameTimes.Count > 60) frameTimes.Dequeue();

        double avgMs = frameTimes.Average();
        double fps   = 1000.0 / avgMs;

        Console.WriteLine($"Step {animationStep,4}: {successCount}/{NUM_CUBES} cubes | " +
                          $"Compute: {computeMs,3}ms | Frame: {totalFrameMs,3}ms | Avg: {avgMs,5:F1}ms ({fps:F1} FPS)" +
                          (errorCount > 0 ? $" | Errors: {errorCount}" : ""));

        animationStep++;
    }

    // ── Shutdown ──────────────────────────────────────────────────────────────

    Console.WriteLine();
    Console.WriteLine($"Animation complete — {animationStep} frames, {animationStep * NUM_CUBES:N0} cube updates");
    Console.WriteLine("Cleaning up...");

    await Task.Delay(500);
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine($"✗ {ex.GetType().Name}: {ex.Message}");

    if (ex.InnerException != null)
        Console.WriteLine($"  Inner: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}");

    Console.WriteLine();
    Console.WriteLine(ex.StackTrace);
    Console.WriteLine();

    Environment.Exit(1);
}
finally
{
    if (OmniLiveSession.IsInitialized())
        OmniLiveSession.Shutdown();

    client?.Dispose();
}

Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine("Done!");
Console.WriteLine("=".PadRight(80, '='));
Console.WriteLine();
Console.WriteLine("Press any key to exit...");
Console.ReadKey();

// ── Helpers ───────────────────────────────────────────────────────────────────

static (double orbitSpeed, double orbitRadiusX, double orbitRadiusZ,
        double orbitPhaseX, double orbitPhaseZ,
        double bobSpeed, double bobAmount, double bobPhase,
        double rotSpeedX, double rotSpeedY, double rotSpeedZ,
        double rotPhaseX, double rotPhaseY, double rotPhaseZ)[]
BuildMotionParams(int numCubes)
{
    var rnd    = new Random(42);
    var result = new (double, double, double, double, double,
                      double, double, double,
                      double, double, double,
                      double, double, double)[numCubes + 1];

    for (int i = 1; i <= numCubes; i++)
    {
        result[i] = (
            orbitSpeed:    0.015 + rnd.NextDouble() * 0.025,
            orbitRadiusX:  20    + rnd.NextDouble() * 30,
            orbitRadiusZ:  20    + rnd.NextDouble() * 30,
            orbitPhaseX:   rnd.NextDouble() * Math.PI * 2,
            orbitPhaseZ:   rnd.NextDouble() * Math.PI * 2,
            bobSpeed:      0.03  + rnd.NextDouble() * 0.04,
            bobAmount:     20    + rnd.NextDouble() * 30,
            bobPhase:      rnd.NextDouble() * Math.PI * 2,
            rotSpeedX:     1.0   + rnd.NextDouble() * 2.5,
            rotSpeedY:     1.0   + rnd.NextDouble() * 2.5,
            rotSpeedZ:     1.0   + rnd.NextDouble() * 2.5,
            rotPhaseX:     rnd.NextDouble() * 360,
            rotPhaseY:     rnd.NextDouble() * 360,
            rotPhaseZ:     rnd.NextDouble() * 360
        );
    }

    return result;
}

static (double posX, double posY, double posZ,
        double rotX, double rotY, double rotZ)
CalculateCubeTransform(int cubeIndex, int step,
    (double orbitSpeed, double orbitRadiusX, double orbitRadiusZ,
     double orbitPhaseX, double orbitPhaseZ,
     double bobSpeed, double bobAmount, double bobPhase,
     double rotSpeedX, double rotSpeedY, double rotSpeedZ,
     double rotPhaseX, double rotPhaseY, double rotPhaseZ)[] motionParams)
{
    const int gridSize = 10;
    int idx    = cubeIndex - 1;
    int layerY = idx / (gridSize * gridSize);
    int rem    = idx % (gridSize * gridSize);
    int row    = rem / gridSize;
    int col    = rem % gridSize;

    double baseX = (col    - gridSize / 2.0) * 100.0;
    double baseY = (layerY - gridSize / 2.0) * 100.0;
    double baseZ = (row    - gridSize / 2.0) * 100.0;

    var m = motionParams[cubeIndex];

    double orbitTime = step * m.orbitSpeed;
    double posX = baseX + Math.Cos(orbitTime + m.orbitPhaseX) * m.orbitRadiusX;
    double posZ = baseZ + Math.Sin(orbitTime + m.orbitPhaseZ) * m.orbitRadiusZ;
    double posY = baseY + Math.Sin(step * m.bobSpeed + m.bobPhase) * m.bobAmount;

    double rotX = (step * m.rotSpeedX + m.rotPhaseX) % 360;
    double rotY = (step * m.rotSpeedY + m.rotPhaseY) % 360;
    double rotZ = (step * m.rotSpeedZ + m.rotPhaseZ) % 360;

    return (posX, posY, posZ, rotX, rotY, rotZ);
}
