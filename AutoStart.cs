using System.Diagnostics;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace KeyboardToggleWin;

/// <summary>
/// Start with Windows via Task Scheduler. The registry Run key doesn't work: Windows
/// won't launch apps that require administrator at logon. A task with "highest
/// privileges" does start elevated, without a UAC prompt.
/// </summary>
public static class AutoStart
{
    private const string TaskName = "KeyboardToggleWin";

    public static bool IsEnabled() => SchTasks($"/Query /TN \"{TaskName}\"").exitCode == 0;

    public static (bool ok, string output) Enable()
    {
        var user = WindowsIdentity.GetCurrent().Name;
        var exe = Environment.ProcessPath!;
        var xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo><Description>Starts KeyboardToggleWin at logon</Description></RegistrationInfo>
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{SecurityElement.Escape(user)}</UserId>
                  <Delay>PT5S</Delay>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{SecurityElement.Escape(user)}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{SecurityElement.Escape(exe)}</Command>
                  <WorkingDirectory>{SecurityElement.Escape(Path.GetDirectoryName(exe)!)}</WorkingDirectory>
                </Exec>
              </Actions>
            </Task>
            """;
        var tmp = Path.Combine(Path.GetTempPath(), "KeyboardToggleWin_task.xml");
        File.WriteAllText(tmp, xml, Encoding.Unicode);
        try
        {
            var (code, output) = SchTasks($"/Create /TN \"{TaskName}\" /XML \"{tmp}\" /F");
            return (code == 0, output);
        }
        finally
        {
            File.Delete(tmp);
        }
    }

    public static (bool ok, string output) Disable()
    {
        var (code, output) = SchTasks($"/Delete /TN \"{TaskName}\" /F");
        return (code == 0, output);
    }

    private static (int exitCode, string output) SchTasks(string args)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        using var p = Process.Start(psi)!;
        var output = (p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd()).Trim();
        p.WaitForExit();
        return (p.ExitCode, output);
    }
}
