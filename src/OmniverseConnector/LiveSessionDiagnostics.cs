using System;
using System.Diagnostics;

namespace OmniverseConnector;

/// <summary>
/// Diagnostic tools to measure live session performance and identify bottlenecks
/// </summary>
public static class LiveSessionDiagnostics
{
    /// <summary>
    /// Measure the latency from sending an update to when it should be visible
    /// </summary>
    public static async Task<DiagnosticResult> MeasureUpdateLatency(
        OmniLiveSession session,
        string testPrimPath,
        int numTestUpdates = 10)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ LIVE SESSION LATENCY DIAGNOSTICS                                             ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        var result = new DiagnosticResult();
        var updateTimes = new List<long>();
        var processTimes = new List<long>();
        
        Console.WriteLine($"Testing with prim: {testPrimPath}");
        Console.WriteLine($"Number of test updates: {numTestUpdates}");
        Console.WriteLine();
        
        for (int i = 0; i < numTestUpdates; i++)
        {
            // Measure time to send update
            var updateSw = Stopwatch.StartNew();
            session.SetTransform(
                testPrimPath,
                i * 10, 100, 0,  // Move slightly each time
                0, 0, 0,
                1, 1, 1);
            updateSw.Stop();
            updateTimes.Add(updateSw.ElapsedMilliseconds);
            
            // Measure time to process
            var processSw = Stopwatch.StartNew();
            session.ProcessUpdates();
            processSw.Stop();
            processTimes.Add(processSw.ElapsedMilliseconds);
            
            await Task.Delay(50); // Small delay between tests
        }
        
        result.AverageUpdateTimeMs = updateTimes.Average();
        result.AverageProcessTimeMs = processTimes.Average();
        result.MaxUpdateTimeMs = updateTimes.Max();
        result.MaxProcessTimeMs = processTimes.Max();
        
        Console.WriteLine("Results:");
        Console.WriteLine($"  Average SetTransform time: {result.AverageUpdateTimeMs:F2}ms");
        Console.WriteLine($"  Average ProcessUpdates time: {result.AverageProcessTimeMs:F2}ms");
        Console.WriteLine($"  Max SetTransform time: {result.MaxUpdateTimeMs}ms");
        Console.WriteLine($"  Max ProcessUpdates time: {result.MaxProcessTimeMs}ms");
        Console.WriteLine();
        
        // Now measure flush time
        Console.WriteLine("Measuring flush/drain time...");
        var flushSw = Stopwatch.StartNew();
        session.WaitForPendingUpdates();
        flushSw.Stop();
        result.FlushTimeMs = flushSw.ElapsedMilliseconds;
        
        Console.WriteLine($"  WaitForPendingUpdates took: {result.FlushTimeMs}ms");
        Console.WriteLine();
        
        return result;
    }
    
    /// <summary>
    /// Test how many updates can be queued before blocking occurs
    /// </summary>
    public static async Task<int> MeasureQueueDepth(
        OmniLiveSession session,
        string testPrimPath)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ QUEUE DEPTH MEASUREMENT                                                      ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        const int maxTestUpdates = 10000;
        int updatesSent = 0;
        var sw = Stopwatch.StartNew();
        
        Console.WriteLine("Sending updates without processing to measure queue depth...");
        Console.WriteLine("(Looking for when updates start blocking)");
        Console.WriteLine();
        
        var timings = new List<long>();
        
        for (int i = 0; i < maxTestUpdates; i++)
        {
            var updateSw = Stopwatch.StartNew();
            var result = session.SetTransform(
                testPrimPath,
                i, 100, 0,
                0, 0, 0,
                1, 1, 1);
            updateSw.Stop();
            
            timings.Add(updateSw.ElapsedTicks);
            updatesSent++;
            
            // If update time suddenly increases significantly, queue is likely full
            if (timings.Count > 100)
            {
                double recentAvg = timings.TakeLast(10).Average();
                double baselineAvg = timings.Take(10).Average();
                
                if (recentAvg > baselineAvg * 5) // 5x slowdown indicates blocking
                {
                    Console.WriteLine($"⚠ Detected blocking at ~{updatesSent} updates");
                    break;
                }
            }
            
            // Stop if taking too long
            if (sw.ElapsedMilliseconds > 5000)
            {
                Console.WriteLine($"⚠ Time limit reached at {updatesSent} updates");
                break;
            }
        }
        
        sw.Stop();
        
        Console.WriteLine($"Sent {updatesSent} updates in {sw.ElapsedMilliseconds}ms");
        Console.WriteLine($"Average time per update: {sw.ElapsedMilliseconds / (double)updatesSent:F3}ms");
        Console.WriteLine();
        
        // Flush the queue
        Console.WriteLine("Flushing queue...");
        var flushSw = Stopwatch.StartNew();
        session.ProcessUpdates();
        session.WaitForPendingUpdates();
        flushSw.Stop();
        
        Console.WriteLine($"Flush took: {flushSw.ElapsedMilliseconds}ms");
        Console.WriteLine($"Estimated queue depth: ~{updatesSent} updates");
        Console.WriteLine();
        
        return updatesSent;
    }
    
    /// <summary>
    /// Monitor shutdown to see if updates are still being sent
    /// </summary>
    public static async Task MonitorShutdown(
        OmniLiveSession session,
        string monitorPrimPath,
        int durationSeconds = 10)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ SHUTDOWN MONITORING                                                          ║");
        Console.WriteLine("╠══════════════════════════════════════════════════════════════════════════════╣");
        Console.WriteLine("║ This will send a MARKER update, then monitor if any ghost updates occur.    ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        
        // Send a distinctive "STOPPED" position
        Console.WriteLine("Setting MARKER position (Y=999999) to verify shutdown...");
        session.SetTransform(
            monitorPrimPath,
            0, 999999, 0,  // Distinctive Y position
            0, 0, 0,
            1, 1, 1);
        
        session.ProcessUpdates();
        session.WaitForPendingUpdates();
        
        Console.WriteLine("✓ Marker sent");
        Console.WriteLine();
        Console.WriteLine($"Monitoring for {durationSeconds} seconds...");
        Console.WriteLine("(In Composer/Explorer, the cube should shoot upward to Y=999999)");
        Console.WriteLine("(If it doesn't, there are buffered updates blocking the marker)");
        Console.WriteLine();
        
        for (int i = durationSeconds; i > 0; i--)
        {
            Console.WriteLine($"  {i}s remaining...");
            await Task.Delay(1000);
            session.ProcessUpdates(); // Keep processing in case there are callbacks
        }
        
        Console.WriteLine();
        Console.WriteLine("Monitoring complete.");
        Console.WriteLine("Did you see the cube shoot to Y=999999 in Composer/Explorer?");
        Console.WriteLine("  YES → Shutdown is clean, viewer has buffered updates");
        Console.WriteLine("  NO → Updates are still queued in SDK/Nucleus");
        Console.WriteLine();
    }
}

/// <summary>
/// Results from diagnostic tests
/// </summary>
public class DiagnosticResult
{
    public double AverageUpdateTimeMs { get; set; }
    public double AverageProcessTimeMs { get; set; }
    public long MaxUpdateTimeMs { get; set; }
    public long MaxProcessTimeMs { get; set; }
    public long FlushTimeMs { get; set; }
    
    public void PrintSummary()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ DIAGNOSTIC SUMMARY                                                           ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
        Console.WriteLine($"Average update latency: {AverageUpdateTimeMs:F2}ms");
        Console.WriteLine($"Average process latency: {AverageProcessTimeMs:F2}ms");
        Console.WriteLine($"Max update spike: {MaxUpdateTimeMs}ms");
        Console.WriteLine($"Flush time: {FlushTimeMs}ms");
        Console.WriteLine();
        
        // Analysis
        if (AverageUpdateTimeMs > 1.0)
        {
            Console.WriteLine("⚠ WARNING: High update latency detected (>1ms)");
            Console.WriteLine("  → SDK/Nucleus may be overloaded");
        }
        
        if (FlushTimeMs > 1000)
        {
            Console.WriteLine("⚠ WARNING: Long flush time detected (>1s)");
            Console.WriteLine("  → Large backlog of updates in queue");
        }
        
        Console.WriteLine();
    }
}
