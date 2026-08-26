using System.Collections.Generic;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;

namespace SortaKinda.Classes;

internal static class TextureCache
{
    private const int MaximumEntries = 512;
    private static readonly Dictionary<uint, ISharedImmediateTexture> Icons = [];

    public static ISharedImmediateTexture GetIcon(uint iconId)
    {
        if (Icons.TryGetValue(iconId, out var texture)) return texture;

        if (Icons.Count >= MaximumEntries)
        {
            using var keys = Icons.Keys.GetEnumerator();
            if (keys.MoveNext()) Icons.Remove(keys.Current);
        }

        texture = ITextureProvider.Get().GetFromGameIcon(iconId);
        Icons[iconId] = texture;
        return texture;
    }

    public static void Clear() => Icons.Clear();
}
