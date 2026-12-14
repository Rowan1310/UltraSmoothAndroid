
using System;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewValley;

namespace UltraSmoothAndroid;

internal static class MachineRuntimeInspector
{
    private static readonly string[] Keywords =
    {
        "Machine",
        "Minute",
        "Update",
        "Ready",
        "Output",
        "Input"
    };

    public static void LogRuntimeInfo(IMonitor monitor)
    {
        monitor.Log(
            "=== Machine Runtime Inspector ===",
            LogLevel.Info
        );

        InspectType(typeof(StardewValley.Object), monitor);
        InspectType(typeof(GameLocation), monitor);

        monitor.Log(
            "=== Machine Runtime Inspection Complete ===",
            LogLevel.Info
        );
    }

    private static void InspectType(
        Type type,
        IMonitor monitor)
    {
        monitor.Log(
            $"Inspecting type: {type.FullName}",
            LogLevel.Info
        );

        const BindingFlags flags =
            BindingFlags.Instance |
            BindingFlags.Static |
            BindingFlags.Public |
            BindingFlags.NonPublic |
            BindingFlags.DeclaredOnly;

        for (Type? current = type;
             current != null;
             current = current.BaseType)
        {
            foreach (MethodInfo method in current
                .GetMethods(flags)
                .Where(m => ContainsKeyword(m.Name)))
            {
                monitor.Log(
                    $"METHOD [{current.Name}]: {method}",
                    LogLevel.Info
                );
            }

            foreach (FieldInfo field in current
                .GetFields(flags)
                .Where(f => ContainsKeyword(f.Name)))
            {
                monitor.Log(
                    $"FIELD [{current.Name}]: " +
                    $"{field.FieldType.Name} {field.Name}",
                    LogLevel.Info
                );
            }

            foreach (PropertyInfo property in current
                .GetProperties(flags)
                .Where(p => ContainsKeyword(p.Name)))
            {
                monitor.Log(
                    $"PROPERTY [{current.Name}]: " +
                    $"{property.PropertyType.Name} {property.Name}",
                    LogLevel.Info
                );
            }
        }
    }

    private static bool ContainsKeyword(string name)
    {
        return Keywords.Any(keyword =>
            name.Contains(
                keyword,
                StringComparison.OrdinalIgnoreCase
            )
        );
    }
}
