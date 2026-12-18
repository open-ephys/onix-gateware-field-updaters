namespace OnixHubUpdater
{
    /// <summary>
    /// A link test that passed.
    /// </summary>
    /// <param name="Duration">How long the test ran.</param>
    /// <param name="Operations">How many registers it read.</param>
    public sealed record LinkTestResult(TimeSpan Duration, long Operations);

    /// <summary>
    /// A link test failed: the link lost lock, a register access failed, or a
    /// register read back the wrong value.
    /// </summary>
    internal sealed class LinkTestException(string message, Exception? inner = null) : IOException(message, inner)
    {
    }
}
