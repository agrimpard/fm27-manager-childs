// Lecture seule : où en est le lieu de naissance d'un joueur ? (fm27-manager-children --diag <id>)
using Fm27Editor.Core.Game;
using Fm27Editor.Core.Memory;
using Fm27Editor.Core.Players;

static class Diagnostic
{
    public static void Run(int id)
    {
        using var session = GameSession.Attach(GameSession.BuiltInProfiles(), false);
        var players = session.Players.LoadAll();
        var cities = new CityRepository(session.Memory, session.Profile, session.ModuleBase);
        var nations = session.Nations.LoadAll().ToDictionary(n => n.Address, n => n.DisplayName);
        string Nation(ulong a) => nations.GetValueOrDefault(a, $"0x{a:X}");
        string City(ulong a) => a == 0 ? "aucune" : cities.Read(a) is { } c ? $"{c.Name} [{c.Id}], {Nation(c.Nation)} (0x{a:X})" : $"illisible 0x{a:X}";

        var p = players.First(x => x.Id == id);
        Console.WriteLine($"{p.DisplayName} : ville = {City(cities.CityPointer(p))}");

        Console.WriteLine("Villes nommées Caen :");
        var all = cities.LoadAll();
        foreach (var c in all.Where(c => c.Name == "Caen")) Console.WriteLine($"  {City(c.Address)}");

        Console.WriteLine("Joueurs du même club, ville lue en mémoire :");
        foreach (var other in players.Where(x => x.Club?.Address == p.Club?.Address).Take(25))
            Console.WriteLine($"  {other.DisplayName} ({other.Nationality?.DisplayName}) : {City(cities.CityPointer(other))}");

        // Les pointeurs vers une ville dans la partie « personne » : repère un second emplacement.
        var owner = PersonOwner.Of(p, session.Profile);
        var known = all.ToDictionary(c => c.Address);
        Console.WriteLine("Pointeurs vers une ville dans l'objet du joueur :");
        for (int offset = 0; offset < session.Profile.PlayerObjectSize; offset += 8)
            if (session.Memory.TryRead(p.Address + (ulong)offset, new byte[8]) && known.TryGetValue(session.Memory.ReadUInt64(p.Address + (ulong)offset), out var found))
                Console.WriteLine($"  +0x{offset:X} : {found.Name}");
    }
}

// Lecture seule : les prénoms existent-ils, et le club a-t-il des joueuses ? (--noms A,B,C)
static class NameCheck
{
    public static void Run(string list)
    {
        using var session = GameSession.Attach(GameSession.BuiltInProfiles(), false);
        var players = session.Players.LoadAll();
        var staff = new Fm27Editor.Core.Staff.StaffRepository(session.Memory, session.Profile, session.ModuleBase).LoadAll();
        foreach (var name in list.Split(','))
        {
            var found = players.Where(p => p.FirstName == name).ToList();
            Console.WriteLine($"{name} : {found.Count} joueurs ({found.Count(p => p.Gender.ToString() == "Women")} femmes), {staff.Count(s => s.FirstName == name)} membres du personnel");
        }
        var club = staff.First(s => s.Kind.Manager && s.Club is not null).Club!;
        Console.WriteLine($"Club : {club.DisplayName} (0x{club.Address:X}, {club.Gender})");
        foreach (var group in players.Where(p => p.Club is { } c && (c.DisplayName ?? "").Contains("Caen")).GroupBy(p => (p.Club!.Address, p.Club.DisplayName, p.Club.Gender)))
            Console.WriteLine($"  {group.Key.DisplayName} 0x{group.Key.Address:X} {group.Key.Gender} : {group.Count()} personnes, genres {string.Join(", ", group.GroupBy(p => p.Gender).Select(g => $"{g.Key}={g.Count()}"))}");
    }
}
