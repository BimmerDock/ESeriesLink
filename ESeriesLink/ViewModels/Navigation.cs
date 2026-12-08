namespace ESeriesLink.ViewModels;

/// <summary>Lets a page open another one (e.g. the devices page opens the network page).</summary>
public static class Navigation
{
    public static event Action<Type>? Requested;

    public static void GoTo<T>() where T : PageViewModel => Requested?.Invoke(typeof(T));
}
