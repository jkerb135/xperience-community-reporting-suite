namespace XperienceCommunity.Reporting.Loading;

/// <summary>Adds reading a value only once.</summary>
internal static class DictionaryExtensions
{
    /// <summary>Gives a value read before, or reads it and keeps it. A read that fails is tried again the next time.</summary>
    /// <typeparam name="TKey">What identifies a value.</typeparam>
    /// <typeparam name="TValue">What is read.</typeparam>
    /// <param name="known">The values read before; gets the new one.</param>
    /// <param name="key">The value's key.</param>
    /// <param name="read">Reads the value.</param>
    /// <returns>The value.</returns>
    public static async Task<TValue> GetOrRead<TKey, TValue>(this IDictionary<TKey, TValue> known, TKey key, Func<Task<TValue>> read)
        where TKey : notnull =>
        known.TryGetValue(key, out var value) ? value : known[key] = await read();
}
