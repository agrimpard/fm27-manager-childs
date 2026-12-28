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

    public static string Folder { get; set; } = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "fiches"));

    public static IEnumerable<string> PositionNames => Positions.Select(p => p.Name);
    public static IEnumerable<string> AttributeNames => Attributes.Select(a => a.Name);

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
        Line("pays", p.Nationality?.DisplayName);
        text.AppendLine().AppendLine("# Apparence. teint : 1 (clair) à 19 (foncé).");
        foreach (var (field, key, list) in Appearance.All)
        {
            if (key != "teint") text.AppendLine($"# {key} : {Appearance.Help(key)}");
            long? code = fields.Read(p, field);
            Line(key, list.FirstOrDefault(v => v.Code == code).Name);
        }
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
        Func<IReadOnlyList<PlayerRecord>, PlayerRecord?> pick, Action<StaffRecord, PlayerRecord, IReadOnlyList<PlayerRecord>> declare)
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
        // « club » vide : celui de l'entraîneur.
        string? chosenClub = Text("club");
        bool Same(StaffRecord m, PlayerRecord x) => x.Club is { } c && (chosenClub is not null
            ? (c.Gender == Gender.Women) == girl && c.DisplayName == chosenClub
            : girl ? c.Gender == Gender.Women && c.DisplayName == m.Club!.DisplayName : c.Address == m.Club!.Address);
        bool Fits(PlayerRecord x) => managers.Any(m => Same(m, x));
        if (managers.Count == 0) throw new InvalidOperationException("Aucun entraîneur avec un club : charge ta carrière.");
        // Un enfant déjà lié reste le bon joueur, même s'il a changé de club depuis.
        bool Linked(StaffRecord m, PlayerRecord x) => session.ReadStatuses(session.Owner(x)).Entries
            .Any(e => e.Type == 0x01 && e.Plus8 == 1 && e.Target == PersonOwner.Of(m, session.Profile).Address);

        var p = id == 0 ? null : players.FirstOrDefault(x => x.Id == id && (Fits(x) || managers.Any(m => Linked(m, x))));
        if (p is null)
        {
            // Nouvelle fiche ou autre carrière : on choisit le joueur, sans reprendre celui d'une autre fiche.
            var taken = Directory.GetFiles(Folder, "*.txt").Where(f => f != path)
                .Select(f => Parse(f).GetValueOrDefault("id")).ToHashSet();
            var candidates = players.Where(x => Fits(x) && !taken.Contains(x.Id?.ToString()))
                .OrderBy(x => x.AgeOn(today)).ThenBy(x => x.LastName).ToList();
            if (candidates.Count == 0) throw new InvalidOperationException(girl
                ? "Aucune joueuse disponible : choisis un autre club dans la fiche."
                : "Aucun joueur disponible dans ce club.");
            say($"Choisis qui deviendra {Text("prenom")}.");
            p = pick(candidates);
            if (p is null) return;
            id = p.Id ?? throw new InvalidOperationException("Ce joueur n'a pas d'identifiant.");
            File.WriteAllLines(path, File.ReadAllLines(path).Select(l => l.StartsWith("id =") ? $"id = {id}" : l), new UTF8Encoding(true));
        }
        p.GameDate = today;
        var manager = managers.FirstOrDefault(m => Same(m, p)) ?? managers[0];

        // Tout est préparé et contrôlé avant la première écriture.
        var changes = new List<(string Label, Action Write)>();
        var writer = new PlayerWriter(session.Memory, session.Profile, session.ModuleBase);
        // Première application sur ce joueur : il n'a pas encore le lien « Parent » vers l'entraîneur.
        // Seulement alors on efface ses affinités, jamais celles que l'enfant a nouées ensuite.
        ulong father = PersonOwner.Of(manager, session.Profile).Address;
        bool IsChild(PlayerRecord x) => session.ReadStatuses(session.Owner(x)).Entries.Any(e => e.Type == 0x01 && e.Plus8 == 1 && e.Target == father);
        bool fresh = !IsChild(p);
        // Les nationalités de la fiche font foi à chaque application.
        bool foreignRemoved = PlanForget(session, p, Text("pays"), Text("pays2"), fresh, changes);
        var names = new Names(session, players, p, manager, say);
        string first = Text("prenom") ?? p.FirstName ?? "", last = Text("nom") ?? p.LastName ?? "";
        if (first != p.FirstName || last != p.LastName)
            try { names.Plan(changes, first, last); }
            catch (InvalidOperationException ex) { say($"ATTENTION : {ex.Message} Le nom actuel est conservé, le reste est appliqué."); }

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
        foreach (var (field, key, list) in Appearance.All)
        {
            if (Text(key) is not { } wanted) continue;
            var choice = list.FirstOrDefault(v => v.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase));
            if (choice.Name is null) throw new FormatException($"« {key} = {wanted} » inconnu. Choix : {Appearance.Help(key)}.");
            if (fields.Read(p, field) is not { } old || old == choice.Code) continue;
            fields.ValidateValue(field, choice.Code);
            changes.Add(($"{key} : {choice.Name}", () => fields.Set(p, field, old, choice.Code)));
        }
        if (Text("pays") is { } countryName && !countryName.Equals(p.Nationality?.DisplayName, StringComparison.OrdinalIgnoreCase))
        {
            var nation = session.Nations.LoadAll().FirstOrDefault(n => n.DisplayName.Equals(countryName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Pays « {countryName} » introuvable.");
            var current = p.Nationality ?? throw new InvalidOperationException("Ce joueur n'a pas de nationalité lisible.");
            changes.Add(($"pays {nation.DisplayName}", () =>
                new PlayerOriginWriter(session.Memory, session.Profile, session.ModuleBase).SetNationality(p, current.Address, nation)));
        }
        if (Text("pays2") is { } secondName)
        {
            var nation = session.Nations.LoadAll().FirstOrDefault(n => n.DisplayName.Equals(secondName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Pays « {secondName} » introuvable.");
            string? mainName = Text("pays") ?? p.Nationality?.DisplayName;
            var owner = session.Owner(p);
            bool Has(PlayerStatuses s) => s.Relationships.Any(r => r.Kind == RelationshipKind.OtherNationality && r.TargetAddress == nation.Address);
            if (!nation.DisplayName.Equals(mainName, StringComparison.OrdinalIgnoreCase) && !Has(session.ReadStatuses(owner)))
                // 80 : « sélectionnable pour ce pays ». Relu au moment d'écrire : la liste des relations a pu changer.
                changes.Add(($"seconde nationalité {nation.DisplayName}", () => session.AddOtherNationality(owner, session.ReadStatuses(owner), nation.Address, 80)));
        }
        PlanLanguages(session, p, players, Text("pays"), Text("pays2"), fresh || foreignRemoved, changes);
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
        // Frères et sœurs : les autres fiches dont le joueur est déjà lié à l'entraîneur dans cette partie.
        var ids = Directory.GetFiles(Folder, "*.txt").Where(f => f != path)
            .Select(f => Parse(f).GetValueOrDefault("id")).ToHashSet();
        var siblings = players.Where(x => x.Id != id && ids.Contains(x.Id?.ToString()) && IsChild(x)).ToList();

        say($"Lien familial avec {manager.DisplayName} : sera déclaré.");
        foreach (var s in siblings) say($"Lien frère/sœur avec {s.DisplayName} : sera déclaré.");
        if (!ask("Partie d'essai chargée ? Taper oui pour écrire").Equals("oui", StringComparison.OrdinalIgnoreCase)) return;
        int done = 0;
        foreach (var (label, write) in changes)
        {
            try { session.LoadState.EnsureWritable(); write(); done++; }
            catch (Exception ex) { say($"  échec « {label} » : {ex.Message}"); }
        }
        declare(manager, p, siblings);
        // Chemins de photos relatifs au dossier du projet.
        string root = Path.GetFullPath(Path.Combine(Folder, ".."));
        foreach (var (photoId, image) in new[] { ((long)id, Text("photo")), ((long)manager.Id, Text("photo_entraineur")) })
            if (image is not null)
                try { Photo.Add(photoId, Path.GetFullPath(image, root), say); }
                catch (Exception ex) { say($"  photo non installée : {ex.Message}"); }
        say($"{done}/{changes.Count} changement(s) écrits. Avance d'un jour, vérifie la fiche, sauvegarde puis recharge.");
    }

    // Relations de l'ancien joueur : personnes et clubs aimés ou détestés, autres nationalités.
    // Les autres lignes (inscriptions, formation, matchs joués) servent au jeu et restent.
    // Renvoie vrai si une ancienne nationalité est retirée.
    static bool PlanForget(GameSession session, PlayerRecord child, string? main, string? second, bool fresh, List<(string Label, Action Write)> changes)
    {
        ulong kept = second is null ? 0 : session.Nations.LoadAll()
            .FirstOrDefault(n => n.DisplayName.Equals(second, StringComparison.OrdinalIgnoreCase))?.Address ?? 0;
        bool Old(RelationEntry e) => fresh && e.Type is >= 0x01 and <= 0x04
            || e.Type == 0x09 && (main is not null || second is not null) && e.Target != kept;
        var old = session.ReadStatuses(session.Owner(child)).Entries.Where(Old).ToList();
        if (old.Count == 0) return false;
        string names = string.Join(", ", old.Select(e => e.TargetName).Where(n => n is not null));
        changes.Add(($"retrait de {old.Count} relation(s) ou nationalité(s) de l'ancien joueur ({names})", () =>
        {
            var owner = session.Owner(child);
            var writer = new RelationshipWriter(session.Memory, session.Profile, session.ModuleBase);
            // Relu après chaque retrait : les lignes se décalent.
            for (int i = 0; i < old.Count; i++)
                if (session.ReadStatuses(owner).Entries.FirstOrDefault(Old) is { } entry) writer.RemoveEntry(owner, entry);
        }));
        return old.Any(e => e.Type == 0x09);
    }

    // Langues des nationalités saisies. La langue d'un pays est celle que ses joueurs parlent le plus couramment.
    static void PlanLanguages(GameSession session, PlayerRecord child, IReadOnlyList<PlayerRecord> players,
        string? main, string? second, bool fresh, List<(string Label, Action Write)> changes)
    {
        if (!fresh && main is null && second is null) return;
        var reader = new LanguageReader(session.Memory, session.Profile, session.ModuleBase);
        var nations = session.Nations.LoadAll();
        var planned = new HashSet<ulong>();
        bool mainFound = false;
        foreach (var (country, level) in new[] { (main ?? child.Nationality?.DisplayName, 10), (second, 8) })
        {
            if (country is null || nations.FirstOrDefault(n => n.DisplayName.Equals(country, StringComparison.OrdinalIgnoreCase)) is not { } nation) continue;
            var spoken = players.Where(x => x.Nationality?.Address == nation.Address).Take(500)
                .SelectMany(x => reader.Read(x)).Where(l => l.Value == 10 && l.Name is not null)
                .GroupBy(l => l.LanguageObject).OrderByDescending(g => g.Count()).FirstOrDefault()?.First();
            if (spoken is null) continue;
            if (level == 10) mainFound = true;
            if (!planned.Add(spoken.LanguageObject)) continue;
            if (reader.Read(child).Any(l => l.LanguageObject == spoken.LanguageObject && l.Value >= level)) continue;

            var entry = new LanguageEntry(spoken.LanguageObject, spoken.LanguageId, spoken.Name!);
            changes.Add(($"langue {entry.Name} {level}/10", () =>
            {
                var owner = session.Owner(child);
                var current = session.ReadLanguages(owner);
                if (current.FirstOrDefault(l => l.LanguageObject == entry.Address) is { } known)
                    new LanguageWriter(session.Memory, session.Profile, session.ModuleBase).SetValue(owner, known, level);
                else session.AddLanguage(owner, current, entry, level);
            }));
        }

        // Après les ajouts. Sans la langue principale, on ne retire rien : l'enfant ne doit pas se retrouver sans langue.
        if (!fresh || !mainFound) return;
        var foreign = reader.Read(child).Where(l => !planned.Contains(l.LanguageObject)).ToList();
        if (foreign.Count == 0) return;
        changes.Add(($"retrait des langues de l'ancien joueur ({string.Join(", ", foreign.Select(l => l.Name))})", () =>
        {
            var owner = session.Owner(child);
            var writer = new LanguageWriter(session.Memory, session.Profile, session.ModuleBase);
            foreach (var _ in foreign)
            {
                var current = session.ReadLanguages(owner);
                if (current.FirstOrDefault(l => !planned.Contains(l.LanguageObject)) is { } extra) writer.Remove(owner, current, extra);
            }
        }));
    }

    // Les noms sont des pointeurs vers des entrées partagées : on réutilise des entrées que le jeu possède déjà.
    sealed class Names(GameSession session, IReadOnlyList<PlayerRecord> players, PlayerRecord child, StaffRecord manager, Action<string> say)
    {
        ulong At(PlayerRecord p, int offset) => session.Profile.PlayerField(p, offset);

        public void Plan(List<(string, Action)> changes, string first, string last)
        {
            var f = session.Profile.Fields;
            // Les deux sont cherchés avant de prévoir quoi que ce soit : jamais de nom changé à moitié.
            var firstEntry = first != child.FirstName ? FindFirst(first) : null;
            ulong? lastEntry = last != child.LastName ? FindLast(last) : null;
            if (firstEntry is not null) Point(changes, $"prénom {first}", f.FirstName, null, null, firstEntry);
            if (lastEntry is { } le) Point(changes, $"nom {last}", f.LastName, le);
            if (!string.IsNullOrEmpty(child.CommonName)) Point(changes, "surnom effacé", f.CommonName, 0);
            if (!string.IsNullOrEmpty(child.FullName)) Point(changes, $"nom complet {first} {last}", f.FullName, null, $"{first} {last}");
        }

        // Prénom connu : on reprend son entrée. Inédit : on prévoit d'en préparer une au moment d'écrire.
        Func<ulong> FindFirst(string name)
        {
            if (Preferred(players.Where(p => p.FirstName == name)) is { } match)
            {
                ulong known = session.Memory.ReadUInt64(At(match, session.Profile.Fields.FirstName));
                return () => known;
            }
            ulong spare = SpareFirstName();
            say($"« {name} » n'existe pas dans le jeu : il sera créé (essai, à vérifier après rechargement).");
            return () => Rename(spare, name);
        }

        // Une case du tableau des prénoms (0x18 octets : texte, numéro, pays à +0xC, 0xFFFF à +0x10) que personne ne porte,
        // du même pays que le prénom actuel de l'enfant.
        ulong SpareFirstName()
        {
            const int Stride = 0x18;
            int offset = session.Profile.Fields.FirstName;
            var used = players.Select(p => session.Memory.ReadUInt64(At(p, offset))).ToHashSet();
            foreach (var s in new StaffRepository(session.Memory, session.Profile, session.ModuleBase).LoadAll())
                used.Add(session.Memory.ReadUInt64(PersonOwner.Of(s, session.Profile).At(offset)));
            var carried = players.Select(p => p.FirstName).ToHashSet();
            ushort country = BitConverter.ToUInt16(session.Memory.Read(session.Memory.ReadUInt64(At(child, offset)) + 0xC, 2));

            var entry = new byte[Stride];
            foreach (ulong candidate in used.Where(e => e != 0).Select(e => e + Stride).Where(e => !used.Contains(e)).OrderDescending())
            {
                if (!session.Memory.TryRead(candidate, entry)) continue;
                if (BitConverter.ToUInt16(entry, 0xC) != country || BitConverter.ToUInt16(entry, 0x10) != 0xFFFF) continue;
                var length = new byte[4];
                ulong text = BitConverter.ToUInt64(entry);
                if (!session.Memory.TryRead(text, length) || BitConverter.ToInt32(length) is < 2 or > 30) continue;
                var bytes = new byte[BitConverter.ToInt32(length)];
                if (session.Memory.TryRead(text + 4, bytes) && !carried.Contains(Encoding.UTF8.GetString(bytes))) return candidate;
            }
            throw new InvalidOperationException("Aucune case de prénom libre trouvée.");
        }

        ulong Rename(ulong entry, string name)
        {
            ulong before = session.Memory.ReadUInt64(entry), text = NewString(name);
            if (!session.Memory.TryWrite(entry, BitConverter.GetBytes(text)) || session.Memory.ReadUInt64(entry) != text)
                throw new InvalidOperationException("Écriture du prénom refusée.");
            File.AppendAllText(Path.Combine(Folder, "anciens-pointeurs.log"),
                $"{DateTime.Now:s} prénom créé « {name} » dans 0x{entry:X} : texte 0x{before:X} -> 0x{text:X}{Environment.NewLine}");
            return entry;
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

        void Point(List<(string, Action)> changes, string label, int offset, ulong? entry, string? newText = null, Func<ulong>? make = null)
        {
            ulong at = At(child, offset), before = session.Memory.ReadUInt64(at);
            changes.Add((label, () =>
            {
                if (session.Memory.ReadUInt64(at) != before) throw new InvalidOperationException("La valeur a changé depuis la lecture.");
                ulong target = make?.Invoke() ?? entry ?? NewString(newText!);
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
