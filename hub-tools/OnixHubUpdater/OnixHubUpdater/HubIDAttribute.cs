namespace OnixHubUpdater
{
    /// <summary>
    /// The hub ID, from the hub's HWID register, that an <see cref="OnixHub"/>
    /// subclass connects to, and the name to show for that hub.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    internal class HubIDAttribute(int id, string name) : Attribute
    {
        public int ID { get; } = id;

        public string Name { get; } = name;
    }
}
