namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Activity =
    [
        ("Activity.Subtitle", "What happened since the app started. Everything is also written to the log file.",
            "Mi történt az app indulása óta. Minden a naplófájlba is bekerül."),
        ("Activity.Copy", "Copy", "Másolás"),
        ("Activity.Logs", "Log files", "Naplófájlok"),
        ("Activity.Empty", "Nothing yet.", "Még semmi."),

        ("Activity.Started", "Search started on: {0}", "Keresés elindult ezeken: {0}"),
        ("Activity.SearchPaused", "Search paused", "Keresés szüneteltetve"),
        ("Activity.SearchResumed", "Search resumed", "Keresés folytatva"),
        ("Activity.AdapterAdded", "Network adapter added: {0}", "Új hálózati adapter: {0}"),
        ("Activity.AdapterGone", "Network adapter gone: {0}", "Hálózati adapter eltűnt: {0}"),
        ("Activity.ManualAdded", "Address added to the search: {0}", "Cím hozzáadva a kereséshez: {0}"),
        ("Activity.ManualRemoved", "Address removed from the search: {0}", "Cím eltávolítva a keresésből: {0}"),

        ("Activity.Found", "{0} found at {1} via {2}", "{0} megtalálva: {1}, ezen: {2}"),
        ("Activity.Silent", "{0} stopped answering", "{0} nem válaszol"),
        ("Activity.Answering", "{0} answers again", "{0} újra válaszol"),
        ("Activity.Forgotten", "{0} has not answered for a while and was removed from the list",
            "{0} már egy ideje nem válaszol, lekerült a listáról"),
        ("Activity.CarConnected", "{0}: car connected, VIN {1}", "{0}: autó csatlakoztatva, alvázszám {1}"),
        ("Activity.CarDisconnected", "{0}: car disconnected", "{0}: autó lecsatlakoztatva"),
        ("Activity.VoltageLow", "{0}: battery low ({1})", "{0}: alacsony akkufeszültség ({1})"),
        ("Activity.VoltageCritical", "{0}: battery critically low ({1})", "{0}: kritikusan alacsony akkufeszültség ({1})"),

        ("Activity.Reserving", "Reserving {0} ({1})…", "{0} foglalása ({1})…"),
        ("Activity.Reserved", "{0} reserved", "{0} lefoglalva"),
        ("Activity.ReserveFailed", "{0} could not be reserved: {1}", "{0} foglalása nem sikerült: {1}"),
        ("Activity.Releasing", "Releasing {0} ({1})…", "{0} felszabadítása ({1})…"),
        ("Activity.Released", "{0} released", "{0} felszabadítva"),
        ("Commands.Reserve", "{0} asked to reserve {1}", "{0} kérte: {1} foglalása"),
        ("Commands.Release", "{0} asked to release {1}", "{0} kérte: {1} felszabadítása"),
        ("Commands.UnknownClient", "Another program", "Egy másik program"),
        ("Commands.NoNvm", "it has no reservation service", "nincs foglalási szolgáltatása"),
        ("Activity.ReleaseFailed", "{0} could not be released: {1}", "{0} felszabadítása nem sikerült: {1}"),
        ("Activity.TakenBy", "{0} is no longer reserved by you: {1} holds it now", "{0} már nem a te foglalásod: most a(z) {1} foglalja"),
        ("Activity.ReservedElsewhere", "{0} was reserved by another program or PC", "{0} foglalt lett egy másik program vagy gép által"),
        ("Activity.FreeAgain", "{0} is free again", "{0} újra szabad"),
        ("Activity.FreedElsewhere", "{0}, reserved by you, is free again: released elsewhere, or the ICOM restarted",
            "{0}, amit te foglaltál, újra szabad: máshol felszabadították, vagy újraindult az ICOM"),
        ("Activity.Http", "HTTP {0}, {1} attempt(s)", "HTTP {0}, {1} próbálkozás"),
        ("Activity.NoAnswer", "{0}, {1} attempt(s)", "{0}, {1} próbálkozás"),
    ];
}
