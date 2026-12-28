// L'écran « Mes enfants » (UI Toolkit, le système des menus de FM).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27ManagerChildren;

static class Screen
{
    const string Unchanged = "(inchangé)";
    static readonly Color Back = new(0.07f, 0.08f, 0.12f, 1f), Panel = new(0.11f, 0.12f, 0.18f, 1f),
        Field = new(0.20f, 0.22f, 0.31f, 1f), Accent = new(0.43f, 0.11f, 0.82f, 1f), Muted = new(0.65f, 0.68f, 0.78f, 1f);

    static VisualElement _root, _list, _form, _bar;
    static ScrollView _scroll;
    static int _tab;
    static Label _status, _header;
    static Task<(bool Ok, string Output)> _task;
    static Action<bool, string> _done;
    static JsonElement? _state;
    static List<Child> _children = new();
    static Child _current;
    static readonly Dictionary<string, Func<string>> _inputs = new();
    static Select _sex, _player;
    static readonly List<string> _playerIds = new();
    static string _shownSex;
    static Select _club;
    static string _shownClub;
    static HashSet<string> _loadedClubs = new();   // clubs demandés à la dernière lecture
    static bool _confirmDelete;
    static readonly List<(TextField Field, int Max)> _numbers = new();

    public static bool IsOpen => _root != null && _root.parent != null;

    public static void Toggle()
    {
        try
        {
            if (IsOpen) { Capture(); _root.RemoveFromHierarchy(); _root = null; _sex = _player = _club = null; _inputs.Clear(); _numbers.Clear(); Shortcuts.Restore(); return; }
            var host = Host();
            if (host == null) { Plugin.Logger.LogWarning("Aucun document d'interface actif."); return; }
            Build(host);
            Refresh();
        }
        catch (Exception ex) { Plugin.Logger.LogError($"Écran impossible : {ex}"); }
    }

    // À chaque image : récupère la réponse de l'outil et suit le choix fille/garçon.
    public static void Tick()
    {
        try
        {
            if (_task is { IsCompleted: true })
            {
                var (ok, output) = _task.Result;
                _task = null;
                if (IsOpen) _done(ok, output);
            }
            if (!IsOpen) { Shortcuts.Restore(); return; }
            Shortcuts.Suspend();
            Limit();
            Select.Tick();
            if (_sex != null && _sex.Value != _shownSex) FillClubs();
            else if (_club != null && ChosenClub != _shownClub) { _current["id"] = ""; FillPlayers(); }
            // Un club qu'on vient de choisir : ses joueurs ne sont pas encore lus.
            if (_sex != null && _task == null && _shownClub is { Length: > 0 } && !_loadedClubs.Contains(_shownClub)) Refresh();
        }
        catch (Exception ex) { Plugin.Logger.LogError($"Écran : {ex}"); _task = null; _sex = null; }
    }

    static UIDocument Host()
    {
        UIDocument host = null;
        foreach (var item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UIDocument>()))
        {
            var document = item.TryCast<UIDocument>();
            if (document == null || document.rootVisualElement == null || !document.isActiveAndEnabled) continue;
            if (host == null || document.sortingOrder >= host.sortingOrder) host = document;
        }
        return host;
    }

    static VisualElement Box(VisualElement parent, bool row = false)
    {
        var box = new VisualElement();
        if (row) box.style.flexDirection = FlexDirection.Row;
        parent.Add(box);
        return box;
    }

    static Label Text(VisualElement parent, string text, int size = 15, Color? color = null)
    {
        var label = new Label(text);
        label.style.fontSize = size;
        label.style.color = color ?? Color.white;
        label.style.whiteSpace = WhiteSpace.Normal;
        parent.Add(label);
        return label;
    }

    static Button Action(VisualElement parent, string text, Action click, bool primary = false)
    {
        var button = new Button(click) { text = text };
        button.style.backgroundColor = primary ? Accent : Field;
        button.style.color = Color.white;
        button.style.fontSize = 15;
        button.style.height = 34;
        button.style.marginRight = 8; button.style.marginBottom = 6;
        button.style.paddingLeft = 16; button.style.paddingRight = 16;
        parent.Add(button);
        return button;
    }

    static void Build(UIDocument host)
    {
        _root = new VisualElement();
        var s = _root.style;
        s.position = Position.Absolute;
        s.left = new Length(6, LengthUnit.Percent); s.top = new Length(5, LengthUnit.Percent);
        s.width = new Length(88, LengthUnit.Percent); s.height = new Length(90, LengthUnit.Percent);
        s.backgroundColor = Back;
        s.paddingLeft = 20; s.paddingRight = 20; s.paddingTop = 14; s.paddingBottom = 14;
        host.rootVisualElement.Add(_root);

        var top = Box(_root, row: true);
        top.style.justifyContent = Justify.SpaceBetween;
        var titles = Box(top);
        Text(titles, "Mes enfants", 26);
        _header = Text(titles, "", 14, Muted);
        var actions = Box(top, row: true);
        Action(actions, "Actualiser", Refresh);
        Action(actions, "Ouvrir le dossier des photos", OpenPhotos);
        Action(actions, "Fermer (F9)", Toggle);

        var body = Box(_root, row: true);
        body.style.flexGrow = 1; body.style.flexShrink = 1; body.style.marginTop = 10;

        var left = Box(body);
        left.style.width = 230; left.style.backgroundColor = Panel;
        left.style.paddingLeft = 10; left.style.paddingTop = 10; left.style.paddingRight = 10;
        Action(left, "+ Ajouter un enfant", Add, primary: true);
        _list = Box(left);
        var apply = Action(left, "Appliquer tous les enfants", ApplyAll, primary: true);
        apply.style.marginTop = 24;

        var scroll = new ScrollView();
        scroll.style.flexGrow = 1; scroll.style.flexShrink = 1; scroll.style.marginLeft = 12;
        body.Add(scroll);
        _scroll = scroll;
        _form = new VisualElement();
        scroll.Add(_form);

        _bar = Box(_root, row: true);
        _bar.style.marginTop = 8;
        var messages = new ScrollView();
        messages.style.maxHeight = 110; messages.style.flexShrink = 0;
        _root.Add(messages);
        _status = Text(messages, "", 14);
        _status.style.marginTop = 8;
    }

    static void Refresh() => Refresh("");

    static void Refresh(string message)
    {
        if (_task != null) return;
        Capture();
        _status.text = "Lecture de la partie…";
        if (_children.Count == 0) _children = Child.LoadAll();
        _loadedClubs = _children.Select(c => c["club"]).Where(c => c.Length > 0).ToHashSet();
        _task = Engine.Run(new[] { "--etat" }.Concat(_loadedClubs).ToArray());
        _done = (ok, output) =>
        {
            if (!ok) { _status.text = output; _header.text = "Charge une carrière puis clique sur « Actualiser »."; return; }
            _state = JsonDocument.Parse(output).RootElement.Clone();
            _header.text = $"{Get("entraineur")} — {Get("club")}";
            _status.text = message;
            Capture();   // ce qui a été tapé pendant la lecture
            Recognize();
            _current = _children.FirstOrDefault(c => c.Path == _current?.Path) ?? _children.FirstOrDefault();
            ShowList();
            ShowForm();
        };
    }

    static IEnumerable<(string Id, bool Girl, bool IsChild, string FirstName, string Club)> Players() =>
        _state.Value.GetProperty("joueurs").EnumerateArray().Select(p => (p.GetProperty("id").GetInt32().ToString(),
            p.GetProperty("fille").GetBoolean(), p.GetProperty("enfant").GetBoolean(), p.GetProperty("prenom").GetString(), p.GetProperty("club").GetString()));

    // Les fiches servent à plusieurs carrières : un enfant déjà présent dans celle-ci reprend son propre joueur.
    static void Recognize()
    {
        var players = Players().Where(p => p.IsChild).ToList();
        foreach (var child in _children)
        {
            var found = players.FirstOrDefault(p => p.Girl == (child["sexe"] == "F")
                && string.Equals(p.FirstName, child["prenom"], StringComparison.OrdinalIgnoreCase));
            if (found.Id == null) continue;
            child["id"] = found.Id;
            child["club"] = found.Club;
        }
    }

    static string Get(string name) => _state is { } s && s.TryGetProperty(name, out var v) ? v.GetString() : "";

    static List<string> Strings(JsonElement array) => array.EnumerateArray().Select(e => e.GetString()).ToList();

    static void ShowList()
    {
        _list.Clear();
        if (_children.Count == 0) Text(_list, "Aucun enfant pour l'instant.", 14, Muted);
        foreach (var child in _children)
        {
            var item = child;
            Action(_list, item.Title, () => { Capture(); _current = item; _confirmDelete = false; ShowList(); ShowForm(); }, primary: item == _current);
        }
    }

    static void Add()
    {
        if (_state == null) { _status.text = "La partie n'a pas encore été lue : clique sur « Actualiser »."; return; }
        Capture();
        _current = new Child();
        _current["nom"] = Get("nom");
        _current["sexe"] = "G";
        _children.Add(_current);
        ShowList();
        ShowForm();
    }

    // ---- Formulaire ----

    static VisualElement Section(VisualElement page, string title)
    {
        var section = Box(page);
        section.style.backgroundColor = Panel;
        section.style.marginBottom = 10;
        section.style.paddingLeft = 14; section.style.paddingRight = 14; section.style.paddingTop = 10; section.style.paddingBottom = 10;
        Text(section, title, 19).style.marginBottom = 6;
        var grid = Box(section, row: true);
        grid.style.flexWrap = Wrap.Wrap;
        return grid;
    }

    static VisualElement Cell(VisualElement grid, string label, int percent)
    {
        var cell = Box(grid);
        cell.style.width = new Length(percent, LengthUnit.Percent);
        cell.style.paddingRight = 12; cell.style.marginBottom = 6;
        Text(cell, label, 13, Muted);
        return cell;
    }

    static TextField Input(VisualElement grid, string key, string label, int percent = 33)
    {
        var field = new TextField { value = _current[key] };
        Cell(grid, label, percent).Add(field);
        _inputs[key] = () => field.value?.Trim() ?? "";
        return field;
    }

    // Champ limité à un nombre entre 1 et max.
    static void Number(VisualElement grid, string key, string label, int max, int percent)
    {
        var field = Input(grid, key, label, percent);
        field.maxLength = max.ToString().Length;
        _numbers.Add((field, max));
    }

    // Vérifié à chaque image : on retire ce qui n'est pas un chiffre, le zéro et ce qui dépasse.
    static void Limit()
    {
        foreach (var (field, max) in _numbers)
        {
            var text = field.value ?? "";
            var digits = new string(text.Where(c => c is >= '0' and <= '9').ToArray()).TrimStart('0');
            if (digits.Length > 0 && (digits.Length > 9 || int.Parse(digits) > max)) digits = max.ToString();
            if (digits != text) field.value = digits;
        }
    }

    static Select Choice(VisualElement grid, string label, List<string> options, string selected, int percent = 33) =>
        new(Cell(grid, label, percent), options, options.IndexOf(selected));

    static void Pick(VisualElement grid, string key, string label, List<string> options, int percent = 33)
    {
        var field = Choice(grid, label, new[] { Unchanged }.Concat(options).ToList(), _current[key], percent);
        _inputs[key] = () => field.Value == Unchanged ? "" : field.Value;
    }

    static readonly string[] Tabs = { "Identité", "Physique", "Football", "Attributs", "Photos" };

    static void ShowForm()
    {
        _form.Clear();
        _bar.Clear();
        _inputs.Clear();
        _numbers.Clear();
        _sex = _player = _club = null;
        if (_state is not { } state) return;
        if (_current == null)
        {
            Text(_form, "Clique sur « + Ajouter un enfant » pour commencer.", 17, Muted);
            return;
        }

        var tabs = Box(_form, row: true);
        var pages = new List<VisualElement>();
        var heads = new List<Button>();
        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i;
            heads.Add(Action(tabs, Tabs[i], () => ShowTab(pages, heads, index)));
        }
        VisualElement Page()
        {
            var page = Box(_form);
            pages.Add(page);
            return page;
        }

        var identityPage = Page();
        var identity = Section(identityPage, "Identité");
        Input(identity, "prenom", "Prénom");
        Input(identity, "nom", "Nom");
        _sex = Choice(identity, "Fille ou garçon", new List<string> { "Garçon", "Fille" }, _current["sexe"] == "F" ? "Fille" : "Garçon");
        Input(identity, "naissance", "Date de naissance (jj/mm/aaaa)");
        Input(identity, "ville", "Ville de naissance");
        var countries = MainCountriesFirst(Strings(state.GetProperty("pays")));
        Pick(identity, "pays", "Nationalité", countries);
        Pick(identity, "pays2", "Seconde nationalité (ajoutée)", countries);
        Text(identity, "Les langues des nationalités choisies sont ajoutées automatiquement.", 13, Muted);

        var replaced = Section(identityPage, "Club et joueur remplacé");
        _club = Choice(replaced, "Club où il joue", new List<string>(), "", 100);
        _player = Choice(replaced, "Ce joueur prendra l'identité de ton enfant", new List<string>(), "", 100);
        FillClubs();

        var look = state.GetProperty("apparence");
        var body = Section(Page(), "Physique");
        Number(body, "taille", "Taille (cm)", 220, 33);
        Pick(body, "corpulence", "Corpulence", Strings(look.GetProperty("corpulence")));
        Pick(body, "origine", "Origine", Strings(look.GetProperty("origine")));
        Pick(body, "teint", "Teint (1 clair, 19 foncé)", Strings(look.GetProperty("teint")));
        Pick(body, "cheveux", "Couleur des cheveux", Strings(look.GetProperty("cheveux")));
        Pick(body, "longueur_cheveux", "Longueur des cheveux", Strings(look.GetProperty("longueur_cheveux")));

        var footballPage = Page();
        var positions = Strings(state.GetProperty("postes"));
        var posts = Section(footballPage, "Postes");
        MainPosition(posts, positions);
        OtherPositions(posts, positions);

        var football = Section(footballPage, "Niveau");
        var levels = Box(football, row: true);
        levels.style.width = new Length(100, LengthUnit.Percent);
        levels.style.flexWrap = Wrap.Wrap;
        Text(levels, "Remplir niveau, potentiel et attributs (choisis d'abord le poste) :", 13, Muted).style.width = new Length(100, LengthUnit.Percent);
        foreach (var level in Levels.All)
        {
            var chosen = level;
            Action(levels, chosen.Name, () => Fill(chosen));
        }
        Number(football, "niveau", "Niveau actuel (1-200)", 200, 25);
        Number(football, "potentiel", "Potentiel (1-200)", 200, 25);

        Attributes(Section(Page(), "Attributs, de 1 à 20 (vide = inchangé)"), Strings(state.GetProperty("attributs")));

        var photos = Section(Page(), "Photos (dépose les images dans le dossier des photos, puis « Actualiser »)");
        var files = Directory.Exists(PhotoFolder)
            ? Directory.GetFiles(PhotoFolder).Select(f => "photos/" + Path.GetFileName(f)).ToList() : new List<string>();
        Pick(photos, "photo", "Photo de l'enfant", files, 50);
        Pick(photos, "photo_entraineur", "Photo de l'entraîneur", files, 50);

        Action(_bar, "Enregistrer les fiches", Save);
        Action(_bar, _confirmDelete ? "Confirmer la suppression" : "Supprimer la fiche", Delete);
        ShowTab(pages, heads, _tab);
        Paint(_form);
    }

    // Les onglets non affichés restent construits : leur saisie est lue comme le reste.
    static void ShowTab(List<VisualElement> pages, List<Button> heads, int index)
    {
        if (index != _tab) _scroll.scrollOffset = Vector2.zero;
        _tab = index;
        for (int i = 0; i < pages.Count; i++)
        {
            pages[i].style.display = i == index ? DisplayStyle.Flex : DisplayStyle.None;
            heads[i].style.backgroundColor = i == index ? Accent : Field;
        }
    }

    static readonly Dictionary<string, string> PositionLabels = new()
    {
        ["GB"] = "Gardien", ["DG"] = "Défenseur gauche", ["DC"] = "Défenseur central", ["DD"] = "Défenseur droit",
        ["PL_G"] = "Piston gauche", ["MD"] = "Milieu défensif", ["PL_D"] = "Piston droit",
        ["MG"] = "Milieu gauche", ["MC"] = "Milieu central", ["MDroit"] = "Milieu droit",
        ["MOG"] = "Ailier gauche", ["MOC"] = "Meneur de jeu", ["MOD"] = "Ailier droit", ["BT"] = "Buteur",
    };

    static string PositionLabel(string code) => PositionLabels.TryGetValue(code, out var label) ? label : code;

    static void MainPosition(VisualElement grid, List<string> positions)
    {
        var select = new Select(Cell(grid, "Poste principal", 33), new[] { Unchanged }.Concat(positions.Select(PositionLabel)).ToList(),
            positions.IndexOf(_current["poste_principal"]) + 1);
        _inputs["poste_principal"] = () => select.Index > 0 ? positions[select.Index - 1] : "";
    }

    // Cases à cocher disposées comme sur un terrain, l'attaque en haut.
    static void OtherPositions(VisualElement grid, List<string> positions)
    {
        var chosen = _current["autres_postes"].Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        // Fiches de la version précédente : un seul poste secondaire.
        if (chosen.Count == 0 && _current["poste_secondaire"].Length > 0) chosen.Add(_current["poste_secondaire"]);
        _current.Values.Remove("poste_secondaire");

        var pitch = Cell(grid, "Autres postes maîtrisés (clique pour cocher)", 67);
        string[][] rows =
        {
            new[] { "", "BT", "" }, new[] { "MOG", "MOC", "MOD" }, new[] { "MG", "MC", "MDroit" },
            new[] { "PL_G", "MD", "PL_D" }, new[] { "DG", "DC", "DD" }, new[] { "", "GB", "" },
        };
        foreach (var codes in rows)
        {
            var row = Box(pitch, row: true);
            foreach (var code in codes)
            {
                var cell = Box(row);
                cell.style.width = new Length(33, LengthUnit.Percent);
                if (!positions.Contains(code)) continue;
                Button box = null;
                void Draw()
                {
                    box.text = (chosen.Contains(code) ? "[X]  " : "[  ]  ") + PositionLabel(code);
                    box.style.backgroundColor = chosen.Contains(code) ? Accent : Field;
                }
                box = Action(cell, "", () => { if (!chosen.Remove(code)) chosen.Add(code); Draw(); });
                Draw();
            }
        }
        _inputs["autres_postes"] = () => string.Join(",", positions.Where(chosen.Contains));
    }

    static readonly (string Title, string Names)[] Groups =
    {
        ("Techniques", "centres controle_de_balle corners coups_francs dribbles finition jeu_de_tete marquage passes penaltys tacles technique tirs_de_loin touches_longues"),
        ("Mentaux", "agressivite anticipation appels_de_balle collectif concentration courage decisions determination inspiration leadership placement sang_froid vision volume_de_jeu"),
        ("Physiques", "acceleration agilite detente endurance equilibre puissance qualites_physiques vitesse pied_gauche pied_droit regularite grands_matchs polyvalence vice propension_aux_blessures"),
        ("Gardien", "autorite_surface communication degagements domination_aerienne excentricite prise_de_balle reflexes relance_a_la_main sorties tendance_a_boxer un_contre_un"),
    };

    static readonly Dictionary<string, string> Accents = new()
    {
        ["controle_de_balle"] = "Contrôle de balle", ["coups_francs"] = "Coups francs", ["jeu_de_tete"] = "Jeu de tête",
        ["agressivite"] = "Agressivité", ["decisions"] = "Décisions", ["determination"] = "Détermination", ["sang_froid"] = "Sang-froid",
        ["acceleration"] = "Accélération", ["agilite"] = "Agilité", ["detente"] = "Détente", ["equilibre"] = "Équilibre",
        ["qualites_physiques"] = "Qualités physiques", ["regularite"] = "Régularité", ["grands_matchs"] = "Grands matchs",
        ["polyvalence"] = "Polyvalence", ["propension_aux_blessures"] = "Blessures (propension)", ["degagements"] = "Dégagements",
        ["domination_aerienne"] = "Domination aérienne", ["excentricite"] = "Excentricité", ["reflexes"] = "Réflexes",
        ["relance_a_la_main"] = "Relance à la main", ["tendance_a_boxer"] = "Tendance à boxer", ["autorite_surface"] = "Autorité sur la surface",
        ["tirs_de_loin"] = "Tirs de loin", ["touches_longues"] = "Touches longues",
    };

    // Une colonne par famille, une ligne par attribut : tout tient sans défiler.
    static void Attributes(VisualElement grid, List<string> known)
    {
        foreach (var (title, names) in Groups)
        {
            var column = Box(grid);
            column.style.width = new Length(25, LengthUnit.Percent);
            column.style.paddingRight = 18;
            Text(column, title, 16).style.marginBottom = 4;
            foreach (var name in names.Split(' ').Where(known.Contains))
            {
                var row = Box(column, row: true);
                row.style.justifyContent = Justify.SpaceBetween;
                var label = Accents.TryGetValue(name, out var accented) ? accented
                    : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('_', ' '));
                Text(row, label, 14, Muted);
                var field = new TextField { value = _current[name], maxLength = 2 };
                field.style.width = 46; field.style.flexShrink = 0;
                row.Add(field);
                _inputs[name] = () => field.value?.Trim() ?? "";
                _numbers.Add((field, 20));
            }
        }
    }

    static void Fill(Levels.Level level)
    {
        Capture();
        Levels.Apply(_current, level, Strings(_state.Value.GetProperty("attributs")));
        ShowForm();
        _status.text = _current["poste_principal"].Length > 0
            ? $"Profil « {level.Name} » rempli pour le poste {_current["poste_principal"]}. Tu peux ajuster chaque valeur."
            : $"Profil « {level.Name} » rempli sans poste précis. Choisis un poste principal puis reclique pour l'adapter.";
    }

    // Les pays les plus courants en tête, puis les autres par ordre alphabétique. Noms français ou anglais selon le jeu.
    static List<string> MainCountriesFirst(List<string> countries)
    {
        string[] main =
        {
            "France", "Angleterre", "England", "Espagne", "Spain", "États-Unis", "United States", "Irlande", "Ireland", "Italie", "Italy",
            "Allemagne", "Germany", "Portugal", "Belgique", "Belgium", "Suisse", "Switzerland", "Pays-Bas", "Netherlands",
        };
        var top = main.Select(name => countries.FirstOrDefault(c => string.Compare(c, name, CultureInfo.InvariantCulture,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0)).Where(c => c != null).Distinct().ToList();
        return top.Concat(countries.Except(top)).ToList();
    }

    static string ChosenClub => _club.Index > 0 ? _club.Value : "";

    // La liste des clubs dépend du choix fille ou garçon.
    static void FillClubs()
    {
        if (_club == null || _state is not { } state) return;
        _shownSex = _sex.Value;
        bool girl = _sex.Value == "Fille";
        var names = Strings(state.GetProperty(girl ? "clubs_filles" : "clubs_garcons"));
        names.Insert(0, girl ? "Mon club (section féminine)" : "Mon club");
        _club.Set(names, Math.Max(0, names.IndexOf(_current["club"])));
        FillPlayers();
    }

    static void FillPlayers()
    {
        if (_player == null || _state is not { } state) return;
        _shownClub = ChosenClub;
        bool girl = _sex.Value == "Fille";
        var taken = _children.Where(c => c != _current).Select(c => c["id"]).ToHashSet();
        var labels = new List<string> { "(choisir)" };
        _playerIds.Clear();
        _playerIds.Add("");
        foreach (var p in state.GetProperty("joueurs").EnumerateArray())
        {
            string id = p.GetProperty("id").GetInt32().ToString();
            if (p.GetProperty("fille").GetBoolean() != girl || p.GetProperty("club").GetString() != _shownClub || taken.Contains(id)) continue;
            labels.Add(p.GetProperty("label").GetString());
            _playerIds.Add(id);
        }
        _player.Set(labels, _playerIds.IndexOf(_current["id"]));
    }

    // Les champs gardent le thème du jeu (texte clair sur fond clair) : on impose nos couleurs.
    static void Paint(VisualElement element)
    {
        if (element.ClassListContains("unity-base-field__input"))
        {
            element.style.backgroundColor = Field;
            element.style.color = Color.white;
        }
        if (element.ClassListContains("unity-text-element") && element.parent?.ClassListContains("unity-button") != true)
            element.style.color = element.ClassListContains("unity-label") ? element.style.color : Color.white;
        for (int i = 0; i < element.hierarchy.childCount; i++) Paint(element.hierarchy.ElementAt(i));
    }

    // ---- Actions ----

    // Recopie le formulaire affiché dans la fiche en mémoire, sans rien écrire sur le disque.
    static void Capture()
    {
        if (_current == null || _sex == null || _player == null || _inputs.Count == 0) return;
        foreach (var input in _inputs) _current[input.Key] = input.Value();
        _current["sexe"] = _sex.Value == "Fille" ? "F" : "G";
        if (_club != null) _current["club"] = ChosenClub;
        if (_playerIds.Count > 0)
            _current["id"] = _player.Index > 0 && _player.Index < _playerIds.Count ? _playerIds[_player.Index] : "";
    }

    // Enregistre toutes les fiches ; celles qui ont une valeur invalide sont signalées et gardées à l'écran.
    static void Save()
    {
        if (_state == null) return;
        Capture();
        var problems = new List<string>();
        int saved = 0;
        foreach (var child in _children)
            if (Check(child) is { } problem) problems.Add(problem);
            else { child.Save(); saved++; }
        ShowList();
        problems.Add($"{saved} fiche(s) enregistrée(s) sur {_children.Count}. Rien n'est encore changé dans la partie.");
        _status.text = string.Join("\n", problems);
    }

    // Complète la fiche avant de l'écrire ; renvoie ce qui l'empêche, ou null.
    static string Check(Child child)
    {
        // Fiches de la version précédente : un seul poste secondaire.
        if (!child.Values.ContainsKey("autres_postes")) child["autres_postes"] = child["poste_secondaire"];

        // Principal : 20. Cochés : 18 (20 s'il n'y a pas de principal). Les autres : 1. Rien de choisi : inchangé.
        var main = child["poste_principal"];
        var others = child["autres_postes"].Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        foreach (var position in Strings(_state.Value.GetProperty("postes")))
        {
            child.Values.Remove("poste_" + position);
            if (main.Length > 0 || others.Count > 0)
                child["poste_" + position] = position == main ? "20"
                    : others.Contains(position) ? (main.Length > 0 ? "18" : "20") : "1";
        }

        if (int.TryParse(child["taille"], out var height) && height < 120)
            return $"{child.Title} : taille attendue en centimètres, entre 120 et 220.";
        var born = child["naissance"];
        if (born.Length > 0 && !DateTime.TryParseExact(born, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return $"{child.Title} : date de naissance attendue au format jj/mm/aaaa, par exemple 07/05/2010.";
        return null;
    }

    // Toutes les fiches sont contrôlées et enregistrées avant la première écriture dans la partie.
    static void ApplyAll()
    {
        if (_task != null || _state == null) return;
        Capture();
        if (_children.Count == 0) { _status.text = "Ajoute d'abord un enfant."; return; }
        foreach (var child in _children)
        {
            // Le joueur retenu par la fiche peut venir d'une autre carrière : il doit exister dans celle-ci.
            var problem = child["prenom"].Length == 0 || !Players().Any(p => p.Id == child["id"] && p.Girl == (child["sexe"] == "F") && p.Club == child["club"])
                ? $"{child.Title} : il faut un prénom et le joueur remplacé dans cette carrière (ou supprime la fiche)."
                : _children.Any(c => c != child && c["id"] == child["id"])
                    ? $"{child.Title} : ce joueur est aussi choisi pour un autre enfant."
                    : Check(child);
            if (problem == null) continue;
            _current = child;
            ShowList();
            ShowForm();
            _status.text = problem;
            return;
        }
        foreach (var child in _children) child.Save();
        ShowList();
        _status.text = "Écriture des enfants dans la partie, patiente…";
        _task = Engine.Run("--appliquer-tout");
        _done = (_, output) =>
        {
            var lines = output.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            var important = lines.Where(l => l.Contains("ATTENTION") || l.Contains("échec") || l.Contains("Erreur"));
            var message = string.Join("\n", important.Concat(lines.TakeLast(1)).Distinct());
            _status.text = message;
            Refresh(message);
        };
    }

    static void Delete()
    {
        if (!_confirmDelete) { _confirmDelete = true; Capture(); ShowForm(); return; }
        _confirmDelete = false;
        _current.Delete();
        _children.Remove(_current);
        _current = _children.FirstOrDefault();
        ShowList();
        ShowForm();
        _status.text = "Fiche supprimée. Le joueur déjà modifié dans la partie n'est pas touché.";
    }

    static string PhotoFolder => Path.Combine(Engine.Data, "photos");

    static void OpenPhotos()
    {
        Directory.CreateDirectory(PhotoFolder);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{PhotoFolder}\""));
    }
}
