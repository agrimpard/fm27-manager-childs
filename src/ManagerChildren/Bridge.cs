// Ce que l'écran en jeu demande à l'outil : l'état de la partie, en JSON.
using System.Text.Json;
using Fm27Editor.Core.Game;
using Fm27Editor.Core.Offsets;
using Fm27Editor.Core.Players;
using Fm27Editor.Core.Staff;

static class Bridge
{
    public static string State()
    {
        using var session = GameSession.Attach(GameSession.BuiltInProfiles(), false);
        var today = session.ReadGameDate() ?? throw new InvalidOperationException("Date du jeu illisible.");
        var managers = new StaffRepository(session.Memory, session.Profile, session.ModuleBase).LoadAll()
            .Where(s => s.Kind.Manager && s.Club is not null).ToList();
        if (managers.Count == 0) throw new InvalidOperationException("Aucun entraîneur avec un club : charge ta carrière.");
        var manager = managers[0];
        var club = manager.Club!;
        // Déjà enfant de l'entraîneur dans cette partie : lien « Likes Person », raison Parent.
        ulong father = PersonOwner.Of(manager, session.Profile).Address;
        bool IsChild(PlayerRecord p) => session.ReadStatuses(session.Owner(p)).Entries
            .Any(e => e.Type == 0x01 && e.Plus8 == 1 && e.Target == father);
        // Garçons : le club ; filles : la section féminine, un autre club du même nom.
        var players = session.Players.LoadAll()
            .Where(p => p.Club is { } c && p.Id is not null
                && (c.Address == club.Address || c.Gender == Gender.Women && c.DisplayName == club.DisplayName))
            .OrderBy(p => p.AgeOn(today)).ThenBy(p => p.LastName)
            .Select(p => (Player: p, Child: IsChild(p)))
            .Select(x => new
            {
                id = x.Player.Id,
                fille = x.Player.Club!.Gender == Gender.Women,
                enfant = x.Child,
                prenom = x.Player.FirstName ?? "",
                label = $"{x.Player.DisplayName} — {x.Player.AgeOn(today)} ans — {x.Player.PositionSummary}{(x.Child ? " (déjà ton enfant)" : "")}",
            });
        return JsonSerializer.Serialize(new
        {
            entraineur = manager.DisplayName,
            nom = manager.LastName,
            club = club.DisplayName,
            joueurs = players.ToList(),
            pays = session.Nations.LoadAll().Select(n => n.DisplayName).Where(n => n.Length > 0).Order().ToList(),
            apparence = Appearance.All.ToDictionary(a => a.Key, a => a.Values.Select(v => v.Name).ToList()),
            postes = Fiche.PositionNames,
            attributs = Fiche.AttributeNames,
        });
    }
}
