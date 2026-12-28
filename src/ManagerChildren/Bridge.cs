// Ce que l'écran en jeu demande à l'outil : l'état de la partie, en JSON.
using System.Text.Json;
using Fm27Editor.Core.Game;
using Fm27Editor.Core.Offsets;
using Fm27Editor.Core.Players;
using Fm27Editor.Core.Staff;

static class Bridge
{
    // otherClubs : les clubs choisis dans les fiches, dont il faut aussi lister les joueurs.
    public static string State(IReadOnlyCollection<string> otherClubs)
    {
        using var session = GameSession.Attach(GameSession.BuiltInProfiles(), false);
        var today = session.ReadGameDate() ?? throw new InvalidOperationException("Date du jeu illisible.");
        var managers = new StaffRepository(session.Memory, session.Profile, session.ModuleBase).LoadAll()
            .Where(s => s.Kind.Manager && s.Club is not null).ToList();
        if (managers.Count == 0) throw new InvalidOperationException("Aucun entraîneur avec un club : charge ta carrière.");
        var manager = managers[0];
        var club = manager.Club!;
        // Déjà enfant de l'entraîneur dans cette partie, quel que soit son club : lien « Likes Person »,
        // raison Enfant chez l'entraîneur ou Parent chez le joueur.
        var owner = PersonOwner.Of(manager, session.Profile);
        var targets = session.ReadStatuses(owner).Entries.Where(e => e.Type == 0x01 && e.Plus8 == 3).Select(e => e.Target).ToHashSet();
        bool IsChild(PlayerRecord p) => targets.Contains(session.PersonOf(p)) || session.ReadStatuses(session.Owner(p)).Entries
            .Any(e => e.Type == 0x01 && e.Plus8 == 1 && e.Target == owner.Address);

        var all = session.Players.LoadAll().Where(p => p.Club is not null && p.Id is not null).ToList();
        // Mon club : le club de l'entraîneur et, pour les filles, sa section féminine (autre club, même nom).
        bool Mine(PlayerRecord p) => p.Club!.Address == club.Address || p.Club.Gender == Gender.Women && p.Club.DisplayName == club.DisplayName;
        var players = all.Where(p => Mine(p) || otherClubs.Contains(p.Club!.DisplayName) || targets.Contains(session.PersonOf(p)))
            .OrderBy(p => p.AgeOn(today)).ThenBy(p => p.LastName)
            .Select(p =>
            {
                bool child = IsChild(p);
                return new
                {
                    id = p.Id,
                    fille = p.Club!.Gender == Gender.Women,
                    club = Mine(p) ? "" : p.Club.DisplayName,
                    enfant = child,
                    prenom = p.FirstName ?? "",
                    label = $"{p.DisplayName} — {p.AgeOn(today)} ans — {p.PositionSummary}{(child ? " (déjà ton enfant)" : "")}",
                };
            });
        List<string> Clubs(bool women) => all.Where(p => (p.Club!.Gender == Gender.Women) == women && !Mine(p))
            .Select(p => p.Club!.DisplayName).Where(n => !string.IsNullOrEmpty(n)).Distinct().Order().ToList();

        return JsonSerializer.Serialize(new
        {
            entraineur = manager.DisplayName,
            nom = manager.LastName,
            club = club.DisplayName,
            joueurs = players.ToList(),
            clubs_garcons = Clubs(false),
            clubs_filles = Clubs(true),
            pays = session.Nations.LoadAll().Select(n => n.DisplayName).Where(n => n.Length > 0).Order().ToList(),
            apparence = Appearance.All.ToDictionary(a => a.Key, a => a.Values.Select(v => v.Name).ToList()),
            postes = Fiche.PositionNames,
            attributs = Fiche.AttributeNames,
        });
    }
}
