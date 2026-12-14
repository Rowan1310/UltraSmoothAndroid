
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
                "UltraSmooth Android v0.1 Diagnostic initialized.",
                LogLevel.Info
            );

            Assembly gameAssembly = typeof(Item).Assembly;

            Monitor.Log(
                $"Game assembly: {gameAssembly.FullName}",
                LogLevel.Info
            );

            InspectItemMethods();
            InspectManagerTypes(gameAssembly);

            Monitor.Log(
                "Diagnostic inspection completed.",
                LogLevel.Info
            );
        }

        private void InspectItemMethods()
        {
            Monitor.Log(
                "=== ITEM CONTEXT TAG METHODS ===",
                LogLevel.Info
            );

            Type itemType = typeof(Item);

            var methods = itemType.GetMethods(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static
            );

            foreach (MethodInfo method in methods.Where(m =>
                m.Name.Contains(
                    "ContextTag",
                    StringComparison.OrdinalIgnoreCase
                )))
            {
                LogMethod(method);
            }
        }

        private void InspectManagerTypes(Assembly assembly)
        {
            Monitor.Log(
                "=== CONTEXT TAG MANAGER TYPES ===",
                LogLevel.Info
            );

            Type[] types;

            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types
                    .OfType<Type>()
                    .ToArray();
            }

            var managers = types.Where(t =>
                t.Name.Contains(
                    "ItemContextTagManager",
                    StringComparison.OrdinalIgnoreCase
                )
            );

            foreach (Type manager in managers)
            {
                Monitor.Log(
                    $"Manager found: {manager.FullName}",
                    LogLevel.Info
                );

                var methods = manager.GetMethods(
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.Instance |
                    BindingFlags.Static |
                    BindingFlags.DeclaredOnly
                );

                foreach (MethodInfo method in methods.Where(m =>
                    m.Name.Contains(
                        "Tag",
                        StringComparison.OrdinalIgnoreCase
                    )))
                {
                    LogMethod(method);
                }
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

            Monitor.Log(
                $"Static: {method.IsStatic}",
                LogLevel.Info
            );
        }
    }
}
