// Valeurs physiques du jeu, avec leurs libellés (codes relevés par l'éditeur étudié, InformationLabels.cs).
using Fm27Editor.Core.Players;

static class Appearance
{
    static (int, string)[] Shades(string name, params int[] codes) => codes.Select((c, i) => (c, $"{name} {i + 1}")).ToArray();

    public static readonly (PlayerField Field, string Key, (int Code, string Name)[] Values)[] All =
    [
        (PlayerField.SkinColour, "teint", Enumerable.Range(1, 19).Select(i => (i, i.ToString())).ToArray()),
        (PlayerField.HairColour, "cheveux",
        [
            .. Shades("blond", 1, 7, 8), .. Shades("chatain clair", 2, 9, 10), .. Shades("brun", 3, 11, 12),
            .. Shades("noir", 5, 15, 16), .. Shades("roux", 4, 13, 14), .. Shades("gris", 6, 17, 18),
        ]),
        (PlayerField.HairLength, "longueur_cheveux", [(4, "chauve"), (0, "rase"), (1, "court"), (2, "mi-long"), (3, "long")]),
        (PlayerField.Ethnicity, "origine",
        [
            (0, "europe du nord"), (1, "mediterraneen ou hispanique"), (2, "nord-africain ou moyen-oriental"),
            (3, "africain ou caribeen"), (4, "asiatique"), (10, "asie de l'est"), (5, "asie du sud-est"),
            (6, "iles du pacifique"), (7, "amerindien"), (8, "aborigene"), (9, "metis"),
        ]),
        (PlayerField.BodyType, "corpulence", [(1, "tres mince"), (2, "mince et muscle"), (3, "muscle"), (4, "muscle et trapu"), (5, "trapu")]),
    ];

    public static string Help(string key) => string.Join(", ", All.First(a => a.Key == key).Values.Select(v => v.Name));
}
