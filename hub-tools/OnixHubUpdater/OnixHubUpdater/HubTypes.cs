using System.Reflection;

namespace OnixHubUpdater
{
    /// <summary>
    /// The hub types this updater supports, from the <see cref="HubIDAttribute"/>
    /// on each <see cref="OnixHub"/> subclass, and how to show hub information.
    /// </summary>
    internal static class HubTypes
    {
        static readonly Dictionary<uint, (Type Type, string Name)> supported = typeof(OnixHub).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(OnixHub).IsAssignableFrom(t))
            .Select(t => (Type: t, Hub: t.GetCustomAttribute<HubIDAttribute>()))
            .Where(t => t.Hub is not null)
            .ToDictionary(t => (uint)t.Hub!.ID, t => (t.Type, t.Hub!.Name));

        /// <summary>
        /// The <see cref="OnixHub"/> subclass for a hub ID, or null if the hub
        /// is not supported.
        /// </summary>
        public static Type? Find(uint hubId) => supported.TryGetValue(hubId, out var hub) ? hub.Type : null;

        public static bool IsSupported(uint hubId) => supported.ContainsKey(hubId);

        /// <summary>
        /// The hub's name, or its ID if this updater does not support it.
        /// </summary>
        public static string Name(uint hubId) => supported.TryGetValue(hubId, out var hub) ? hub.Name : $"Hub ID {hubId}";

        /// <summary>
        /// Formats a hardware revision or firmware version, which hold the
        /// major version in the high byte and the minor version in the low
        /// byte: 0x0300 is 3.0.
        /// </summary>
        public static string FormatVersion(ushort version) => $"{version >> 8}.{version & 0xFF}";
    }
}
