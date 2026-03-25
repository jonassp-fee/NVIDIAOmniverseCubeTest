using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace OmniverseConnector;

/// <summary>
/// Helper to use the pre-built LiveSession.exe from connect-samples
/// This avoids needing to build a C++ wrapper
/// </summary>
public class LiveSessionHelper
{
    private readonly string _liveSessionExePath;
    private readonly string _stageUrl;
    
    public LiveSessionHelper(string stageUrl)
    {
        _stageUrl = stageUrl;
        
        // Path to the pre-built LiveSession.exe from connect-samples
        _liveSessionExePath = Path.GetFullPath(
            @"..\..\connect-samples\_build\windows-x86_64\release\LiveSession.exe");
        
        if (!File.Exists(_liveSessionExePath))
        {
            throw new FileNotFoundException(
                $"LiveSession.exe not found at: {_liveSessionExePath}\n" +
                "Make sure connect-samples is built.");
        }
    }
    
    /// <summary>
    /// Start the LiveSession.exe which will handle live updates
    /// </summary>
    public Process StartLiveSession(string sessionName = "CSharp_Session")
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _liveSessionExePath,
            Arguments = $"-e \"{_stageUrl}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            CreateNoWindow = false,
            WorkingDirectory = Path.GetDirectoryName(_liveSessionExePath)
        };
        
        var process = Process.Start(startInfo);
        
        if (process == null)
        {
            throw new InvalidOperationException("Failed to start LiveSession.exe");
        }
        
        Console.WriteLine($"✓ LiveSession.exe started (PID: {process.Id})");
        Console.WriteLine("This will handle live updates - keep it running!");
        
        // Set up output handling
        process.OutputDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.WriteLine($"[LiveSession] {e.Data}");
            }
        };
        
        process.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.WriteLine($"[LiveSession ERROR] {e.Data}");
            }
        };
        
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        
        return process;
    }
    
    /// <summary>
    /// Send a transform command to LiveSession via stdin
    /// LiveSession.exe accepts 't' command for transform updates
    /// </summary>
    public static void SendTransformCommand(Process liveSessionProcess)
    {
        if (liveSessionProcess?.StandardInput != null && !liveSessionProcess.HasExited)
        {
            liveSessionProcess.StandardInput.WriteLine("t");
            liveSessionProcess.StandardInput.Flush();
        }
    }
}
