// Portraits personnalisés : copie l'image dans le dossier graphics de FM et régénère son config.xml.
using System.Text;

static class Photo
{
    static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Sports Interactive", "Football Manager 27", "graphics", "faces", "manager-children");

    public static void Add(long id, string source, Action<string> say)
    {
        string extension = Path.GetExtension(source).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg")) throw new InvalidOperationException("Image attendue : .png ou .jpg.");
        if (!File.Exists(source)) throw new FileNotFoundException($"Image introuvable : {source}");
        Directory.CreateDirectory(Folder);
        foreach (var old in Directory.GetFiles(Folder, id + ".*")) File.Delete(old);   // nos propres copies
        File.Copy(source, Path.Combine(Folder, id + extension), true);

        var xml = new StringBuilder("""
            <record>
              <boolean id="preload" value="false"/>
              <boolean id="amap" value="false"/>
              <list id="maps">

            """);
        foreach (var file in Directory.GetFiles(Folder).Where(f => !f.EndsWith(".xml")))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            // « r-ID » pour les joueurs générés, « ID » pour ceux de la base : les deux sont déclarés.
            foreach (var key in new[] { name, "r-" + name })
                xml.AppendLine($"    <record from=\"{name}\" to=\"graphics/pictures/person/{key}/portrait\"/>");
        }
        xml.AppendLine("  </list>").AppendLine("</record>");
        File.WriteAllText(Path.Combine(Folder, "config.xml"), xml.ToString());
        say($"Portrait installé dans {Folder}. Redémarre FM.");
    }
}
