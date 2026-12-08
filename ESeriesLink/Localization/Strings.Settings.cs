namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Settings =
    [
        ("Settings.Appearance", "Appearance", "Megjelenés"),
        ("Settings.Theme", "Theme", "Téma"),
        ("Settings.Theme.System", "Windows setting", "Windows beállítása"),
        ("Settings.Theme.Light", "Light", "Világos"),
        ("Settings.Theme.Dark", "Dark", "Sötét"),

        ("Settings.Exit", "When the app closes", "Az app bezárásakor"),
        ("Settings.Exit.Text",
            "An ICOM stays reserved after the app is closed, and no other program or PC can use it until it is released.",
            "Az ICOM az app bezárása után is foglalt marad, és amíg fel nem szabadítják, más program vagy gép nem használhatja."),
        ("Settings.Exit.Ask", "Ask whether to release the ICOMs I reserved", "Kérdezzen rá, felszabadítsa-e az általam foglalt ICOM-okat"),
        ("Settings.Exit.Release", "Always release them", "Mindig szabadítsa fel őket"),
        ("Settings.Exit.Keep", "Keep them reserved", "Maradjanak foglalva"),

        ("Settings.Data", "Data", "Adatok"),
        ("Settings.Data.Text", "Settings and log files of the app:", "Az app beállításai és naplófájljai:"),
    ];
}
