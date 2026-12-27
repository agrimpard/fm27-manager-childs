// Lance l'outil (.NET 10) en arrière-plan : lui seul lit et écrit dans la partie.
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using BepInEx;

namespace Fm27ManagerChildren;

static class Engine
{
    public static string Data => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Sports Interactive", "Football Manager 27", "manager-children");

    static string Tool => Path.Combine(Paths.PluginPath, "ManagerChildren", "tool", "fm27-manager-children.exe");

    public static Task<(bool Ok, string Output)> Run(params string[] arguments)
    {
        var info = new ProcessStartInfo(Tool)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8,
        };
        info.ArgumentList.Add("--dossier");
        info.ArgumentList.Add(Data);
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        // L'outil a besoin du .NET installé sur la machine, pas de celui embarqué par BepInEx.
        info.Environment.Remove("DOTNET_ROOT");
        return Task.Run(() =>
        {
            try
            {
                using var process = Process.Start(info);
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                return (process.ExitCode == 0, output.Trim());
            }
            catch (Exception ex) { return (false, $"Outil introuvable ou impossible à lancer : {ex.Message}"); }
        });
    }
}
