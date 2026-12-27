// La fiche d'un enfant : fichier « clé = valeur » partagé avec l'outil.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Fm27ManagerChildren;

sealed class Child
{
    public string Path;
    public readonly Dictionary<string, string> Values = new(StringComparer.OrdinalIgnoreCase);

    public string this[string key]
    {
        get => Values.TryGetValue(key, out var v) ? v : "";
        set => Values[key] = value ?? "";
    }

    public string Title => this["prenom"].Length > 0 ? this["prenom"] : "Nouvel enfant";

    static string Folder => System.IO.Path.Combine(Engine.Data, "fiches");

    public static List<Child> LoadAll()
    {
        Directory.CreateDirectory(Folder);
        var list = new List<Child>();
        foreach (var file in new DirectoryInfo(Folder).GetFiles("*.txt").OrderBy(f => f.CreationTime))
        {
            var child = new Child { Path = file.FullName };
            foreach (var line in File.ReadAllLines(file.FullName))
                if (!line.StartsWith("#") && line.IndexOf('=') is var cut and > 0)
                    child[line.Substring(0, cut).Trim()] = line.Substring(cut + 1).Trim();
            list.Add(child);
        }
        return list;
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        Path ??= System.IO.Path.Combine(Folder, $"enfant-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
        File.WriteAllLines(Path, Values.Select(v => $"{v.Key} = {v.Value}"), new UTF8Encoding(true));
    }

    public void Delete()
    {
        if (Path != null) File.Delete(Path);
    }
}
