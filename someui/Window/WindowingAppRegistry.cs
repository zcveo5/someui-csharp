namespace someui;

public readonly record struct WindowingAppDescriptor(
    string Name,
    int Priority,
    Func<bool> IsSupported,
    Func<IWindowingApp> Create
);

public static class WindowingAppRegistry
{
    private static readonly List<WindowingAppDescriptor> _backends = [];

    public static void Register(
        string name,
        int priority,
        Func<bool> isSupported,
        Func<IWindowingApp> create)
    {
        _backends.Add(new(name, priority, isSupported, create));
    }

    public static WindowingAppDescriptor CreateBest(string? preferredName = null)
    {
        if (preferredName != null)
        {
            var match = _backends.FirstOrDefault(b =>
                b.Name.Equals(preferredName, StringComparison.OrdinalIgnoreCase) &&
                b.IsSupported());

            if (match.Create != null)
                return match;
        }

        var best = _backends
            .Where(b => b.IsSupported())
            .OrderByDescending(b => b.Priority)
            .FirstOrDefault();

        if (best.Create == null)
            throw new PlatformNotSupportedException("No supported windowing backend registered.");

        return best;
    }
}