using System.Resources;
using System.Collections.Concurrent;

namespace HotelManagement.Ui;

internal static class AppImages
{
    private static readonly ResourceManager Manager =
        new("HotelManagement.Properties.Resources", typeof(AppImages).Assembly);
    private static readonly ConcurrentDictionary<string, Image> SmallCache = new();

    public static Image? Get(string name) => Manager.GetObject(name) as Image;

    public static Image? Small(string name)
    {
        var source = Get(name);
        return source == null ? null : SmallCache.GetOrAdd(name, _ => new Bitmap(source, new Size(20, 20)));
    }
}
