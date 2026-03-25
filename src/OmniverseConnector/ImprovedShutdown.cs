using System;
using OmniverseConnector.Native;

namespace OmniverseConnector;

/// <summary>
/// Improved shutdown strategies for clean live session termination
/// </summary>
public static class ImprovedShutdown
{
    /// <summary>
    /// Strategy 1: "Freeze Frame" - Set all objects to a final known state
    /// This sends a clear "STOP" signal that viewers will eventually process
    /// </summary>
    public static async Task FreezeFrameShutdown(
        OmniLiveSession session,
        int numCubes,
        string primPathPrefix = "/World/Cube_")
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ FREEZE FRAME SHUTDOWN - Setting final state for all cubes                   ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        Console.WriteLine("Strategy: Send final 'freeze' positions to all cubes");
        Console.WriteLine("This ensures viewers see a definite STOP state");
        Console.WriteLine();
        
        // Calculate original grid positions (10x10x10 for 1000 cubes)
        const int gridSize = 10;
        const double spacing = 100.0;
        
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int successCount = 0;
        
        Console.WriteLine($"Sending freeze positions to {numCubes} cubes...");
        
        for (int cubeIndex = 1; cubeIndex <= numCubes; cubeIndex++)
        {
            string cubePrimPath = $"{primPathPrefix}{cubeIndex:D4}";
            
            // Calculate original grid position (where cube should "rest")
            int idx = cubeIndex - 1;
            int layerY = idx / (gridSize * gridSize);
            int remainder = idx % (gridSize * gridSize);
            int row = remainder / gridSize;
            int col = remainder % gridSize;
            
            double baseX = (col - gridSize / 2.0) * spacing;
            double baseY = (layerY - gridSize / 2.0) * spacing;
            double baseZ = (row - gridSize / 2.0) * spacing;
            
            // Set to base position with zero rotation
            var result = session.SetTransform(
                cubePrimPath,
                baseX, baseY, baseZ,  // Original position
                0, 0, 0,              // No rotation
                1, 1, 1);             // Normal scale
            
            if (result == OmniConnectNative.ConnectResult.Success)
            {
                successCount++;
            }
            
            // Process periodically to avoid overwhelming the queue
            if (cubeIndex % 100 == 0)
            {
                session.ProcessUpdates();
                Console.WriteLine($"  Processed {cubeIndex}/{numCubes} cubes...");
            }
        }
        
        sw.Stop();
        
        Console.WriteLine($"✓ Freeze positions sent: {successCount}/{numCubes} in {sw.ElapsedMilliseconds}ms");
        Console.WriteLine();
        
        // Now flush thoroughly
        Console.WriteLine("Flushing freeze updates...");
        session.ProcessUpdates();
        await Task.Delay(200);
        session.WaitForPendingUpdates();
        await Task.Delay(500);
        
        Console.WriteLine("✓ Freeze frame complete");
        Console.WriteLine();
    }
    
    /// <summary>
    /// Strategy 2: "Gradual Slowdown" - Slow down animation before stopping
    /// This provides visual feedback that shutdown is occurring
    /// </summary>
    public static async Task GradualSlowdownShutdown(
        OmniLiveSession session,
        int numCubes,
        Func<int, (double x, double y, double z, double rx, double ry, double rz)> getCurrentTransform,
        string primPathPrefix = "/World/Cube_")
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ GRADUAL SLOWDOWN SHUTDOWN                                                    ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        Console.WriteLine("Strategy: Gradually reduce movement speed to zero");
        Console.WriteLine();
        
        const int slowdownSteps = 10;
        
        for (int step = slowdownSteps; step >= 0; step--)
        {
            double factor = step / (double)slowdownSteps; // 1.0 → 0.0
            
            Console.WriteLine($"Slowdown step {slowdownSteps - step}/{slowdownSteps} (speed: {factor * 100:F0}%)");
            
            for (int cubeIndex = 1; cubeIndex <= numCubes; cubeIndex++)
            {
                string cubePrimPath = $"{primPathPrefix}{cubeIndex:D4}";
                var transform = getCurrentTransform(cubeIndex);
                
                // Apply reduced transform (interpolate toward base position)
                session.SetTransform(
                    cubePrimPath,
                    transform.x * factor, transform.y * factor, transform.z * factor,
                    transform.rx * factor, transform.ry * factor, transform.rz * factor,
                    1, 1, 1);
                
                if (cubeIndex % 200 == 0)
                {
                    session.ProcessUpdates();
                }
            }
            
            session.ProcessUpdates();
            await Task.Delay(100);
        }
        
        Console.WriteLine("✓ Gradual slowdown complete");
        Console.WriteLine();
    }
    
    /// <summary>
    /// Strategy 3: "Hard Sync" - Aggressive flushing and waiting
    /// </summary>
    public static async Task HardSyncShutdown(OmniLiveSession session)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ HARD SYNC SHUTDOWN - Aggressive queue flushing                              ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        const int flushCycles = 10;
        const int delayPerCycleMs = 500;
        
        for (int i = 1; i <= flushCycles; i++)
        {
            Console.WriteLine($"Flush cycle {i}/{flushCycles}");
            
            // Multiple processing passes
            for (int j = 0; j < 5; j++)
            {
                session.ProcessUpdates();
                await Task.Delay(50);
            }
            
            // Wait for pending
            session.WaitForPendingUpdates();
            
            // Additional settling time
            await Task.Delay(delayPerCycleMs);
            
            Console.WriteLine($"  Waited {delayPerCycleMs * i}ms total");
        }
        
        Console.WriteLine();
        Console.WriteLine("✓ Hard sync complete");
        Console.WriteLine($"  Total sync time: {(flushCycles * delayPerCycleMs + 250 * flushCycles) / 1000.0:F1}s");
        Console.WriteLine();
    }
    
    /// <summary>
    /// Strategy 4: "Visual Marker" - Send a distinctive visual signal
    /// This helps diagnose if updates are still being processed by viewers
    /// </summary>
    public static async Task VisualMarkerShutdown(
        OmniLiveSession session,
        int numCubes,
        string primPathPrefix = "/World/Cube_")
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ VISUAL MARKER SHUTDOWN - Diagnostic visual signal                           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        Console.WriteLine("Strategy: Make all cubes shoot upward as a visual 'DONE' signal");
        Console.WriteLine("This helps you see when the viewer finishes processing");
        Console.WriteLine();
        
        Console.WriteLine("Sending marker positions...");
        for (int cubeIndex = 1; cubeIndex <= numCubes; cubeIndex++)
        {
            string cubePrimPath = $"{primPathPrefix}{cubeIndex:D4}";
            
            // Send all cubes to Y=5000 (distinctive position)
            session.SetTransform(
                cubePrimPath,
                0, 5000, 0,  // High Y position
                0, 0, 0,
                0.1, 0.1, 0.1);  // Make them tiny
            
            if (cubeIndex % 100 == 0)
            {
                session.ProcessUpdates();
                Console.WriteLine($"  Sent marker to {cubeIndex}/{numCubes} cubes");
            }
        }
        
        session.ProcessUpdates();
        session.WaitForPendingUpdates();
        
        Console.WriteLine();
        Console.WriteLine("✓ Visual marker sent");
        Console.WriteLine();
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ WATCH YOUR VIEWER                                                            ║");
        Console.WriteLine("╠══════════════════════════════════════════════════════════════════════════════╣");
        Console.WriteLine("║ All cubes should shoot upward and become tiny.                              ║");
        Console.WriteLine("║ When this happens, the viewer has processed all updates.                    ║");
        Console.WriteLine("║                                                                              ║");
        Console.WriteLine("║ If cubes continue moving BEFORE shooting up:                                ║");
        Console.WriteLine("║   → Viewer has buffered updates (this is the problem!)                      ║");
        Console.WriteLine("║                                                                              ║");
        Console.WriteLine("║ If cubes shoot up immediately:                                              ║");
        Console.WriteLine("║   → Update pipeline is clean                                                ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        Console.WriteLine("Waiting 5 seconds for visual confirmation...");
        for (int i = 5; i > 0; i--)
        {
            Console.WriteLine($"  {i}...");
            await Task.Delay(1000);
        }
        Console.WriteLine();
    }
    
    /// <summary>
    /// Combined strategy: Best practices for clean shutdown
    /// </summary>
    public static async Task CleanShutdown(
        OmniLiveSession session,
        int numCubes,
        string primPathPrefix = "/World/Cube_",
        bool useVisualMarker = true)
    {
        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("CLEAN SHUTDOWN SEQUENCE - Best Practices");
        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine();
        
        // Step 1: Stop sending new animation updates (done by caller)
        Console.WriteLine("Step 1: Animation stopped ✓");
        Console.WriteLine();
        
        // Step 2: Send freeze frame
        Console.WriteLine("Step 2: Sending freeze frame...");
        await FreezeFrameShutdown(session, numCubes, primPathPrefix);
        
        // Step 3: Hard sync
        Console.WriteLine("Step 3: Performing hard sync...");
        await HardSyncShutdown(session);
        
        // Step 4: Optional visual marker for diagnostics
        if (useVisualMarker)
        {
            Console.WriteLine("Step 4: Sending visual marker...");
            await VisualMarkerShutdown(session, numCubes, primPathPrefix);
        }
        
        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine("✓ CLEAN SHUTDOWN SEQUENCE COMPLETE");
        Console.WriteLine("═════════════════════════════════════════════════════════════════════════════");
        Console.WriteLine();
    }
}
