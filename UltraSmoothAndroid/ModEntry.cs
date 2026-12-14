
using System;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewValley;

namespace UltraSmoothAndroid
{
    public sealed class ModEntry : Mod
    {
        public override void Entry(IModHelper helper)
        {
            Monitor.Log(
                "UltraSmooth Android diagnostic initialized.",
                LogLevel.Info
            );

            InspectItemMethods();
            InspectContextTagManager();
        }

        private void InspectItemMethods()
        {
            Type itemType = typeof(Item);

            Monitor.Log(
                "Inspecting Item context tag methods...",
                LogLevel.Info
            );

            foreach (MethodInfo method in itemType
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Instance |
                    BindingFlags.Static
                )
                .Where(p =>
                    p.Name.Contains(
                        "HasContextTag",
                        StringComparison.OrdinalIgnoreCase
                    )
                ))
            {
                LogMethod(method);
            }
        }

        private void InspectContextTagManager()
        {
            Assembly gameAssembly = typeof(Item).Assembly;

            Type managerType = gameAssembly.GetType(
                "StardewValley.ItemContextTagManager"
            );

            if (managerType == null)
            {
                Monitor.Log(
                    "ItemContextTagManager not found.",
                    LogLevel.Warn
                );
                return;
            }

            Monitor.Log(
                "Inspecting ItemContextTagManager...",
                LogLevel.Info
            );

            foreach (MethodInfo method in managerType
                .GetMethods(
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Instance |
                    BindingFlags.Static
                )
                .Where(p =>
                    p.Name.Contains(
                        "DoAllTagsMatch",
                        StringComparison.OrdinalIgnoreCase
                    )
                ))
            {
                LogMethod(method);
            }
        }

        private void LogMethod(MethodInfo method)
        {
            string parameters = string.Join(
                ", ",
                method.GetParameters().Select(p =>
                    $"{p.ParameterType.FullName} {p.Name}"
                )
            );

            Monitor.Log(
                $"Method: {method.DeclaringType?.FullName}.{method.Name}",
                LogLevel.Info
            );

            Monitor.Log(
                $"Return: {method.ReturnType.FullName}",
                LogLevel.Info
            );

            Monitor.Log(
                $"Parameters: ({parameters})",
                LogLevel.Info
            );
        }
    }
}
