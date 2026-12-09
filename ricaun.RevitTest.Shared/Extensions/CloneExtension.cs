using ricaun.NamedPipeWrapper.Json;

namespace ricaun.RevitTest.Shared.Extensions;

internal static class CloneExtension
{
    public static T CloneJson<T>(this T source)
    {
        if (source == null)
        {
            return default(T);
        }
        var serialized = source.JsonSerialize();
        return serialized.JsonDeserialize<T>();
    }
}
