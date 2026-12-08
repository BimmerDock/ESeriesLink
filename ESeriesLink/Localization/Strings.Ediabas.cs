namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Ediabas =
    [
        ("Ediabas.Interface.Icom", "ICOM", "ICOM"),
        ("Ediabas.Interface.Enet", "ENET", "ENET"),
        ("Ediabas.Interface.KDcan", "K+DCAN", "K+DCAN"),
        ("Ediabas.Interface.Offline", "Offline", "Offline"),
        ("Ediabas.Interface.Other", "another interface", "egyéb interfész"),

        ("Ediabas.AddressWritten", "The ICOM address of EDIABAS was {0}, it is now {1}.",
            "Az EDIABAS ICOM-címe {0} volt, átírtam: {1}."),
        ("Ediabas.EnetAddressWritten", "The ENET address of EDIABAS (through the ICOM) was {0}, it is now {1}.",
            "Az EDIABAS ENET-címe (az ICOM-on át) {0} volt, átírtam: {1}."),
        ("Ediabas.Switched", "EDIABAS switched from {0} to ICOM ({1}).",
            "Az EDIABAS-t {0} helyett ICOM-ra állítottam ({1})."),
        ("Ediabas.Restored", "ICOM released: EDIABAS is set back to {0}.",
            "Az ICOM felszabadult: az EDIABAS-t visszaállítottam erre: {0}."),
        ("Ediabas.RestartTools", "Restart {0} so that it uses the new setting.",
            "Indítsd újra: {0}, hogy már az új beállítást használja."),
        ("Ediabas.WriteFailed", "EDIABAS could not be changed: {0}", "Az EDIABAS-t nem sikerült módosítani: {0}"),
        ("Ediabas.NoRights",
            "your user may not write the EDIABAS folder ({0}). Change it in the ESeries Switch, or give your user write access to the folder.",
            "a felhasználód nem írhatja az EDIABAS mappáját ({0}). Állítsd át az ESeries Switch-csel, vagy adj írási jogot a mappához."),
        ("Ediabas.LineMissing", "there is no '{0}' line in the [{1}] section of {2}.", "a(z) {2} [{1}] részében nincs '{0}' sor."),

        ("Ediabas.AskActivity", "Your ICOM is reserved, but EDIABAS is set to {0}: switch it to ICOM on the ICOM's card.",
            "Az ICOM-od foglalva van, de az EDIABAS beállítása: {0}. Az ICOM kártyáján egy kattintással ICOM-ra állíthatod."),
        ("Ediabas.Question", "EDIABAS is set to {0}, so INPA, Tool32 and NCS Expert do not use this ICOM. Switch it to ICOM?",
            "Az EDIABAS beállítása: {0}, így az INPA, a Tool32 és az NCS Expert nem ezt az ICOM-ot használja. Átállítsam ICOM-ra?"),
        ("Ediabas.Switch", "Switch to ICOM", "Átállítás ICOM-ra"),
        ("Ediabas.Always", "Always switch", "Mindig automatikusan"),
        ("Ediabas.NotNow", "Not now", "Most nem"),

        ("Settings.Ediabas", "EDIABAS (INPA, Tool32, NCS Expert)", "EDIABAS (INPA, Tool32, NCS Expert)"),
        ("Settings.Ediabas.Text",
            "Only in E-series mode (see the ESeries Switch). Every change is saved to C:\\ProgramData\\BimmerDock\\Backups first.",
            "Csak E-szériás módban (lásd az ESeries Switchet). Minden módosítás előtt mentés készül ide: C:\\ProgramData\\BimmerDock\\Backups."),
        ("Settings.Ediabas.Sync", "Reserving an ICOM writes its address into EDIABAS (and keeps it current)",
            "Foglaláskor írja be az ICOM címét az EDIABAS-ba (és tartsa naprakészen)"),
        ("Settings.Ediabas.Switch", "When EDIABAS is set to another interface:", "Ha az EDIABAS más interfészre van állítva:"),
        ("Settings.Ediabas.Ask", "Ask on the ICOM's card", "Kérdezzen rá az ICOM kártyáján"),
        ("Settings.Ediabas.Automatic", "Switch to ICOM without asking", "Állítsa át ICOM-ra kérdés nélkül"),
        ("Settings.Ediabas.Never", "Leave it as it is", "Hagyja, ahogy van"),
        ("Settings.Ediabas.Restore", "Releasing the ICOM sets the previous interface back (Offline if there was none)",
            "Felszabadításkor állítsa vissza az előző interfészt (ha nem volt, Offline-ra)"),
    ];
}
