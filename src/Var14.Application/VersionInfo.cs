using System;
using System.Reflection;

namespace Var14.Application;

/// <summary>
/// Надає інформацію про поточну версію збірки застосунку.
/// </summary>
public static class VersionInfo
{
    /// <summary>
    /// Повертає версію збірки без суфікса коміту.
    /// </summary>
    /// <returns>Рядок семантичної версії.</returns>
    public static string Current()
    {
        var assembly = typeof(VersionInfo).Assembly;
        var attribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        string raw = attribute?.InformationalVersion ?? "0.0.0";
        int plusIndex = raw.IndexOf('+', StringComparison.Ordinal);
        return plusIndex < 0 ? raw : raw[..plusIndex];
    }
}
