// FM27 : déclare les enfants de l'entraîneur par une vraie relation dans la partie en cours.
// S'appuie sur Fm27Editor.Core (GPL-3.0). Ce programme est distribué sous la même licence.
using System.Text;
using Fm27Editor.Core.Game;
using Fm27Editor.Core.Players;
using Fm27Editor.Core.Staff;

const byte LikesPerson = 0x01, Permanent = 0x4F;
const int ReasonParent = 1, ReasonSibling = 2, ReasonChild = 3;

Console.OutputEncoding = Encoding.UTF8;
string logPath = Path.Combine(AppContext.BaseDirectory, "journal.log");
string prefix = "";

// Appels de l'écran en jeu : --dossier <données> puis --etat ou --appliquer-tout.
if (args is ["--dossier", var data, .. var command])
{
    Fiche.Folder = Path.Combine(data, "fiches");
    Directory.CreateDirectory(Fiche.Folder);
    logPath = Path.Combine(data, "journal.log");
    try
    {
        if (command is ["--etat", .. var clubs]) Console.WriteLine(Bridge.State(clubs));
        else if (command is ["--appliquer-tout"]) ApplyAll();
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur : {ex.Message}");
        Log($"ERREUR {ex}");
        return 1;
    }
}

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== FM27 — enfants de l'entraîneur ===");
    Console.WriteLine("1. Préparer une copie de sauvegarde pour les essais");
    Console.WriteLine("2. Déclarer un enfant");
    Console.WriteLine("3. Vérifier les relations (lecture seule)");
    Console.WriteLine("4. Retirer le lien avec un enfant");
    Console.WriteLine("5. Créer la fiche d'un enfant (identité, poste, statistiques)");
    Console.WriteLine("6. Appliquer une fiche");
    Console.WriteLine("7. Ajouter la photo d'un enfant");
    Console.WriteLine("0. Quitter");
    var choice = Ask("Choix");
    try
    {
        switch (choice)
        {
            case "1": CopySave(); break;
            case "2": WithFamily(writable: true, Declare); break;
            case "3": WithFamily(writable: false, (s, m, c) => Show(s, m, c, "Vérification")); break;
            case "4": WithFamily(writable: true, Remove); break;
            case "5": WithFamily(writable: false, NewSheet); break;
            case "6": ApplySheet(); break;
            case "7": AddPhoto(); break;
            case "0" or "": return 0;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erreur : {ex.Message}");
        Log($"ERREUR {ex}");
    }
}

string Ask(string question)
{
    Console.Write($"{question} : ");
    return Console.ReadLine()?.Trim() ?? "";
}

void Log(string line) => File.AppendAllText(logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");

void Say(string line)
{
    line = prefix + line;
    Console.WriteLine(line);
    Log(line);
}

T? Pick<T>(IReadOnlyList<T> items, Func<T, string> label) where T : class
{
    for (int i = 0; i < items.Count; i++) Console.WriteLine($"  {i + 1,3}. {label(items[i])}");
    return int.TryParse(Ask("Numéro (vide = annuler)"), out int n) && n >= 1 && n <= items.Count ? items[n - 1] : null;
}

void CopySave()
{
    string games = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Sports Interactive", "Football Manager 27", "games");
    var saves = new DirectoryInfo(games).GetFiles("*.fm").OrderByDescending(f => f.LastWriteTime).ToList();
    var source = Pick(saves, f => $"{f.Name}  ({f.LastWriteTime:g})");
    if (source is null) return;
    string target = Path.Combine(games, "test-relation.fm");
    for (int i = 2; File.Exists(target); i++) target = Path.Combine(games, $"test-relation-{i}.fm");
    source.CopyTo(target);
    Say($"Copie créée : {target}. Charge cette copie dans FM.");
}

// Attache le jeu, fait choisir l'entraîneur humain puis le jeune joueur.
void WithFamily(bool writable, Action<GameSession, StaffRecord, PlayerRecord> action)
{
    Console.WriteLine("Connexion au jeu (la partie doit être chargée)...");
    using var session = GameSession.Attach(GameSession.BuiltInProfiles(), writable);
    Log($"Connecté : {session.Profile.Build}, écriture {session.CanWrite}");
    if (writable && !session.CanWrite) throw new InvalidOperationException("Cette version du jeu est en lecture seule.");

    Console.WriteLine("Lecture du personnel et des joueurs...");
    var managers = new StaffRepository(session.Memory, session.Profile, session.ModuleBase)
        .LoadAll().Where(s => s.Kind.Manager).ToList();
    if (managers.Count == 0) throw new InvalidOperationException("Aucun entraîneur humain trouvé.");
    var manager = managers.Count == 1 ? managers[0] : Pick(managers, m => $"{m.DisplayName} ({m.Club?.DisplayName})");
    if (manager is null) return;
    var club = manager.Club ?? throw new InvalidOperationException($"{manager.DisplayName} n'a pas de club.");
    Say($"Entraîneur : {manager.DisplayName}, {club.DisplayName}");

    var today = session.ReadGameDate() ?? throw new InvalidOperationException("Date du jeu illisible.");
    var squad = session.Players.LoadAll()
        .Where(p => p.Club?.Address == club.Address)
        .OrderBy(p => p.AgeOn(today)).ThenBy(p => p.LastName)
        .ToList();
    if (squad.Count == 0) throw new InvalidOperationException("Aucun joueur au club.");
    var child = Pick(squad, p => $"{p.DisplayName}, {p.AgeOn(today)} ans, {p.PositionSummary}");
    if (child is not null) action(session, manager, child);
}

(PersonOwner Manager, PersonOwner Child) Owners(GameSession session, StaffRecord manager, PlayerRecord child) =>
    (PersonOwner.Of(manager, session.Profile), PersonOwner.Of(child, session.Profile));

void Show(GameSession session, StaffRecord manager, PlayerRecord child, string title)
{
    var (m, c) = Owners(session, manager, child);
    Say($"--- {title} ---");
    Describe(session, $"{manager.DisplayName} → {child.DisplayName}", m, session.PersonOf(child));
    Describe(session, $"{child.DisplayName} → {manager.DisplayName}", c, m.Address);
}

void Describe(GameSession session, string label, PersonOwner from, ulong target)
{
    var statuses = session.ReadStatuses(from);
    var rows = statuses.Entries.Where(e => e.Target == target).ToList();
    Say($"{label} : {(rows.Count == 0 ? "aucune relation" : "")} (total de lignes chez cette personne : {statuses.Entries.Count})");
    foreach (var e in rows)
        Say($"    type {e.Type}, raison {e.Plus8}, valeur {e.Value}, drapeaux 0x{e.Flags:X2}");
}

void Declare(GameSession session, StaffRecord manager, PlayerRecord child)
{
    Show(session, manager, child, "Avant");
    Console.WriteLine($"Le programme va déclarer {child.DisplayName} comme enfant de {manager.DisplayName}.");
    Console.WriteLine("Il écrit dans la mémoire du jeu : la partie chargée doit être une copie d'essai.");
    if (!Ask("Taper oui pour continuer").Equals("oui", StringComparison.OrdinalIgnoreCase)) return;

    LinkFamily(session, manager, child, []);
    Show(session, manager, child, "Après");
    Console.WriteLine("Avance d'un jour dans FM, regarde les deux fiches, puis sauvegarde.");
}

// La raison décrit la cible : chez l'entraîneur « Enfant », chez le joueur « Parent ».
void LinkFamily(GameSession session, StaffRecord manager, PlayerRecord child, IReadOnlyList<PlayerRecord> siblings)
{
    var (m, c) = Owners(session, manager, child);
    Link(session, "Côté entraîneur", m, session.PersonOf(child), ReasonChild);
    Link(session, "Côté joueur", c, m.Address, ReasonParent);
    foreach (var sibling in siblings)
    {
        Link(session, $"Vers {sibling.DisplayName}", c, session.PersonOf(sibling), ReasonSibling);
        Link(session, $"Depuis {sibling.DisplayName}", session.Owner(sibling), session.PersonOf(child), ReasonSibling);
    }
}

void Link(GameSession session, string side, PersonOwner from, ulong target, int reason)
{
    try
    {
        var statuses = session.ReadStatuses(from);
        if (statuses.Holder == 0 || statuses.Begin == 0)
        {
            Say($"{side} : cette personne n'a encore aucune relation, cas non géré. Rien d'écrit.");
            return;
        }
        session.LoadState.EnsureWritable();
        var writer = new RelationshipWriter(session.Memory, session.Profile, session.ModuleBase);
        var existing = statuses.Entries.FirstOrDefault(e => e.Type == LikesPerson && e.Target == target);
        if (existing is null)
            writer.AddEntry(from, statuses, new RelationDraft(RelationCatalog.Find(LikesPerson)!, target, reason, 100, Permanent), session.AllocateGameBlock);
        else
            writer.UpdateEntry(from, existing, reason, 100, Permanent);
        Say($"{side} : relation {(existing is null ? "ajoutée" : "mise à jour")}.");
    }
    catch (Exception ex)
    {
        Say($"{side} : échec, {ex.Message}");
    }
}

void NewSheet(GameSession session, StaffRecord manager, PlayerRecord child)
{
    string first = Ask($"Prénom (vide = {child.FirstName})"), last = Ask($"Nom (vide = {manager.LastName})"), city = Ask("Ville de naissance (vide = inchangée)");
    var cities = new CityRepository(session.Memory, session.Profile, session.ModuleBase);
    string path = Fiche.Create(session, child, first.Length > 0 ? first : child.FirstName ?? "",
        last.Length > 0 ? last : manager.LastName ?? "", city.Length > 0 ? city : cities.CityOf(child)?.Name ?? "");
    Say($"Fiche créée : {path}");
    System.Diagnostics.Process.Start("notepad.exe", $"\"{path}\"");
}

void AddPhoto()
{
    var files = Directory.Exists(Fiche.Folder) ? new DirectoryInfo(Fiche.Folder).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTime).ToList() : [];
    if (files.Count == 0) { Console.WriteLine("Aucune fiche : utilise d'abord le choix 5."); return; }
    var file = Pick(files, f => f.Name);
    if (file is null) return;
    var line = File.ReadAllLines(file.FullName).FirstOrDefault(l => l.StartsWith("id ="))
        ?? throw new InvalidOperationException("La fiche n'a pas de ligne « id ».");
    string image = Ask("Chemin de l'image (tu peux la glisser dans cette fenêtre)").Trim('"');
    if (image.Length > 0) Photo.Add(long.Parse(line[4..].Trim()), image, Say);
}

// Tous les enfants d'un coup, dans l'ordre de création des fiches. Un échec n'arrête pas les autres.
void ApplyAll()
{
    using var session = GameSession.Attach(GameSession.BuiltInProfiles(), true);
    if (!session.CanWrite) throw new InvalidOperationException("Cette version du jeu est en lecture seule.");
    var sheets = new DirectoryInfo(Fiche.Folder).GetFiles("*.txt").OrderBy(f => f.CreationTime).ToList();
    int applied = 0;
    foreach (var sheet in sheets)
    {
        string? name = File.ReadAllLines(sheet.FullName).FirstOrDefault(l => l.StartsWith("prenom ="))?.Split('=', 2)[1].Trim();
        prefix = $"{(string.IsNullOrEmpty(name) ? sheet.Name : name)} : ";
        try
        {
            Fiche.Apply(session, sheet.FullName, _ => "oui", Say,
                _ => { Say("ATTENTION : le joueur choisi n'est plus disponible, choisis-en un autre."); return null; },
                (manager, child, siblings) => { LinkFamily(session, manager, child, siblings); applied++; });
        }
        catch (Exception ex)
        {
            Say($"Erreur : {ex.Message}");
            Log($"ERREUR {ex}");
        }
        prefix = "";
    }
    Say($"{applied} enfant(s) appliqué(s) sur {sheets.Count}. Avance d'un jour, vérifie les fiches, sauvegarde puis recharge.");
}

void ApplySheet()
{
    var files = Directory.Exists(Fiche.Folder) ? new DirectoryInfo(Fiche.Folder).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTime).ToList() : [];
    if (files.Count == 0) { Console.WriteLine("Aucune fiche : utilise d'abord le choix 5."); return; }
    var file = Pick(files, f => f.Name);
    if (file is null) return;
    Console.WriteLine("Connexion au jeu (la partie doit être chargée)...");
    using var session = GameSession.Attach(GameSession.BuiltInProfiles(), true);
    if (!session.CanWrite) throw new InvalidOperationException("Cette version du jeu est en lecture seule.");
    Fiche.Apply(session, file.FullName, Ask, Say,
        list => Pick(list, p => $"{p.DisplayName}, {p.PositionSummary}"),
        (manager, child, siblings) => LinkFamily(session, manager, child, siblings));
}

// Ne retire que les lignes qui ressemblent à celles écrites ici (raison Parent ou Enfant, permanentes).
void Remove(GameSession session, StaffRecord manager, PlayerRecord child)
{
    var (m, c) = Owners(session, manager, child);
    Show(session, manager, child, "Avant retrait");
    if (!Ask("Taper oui pour retirer le lien familial").Equals("oui", StringComparison.OrdinalIgnoreCase)) return;
    foreach (var (from, target) in new[] { (m, session.PersonOf(child)), (c, m.Address) })
    {
        var entry = session.ReadStatuses(from).Entries.FirstOrDefault(e => e.Type == LikesPerson && e.Target == target
            && e.Plus8 is ReasonParent or ReasonChild && e.Flags == Permanent);
        if (entry is null) continue;
        session.LoadState.EnsureWritable();
        new RelationshipWriter(session.Memory, session.Profile, session.ModuleBase).RemoveEntry(from, entry);
    }
    Show(session, manager, child, "Après retrait");
}
