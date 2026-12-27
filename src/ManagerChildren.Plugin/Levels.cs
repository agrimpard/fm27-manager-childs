// Profils tout prêts : niveau, potentiel et attributs adaptés au poste principal.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fm27ManagerChildren;

static class Levels
{
    // Level : niveau et potentiel (1-200) ; Base : attribut moyen (1-20).
    public sealed record Level(string Name, int Current, int Potential, int Base);

    public static readonly Level[] All =
    {
        new("Débutant", 40, 80, 6),
        new("Amateur", 65, 100, 8),
        new("Bon joueur", 95, 130, 11),
        new("Grand talent", 125, 165, 13),
        new("Prodige", 150, 200, 15),
    };

    static readonly HashSet<string> Keeper = Set("domination_aerienne autorite_surface communication prise_de_balle degagements un_contre_un reflexes sorties relance_a_la_main");
    static readonly HashSet<string> Outfield = Set("corners centres dribbles finition coups_francs jeu_de_tete tirs_de_loin touches_longues marquage penaltys tacles appels_de_balle");

    // Points forts et points faibles par famille de poste.
    static readonly HashSet<string> DefenderGood = Set("marquage tacles jeu_de_tete placement anticipation concentration courage puissance detente");
    static readonly HashSet<string> DefenderBad = Set("finition tirs_de_loin dribbles inspiration appels_de_balle");
    static readonly HashSet<string> MidfielderGood = Set("passes vision controle_de_balle technique decisions collectif volume_de_jeu endurance");
    static readonly HashSet<string> MidfielderBad = Set("jeu_de_tete touches_longues marquage");
    static readonly HashSet<string> AttackerGood = Set("finition dribbles appels_de_balle controle_de_balle sang_froid acceleration vitesse agilite");
    static readonly HashSet<string> AttackerBad = Set("marquage tacles placement touches_longues");
    static readonly HashSet<string> KeeperGood = Set("reflexes prise_de_balle un_contre_un autorite_surface communication concentration placement agilite detente");

    static HashSet<string> Set(string names) => names.Split(' ').ToHashSet();

    public static void Apply(Child child, Level level, List<string> attributes)
    {
        var position = child["poste_principal"];
        if (position.Length == 0) position = child["autres_postes"].Split(',')[0];
        bool keeper = position == "GB";
        var (good, bad) = position switch
        {
            "GB" => (KeeperGood, new HashSet<string>()),
            "DG" or "DC" or "DD" or "PL_G" or "PL_D" => (DefenderGood, DefenderBad),
            "MD" or "MG" or "MC" or "MDroit" or "MOC" => (MidfielderGood, MidfielderBad),
            "MOG" or "MOD" or "BT" => (AttackerGood, AttackerBad),
            _ => (new HashSet<string>(), new HashSet<string>()),
        };

        var random = new Random();
        child["niveau"] = level.Current.ToString();
        child["potentiel"] = level.Potential.ToString();
        foreach (var name in attributes)
        {
            if (name is "pied_gauche" or "pied_droit") continue;   // le pied fort ne dépend pas du niveau

            int value = level.Base + (good.Contains(name) ? 2 : bad.Contains(name) ? -3 : 0);
            if (Keeper.Contains(name) && !keeper || Outfield.Contains(name) && keeper) value = 2;
            else if (name is "vice" or "propension_aux_blessures") value = 6;              // bas = mieux
            else if (name is "excentricite" or "tendance_a_boxer") value = keeper ? 8 : 2;

            // Un peu de relief, pour éviter un joueur aux valeurs toutes identiques.
            child[name] = Math.Clamp(value + random.Next(-1, 2), 1, 20).ToString();
        }
    }
}
