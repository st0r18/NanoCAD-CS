using System.Diagnostics;
using System.IO;
using Teigha.Runtime;
using Acad=HostMgd.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(CadDustLab.HostCompatibility))]
[assembly: CommandClass(typeof(CadDustLab.Commands))]
[assembly: CommandClass(typeof(CadDustLab.HostCompatibility))]

namespace CadDustLab;

public sealed class HostCompatibility : IExtensionApplication
{
    public const string Family="nanoCAD 26 / .NET 6 x64";
    internal static string LogDirectory
    {
        get
        {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NanoCADCS","logs","26",Environment.ProcessId.ToString());
            Directory.CreateDirectory(path);return path;
        }
    }
    public void Initialize()=>Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nCS 1.6: "+Family+". Command: CS16.\n");
    public void Terminate() { }
    [CommandMethod("CS16INFO", CommandFlags.Modal)]
    public void Info()
    {
        var assembly=typeof(HostCompatibility).Assembly;
        Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage(
            "\n"+Family+"; PID="+Environment.ProcessId+"; DLL="+assembly.Location+"; Version="+assembly.GetName().Version+"\n");
    }
    internal static bool Check()
    {
        var version=FileVersionInfo.GetVersionInfo(typeof(Acad).Assembly.Location);
        if(version.FileMajorPart==26 && IntPtr.Size==8)return true;
        Acad.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nCS16 requires "+Family+"; hostmgd="+version.FileVersion+".\n");
        return false;
    }
}
