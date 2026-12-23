using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Core.Commons.Extensions;

public static class DictionaryExtensions
{
    public static IReadOnlyDictionary<TKey, TValue> Empty<TKey, TValue>()
    {
        return ReadOnlyDictionary<TKey, TValue>.Empty;
    }

    /*
    Returns an empty dictionary if the dictionary is null.
     */
    public static IDictionary<TKey, TValue> AsEmptyIfNull<TKey, TValue>(this IDictionary<TKey, TValue> dictionary)
    {
        return dictionary ?? new Dictionary<TKey, TValue>();
    }
}
