using System.IO.Compression;
using someui;

namespace someui.Sandbox;


public static class Program1
{
    public static void Main1(string[] args)
    {
        var path = "/Users/tim/.someui-assets/Fonts/JetBrains_Mono.zip";
        var zip = ZipFile.Open(path, ZipArchiveMode.Read);
        foreach (var entry in zip.Entries)
        {
            Console.WriteLine($"{entry.Name}");
        }
    }
}