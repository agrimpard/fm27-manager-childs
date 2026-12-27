// Fiche d'un enfant : un fichier texte « clé = valeur », pré-rempli depuis un joueur existant puis appliqué à ce joueur.
using System.Globalization;
using System.Text;
using Fm27Editor.Core.Game;
using Fm27Editor.Core.Memory;
using Fm27Editor.Core.Offsets;
using Fm27Editor.Core.Players;
using Fm27Editor.Core.Staff;

static class Fiche
{
    static readonly (PlayerAttribute Id, string Name)[] Attributes =
    [
        (PlayerAttribute.Corners, "corners"), (PlayerAttribute.Crossing, "centres"), (PlayerAttribute.Dribbling, "dribbles"),
        (PlayerAttribute.Finishing, "finition"), (PlayerAttribute.FirstTouch, "controle_de_balle"), (PlayerAttribute.FreeKicks, "coups_francs"),
        (PlayerAttribute.Heading, "jeu_de_tete"), (PlayerAttribute.LongShots, "tirs_de_loin"), (PlayerAttribute.LongThrows, "touches_longues"),
        (PlayerAttribute.Marking, "marquage"), (PlayerAttribute.Passing, "passes"), (PlayerAttribute.PenaltyTaking, "penaltys"),
        (PlayerAttribute.Tackling, "tacles"), (PlayerAttribute.Technique, "technique"),
        (PlayerAttribute.Aggression, "agressivite"), (PlayerAttribute.Anticipation, "anticipation"), (PlayerAttribute.Bravery, "courage"),
        (PlayerAttribute.Composure, "sang_froid"), (PlayerAttribute.Concentration, "concentration"), (PlayerAttribute.Decisions, "decisions"),
        (PlayerAttribute.Determination, "determination"), (PlayerAttribute.Flair, "inspiration"), (PlayerAttribute.Leadership, "leadership"),
        (PlayerAttribute.OffTheBall, "appels_de_balle"), (PlayerAttribute.Positioning, "placement"), (PlayerAttribute.Teamwork, "collectif"),
        (PlayerAttribute.Vision, "vision"), (PlayerAttribute.WorkRate, "volume_de_jeu"),
        (PlayerAttribute.Acceleration, "acceleration"), (PlayerAttribute.Agility, "agilite"), (PlayerAttribute.Balance, "equilibre"),
        (PlayerAttribute.JumpingReach, "detente"), (PlayerAttribute.NaturalFitness, "qualites_physiques"), (PlayerAttribute.Pace, "vitesse"),
        (PlayerAttribute.Stamina, "endurance"), (PlayerAttribute.Strength, "puissance"),
        (PlayerAttribute.LeftFoot, "pied_gauche"), (PlayerAttribute.RightFoot, "pied_droit"),
        (PlayerAttribute.AerialReach, "domination_aerienne"), (PlayerAttribute.CommandOfArea, "autorite_surface"),
        (PlayerAttribute.Communication, "communication"), (PlayerAttribute.Eccentricity, "excentricite"), (PlayerAttribute.Handling, "prise_de_balle"),
        (PlayerAttribute.Kicking, "degagements"), (PlayerAttribute.OneOnOnes, "un_contre_un"), (PlayerAttribute.Reflexes, "reflexes"),
        (PlayerAttribute.RushingOut, "sorties"), (PlayerAttribute.TendencyToPunch, "tendance_a_boxer"), (PlayerAttribute.Throwing, "relance_a_la_main"),
        (PlayerAttribute.Consistency, "regularite"), (PlayerAttribute.Dirtiness, "vice"), (PlayerAttribute.ImportantMatches, "grands_matchs"),
        (PlayerAttribute.InjuryProneness, "propension_aux_blessures"), (PlayerAttribute.Versatility, "polyvalence"),
    ];

    static readonly (PlayerPosition Id, string Name)[] Positions =
    [
        (PlayerPosition.Goalkeeper, "GB"), (PlayerPosition.DefenderLeft, "DG"), (PlayerPosition.DefenderCentral, "DC"),
        (PlayerPosition.DefenderRight, "DD"), (PlayerPosition.WingBackLeft, "PL_G"), (PlayerPosition.WingBackRight, "PL_D"),
        (PlayerPosition.DefensiveMidfielder, "MD"), (PlayerPosition.MidfielderLeft, "MG"), (PlayerPosition.MidfielderCentral, "MC"),
        (PlayerPosition.MidfielderRight, "MDroit"), (PlayerPosition.AttackingMidLeft, "MOG"), (PlayerPosition.AttackingMidCentral, "MOC"),
        (PlayerPosition.AttackingMidRight, "MOD"), (PlayerPosition.Striker, "BT"),
    ];

    static readonly (PlayerField Id, string Name)[] Looks =
    [
        (PlayerField.SkinColour, "code_peau"), (PlayerField.HairColour, "code_cheveux"), (PlayerField.HairLength, "code_longueur_cheveux"),
    ];

    public static string Folder => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "fiches"));

    public static string Create(GameSession session, PlayerRecord p, string firstName, string lastName, string city)
    {
        var text = new StringBuilder();
        void Line(string key, object? value) => text.AppendLine($"{key} = {value}");
        text.AppendLine("# Modifie les valeurs, enregistre, puis choisis « Appliquer une fiche » dans l'outil.");
        text.AppendLine($"# Créée à partir de {p.DisplayName}. Ne change pas la ligne « id ».");
        Line("id", p.Id);
        Line("prenom", firstName);
        Line("nom", lastName);
        Line("naissance", p.DateOfBirth?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        Line("ville", city);
        Line("taille", p.Height);
        text.AppendLine().AppendLine("# Niveau actuel et potentiel, de 1 à 200.");
        Line("niveau", p.CurrentAbility);
        Line("potentiel", p.PotentialAbility);
        var fields = session.PlayerFields;
        text.AppendLine().AppendLine("# Apparence : codes internes du jeu, à essayer.");
        foreach (var (id, name) in Looks)
            if (fields.Read(p, id) is { } v) Line(name, v);
        text.AppendLine().AppendLine("# Postes, de 1 à 20 (20 = poste naturel).");
        foreach (var (id, name) in Positions) Line("poste_" + name, p.Position(id));
        text.AppendLine().AppendLine("# Attributs, de 1 à 20.");
        foreach (var (id, name) in Attributes) Line(name, p.Attribute(id));

        Directory.CreateDirectory(Folder);
        string safe = string.Concat($"{firstName}-{lastName}".Split(Path.GetInvalidFileNameChars()));
        string path = Path.Combine(Folder, safe + ".txt");
        for (int i = 2; File.Exists(path); i++) path = Path.Combine(Folder, $"{safe}-{i}.txt");
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
        return path;
    }

    static Dictionary<string, string> Parse(string path) => File.ReadAllLines(path)
        .Where(l => !l.TrimStart().StartsWith('#') && l.Contains('='))
        .Select(l => l.Split('=', 2))
        .ToDictionary(a => a[0].Trim(), a => a[1].Trim(), StringComparer.OrdinalIgnoreCase);

    public static void Apply(GameSession session, string path, Func<string, string> ask, Action<string> say,
        Func<IReadOnlyList<PlayerRecord>, PlayerRecord?> pick, Action<StaffRecord, PlayerRecord> declare)
    {
        var values = Parse(path);
        string? Text(string key) => values.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
        long? Number(string key) => Text(key) is not { } t ? null
            : long.TryParse(t, out long n) ? n : throw new FormatException($"« {key} » doit être un nombre, pas « {t} ».");

        int id = (int)(Number("id") ?? 0);
        bool girl = "F".Equals(Text("sexe"), StringComparison.OrdinalIgnoreCase);
        var today = session.ReadGameDate() ?? throw new InvalidOperationException("Date du jeu illisible.");
        var players = session.Players.LoadAll();
        var managers = new StaffRepository(session.Memory, session.Profile, session.ModuleBase).LoadAll()
            .Where(s => s.Kind.Manager && s.Club is not null).ToList();
        // La section féminine est un autre club du jeu, du même nom que celui de l'entraîneur.
        bool Same(StaffRecord m, PlayerRecord x) => x.Club is { } c && (girl
            ? c.Gender == Gender.Women && c.DisplayName == m.Club!.DisplayName
            : c.Address == m.Club!.Address);
        bool Fits(PlayerRecord x) => managers.Any(m => Same(m, x));

        var p = id == 0 ? null : players.FirstOrDefault(x => x.Id == id && Fits(x));
        if (p is null)
        {
            // Nouvelle fiche ou autre carrière : on choisit le joueur, sans reprendre celui d'une autre fiche.
            var taken = Directory.GetFiles(Folder, "*.txt").Where(f => f != path)
                .Select(f => Parse(f).GetValueOrDefault("id")).ToHashSet();
            var candidates = players.Where(x => Fits(x) && x.AgeOn(today) <= 23 && !taken.Contains(x.Id?.ToString()))
                .OrderBy(x => x.AgeOn(today)).ThenBy(x => x.LastName).ToList();
            if (candidates.Count == 0) throw new InvalidOperationException(girl
                ? "Aucune joueuse de 23 ans ou moins dans la section féminine du club."
                : "Aucun joueur disponible de 23 ans ou moins au club.");
            say($"Choisis qui deviendra {Text("prenom")}.");
            p = pick(candidates);
            if (p is null) return;
            id = p.Id ?? throw new InvalidOperationException("Ce joueur n'a pas d'identifiant.");
            File.WriteAllLines(path, File.ReadAllLines(path).Select(l => l.StartsWith("id =") ? $"id = {id}" : l), new UTF8Encoding(true));
        }
        p.GameDate = today;
        var manager = managers.First(m => Same(m, p));

        // Tout est préparé et contrôlé avant la première écriture.
        var changes = new List<(string Label, Action Write)>();
        var writer = new PlayerWriter(session.Memory, session.Profile, session.ModuleBase);
        var names = new Names(session, players, p, manager);
        string first = Text("prenom") ?? p.FirstName ?? "", last = Text("nom") ?? p.LastName ?? "";
        if (first != p.FirstName || last != p.LastName) names.Plan(changes, first, last);

        if (Text("naissance") is { } born)
        {
            var date = DateOnly.ParseExact(born, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            if (date != p.DateOfBirth) changes.Add(($"naissance {date:dd/MM/yyyy}", () => writer.SetDateOfBirth(p, date)));
        }
        if (Text("ville") is { } place)
        {
            // « Ville » ou « Ville, Pays ».
            var parts = place.Split(',', 2, StringSplitOptions.TrimEntries);
            string cityName = parts[0];
            ulong? country = parts.Length < 2 ? null
                : session.Nations.LoadAll().FirstOrDefault(n => n.DisplayName.Equals(parts[1], StringComparison.OrdinalIgnoreCase))?.Address
                    ?? throw new InvalidOperationException($"Pays « {parts[1]} » introuvable.");
            var cities = new CityRepository(session.Memory, session.Profile, session.ModuleBase);
            var current = cities.CityOf(p);
            if (!cityName.Equals(current?.Name, StringComparison.OrdinalIgnoreCase) || country is { } wanted && current?.Nation != wanted)
            {
                var found = cities.LoadAll().Where(c => c.Name.Equals(cityName, StringComparison.OrdinalIgnoreCase) && (country is null || c.Nation == country)).ToList();
                if (found.Count == 0) throw new InvalidOperationException($"Ville « {cityName} » introuvable.");
                // Entre plusieurs villes de même nom, celle du pays du joueur.
                var city = found.FirstOrDefault(c => c.Nation == p.Nationality?.Address) ?? found[0];
                changes.Add(($"ville {city.Name}", () =>
                    new PlayerOriginWriter(session.Memory, session.Profile, session.ModuleBase).SetCity(p, cities.CityPointer(p), city)));
            }
        }
        if (Number("taille") is { } height && height != p.Height)
            changes.Add(($"taille {height}", () => writer.SetHeight(p, (int)height)));
        if (Number("niveau") is { } ca && ca != p.CurrentAbility)
            changes.Add(($"niveau {ca}", () => writer.SetCurrentAbility(p, (int)ca)));
        if (Number("potentiel") is { } pa && pa != p.PotentialAbility)
            changes.Add(($"potentiel {pa}", () => writer.SetPotentialAbility(p, (int)pa)));

        long level = Number("niveau") ?? p.CurrentAbility, potential = Number("potentiel") ?? p.PotentialAbility;
        if (level > potential)
            say($"ATTENTION : niveau {level} supérieur au potentiel {potential}. Le jeu peut corriger ou dégrader le joueur.");

        var fields = session.PlayerFields;
        foreach (var (field, name) in Looks)
            if (Number(name) is { } v && fields.Read(p, field) is { } old && old != v)
            {
                fields.ValidateValue(field, v);
                changes.Add(($"{name} {v}", () => fields.Set(p, field, old, v)));
            }
        int Rating(string key, long v) => v is >= 1 and <= 20 ? (int)v : throw new FormatException($"« {key} » doit être entre 1 et 20.");
        foreach (var (position, name) in Positions)
            if (Number("poste_" + name) is { } v && v != p.Position(position))
            {
                int rating = Rating("poste_" + name, v);
                changes.Add(($"poste {name} {rating}", () => writer.SetPosition(p, position, rating)));
            }
        foreach (var (attribute, name) in Attributes)
            if (Number(name) is { } v && v != p.Attribute(attribute))
            {
                int rating = Rating(name, v);
                changes.Add(($"{name} {rating}", () => writer.SetAttribute(p, attribute, rating)));
            }

        say($"{p.DisplayName} (id {id}) : {changes.Count} changement(s) prévus.");
        foreach (var c in changes) say("  " + c.Label);
        say($"Lien familial avec {manager.DisplayName} : sera déclaré.");
        if (!ask("Partie d'essai chargée ? Taper oui pour écrire").Equals("oui", StringComparison.OrdinalIgnoreCase)) return;
        int done = 0;
        foreach (var (label, write) in changes)
        {
            try { session.LoadState.EnsureWritable(); write(); done++; }
            catch (Exception ex) { say($"  échec « {label} » : {ex.Message}"); }
        }
        declare(manager, p);
        // Chemins de photos relatifs au dossier du projet.
        string root = Path.GetFullPath(Path.Combine(Folder, ".."));
        foreach (var (photoId, image) in new[] { ((long)id, Text("photo")), ((long)manager.Id, Text("photo_entraineur")) })
            if (image is not null)
                try { Photo.Add(photoId, Path.GetFullPath(image, root), say); }
                catch (Exception ex) { say($"  photo non installée : {ex.Message}"); }
        say($"{done}/{changes.Count} changement(s) écrits. Avance d'un jour, vérifie la fiche, sauvegarde puis recharge.");
    }

    // Les noms sont des pointeurs vers des entrées partagées : on réutilise des entrées que le jeu possède déjà.
    sealed class Names(GameSession session, IReadOnlyList<PlayerRecord> players, PlayerRecord child, StaffRecord manager)
    {
        ulong At(PlayerRecord p, int offset) => session.Profile.PlayerField(p, offset);

        public void Plan(List<(string, Action)> changes, string first, string last)
        {
            var f = session.Profile.Fields;
            if (first != child.FirstName) Point(changes, $"prénom {first}", f.FirstName, FindFirst(first));
            if (last != child.LastName) Point(changes, $"nom {last}", f.LastName, FindLast(last));
            if (!string.IsNullOrEmpty(child.CommonName)) Point(changes, "surnom effacé", f.CommonName, 0);
            if (!string.IsNullOrEmpty(child.FullName)) Point(changes, $"nom complet {first} {last}", f.FullName, null, $"{first} {last}");
        }

        ulong FindFirst(string name)
        {
            var match = Preferred(players.Where(p => p.FirstName == name))
                ?? throw new InvalidOperationException($"Aucun joueur du jeu ne s'appelle « {name} » : prénom indisponible.");
            return session.Memory.ReadUInt64(At(match, session.Profile.Fields.FirstName));
        }

        ulong FindLast(string name)
        {
            // Le nom de l'entraîneur d'abord : c'est exactement la même entrée que la sienne.
            if (name == manager.LastName)
            {
                var owner = PersonOwner.Of(manager, session.Profile);
                return session.Memory.ReadUInt64(owner.At(session.Profile.Fields.LastName));
            }
            var match = Preferred(players.Where(p => p.LastName == name))
                ?? throw new InvalidOperationException($"Aucun joueur du jeu ne porte le nom « {name} » : nom indisponible.");
            return session.Memory.ReadUInt64(At(match, session.Profile.Fields.LastName));
        }

        PlayerRecord? Preferred(IEnumerable<PlayerRecord> matches)
        {
            var list = matches.ToList();
            return list.FirstOrDefault(p => p.Gender == child.Gender && p.Nationality?.Address == child.Nationality?.Address)
                ?? list.FirstOrDefault(p => p.Gender == child.Gender)
                ?? list.FirstOrDefault();
        }

        void Point(List<(string, Action)> changes, string label, int offset, ulong? entry, string? newText = null)
        {
            ulong at = At(child, offset), before = session.Memory.ReadUInt64(at);
            changes.Add((label, () =>
            {
                if (session.Memory.ReadUInt64(at) != before) throw new InvalidOperationException("La valeur a changé depuis la lecture.");
                ulong target = entry ?? NewString(newText!);
                if (!session.Memory.TryWrite(at, BitConverter.GetBytes(target)) || session.Memory.ReadUInt64(at) != target)
                    throw new InvalidOperationException("Écriture refusée.");
                File.AppendAllText(Path.Combine(Folder, "anciens-pointeurs.log"),
                    $"{DateTime.Now:s} id={child.Id} {label} : 0x{before:X} -> 0x{target:X}{Environment.NewLine}");
            }));
        }

        // Chaîne du jeu : longueur int32 puis les octets UTF-8. L'ancienne n'est pas libérée.
        ulong NewString(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            ulong at = session.AllocateGameBlock(4 + bytes.Length + 1);
            byte[] data = [.. BitConverter.GetBytes(bytes.Length), .. bytes, 0];
            if (!session.Memory.TryWrite(at, data)) throw new InvalidOperationException("Écriture de la chaîne refusée.");
            return at;
        }
    }
}
