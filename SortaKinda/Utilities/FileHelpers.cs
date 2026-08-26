using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using SortaKinda.Core;

namespace SortaKinda.Utilities;

public static class FileHelpers
{
    private const int MaximumIdleSaveQueues = 64;
    private static readonly ConcurrentDictionary<string, LatestWorkQueue> SaveQueues = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, byte> FailedLoads = new(StringComparer.OrdinalIgnoreCase);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        IncludeFields = true,
    };

    public static T LoadFile<T>(string filePath, T? defaultObject = null) where T : class, new()
    {
        return TryLoadFile<T>(filePath, out var value) ? value : defaultObject ?? new T();
    }

    public static bool TryLoadFile<T>(string filePath, out T value) where T : class, new()
    {
        value = new T();
        if (!File.Exists(filePath)) return false;
        try
        {
            var text = IReliableFileStorage.Get().ReadAllTextAsync(filePath).GetAwaiter().GetResult();
            var loaded = JsonSerializer.Deserialize<T>(text, SerializerOptions);
            if (loaded is null) throw new JsonException("Configuration contained JSON null.");
            value = loaded;
            FailedLoads.TryRemove(filePath, out _);
            return true;
        }
        catch (Exception exception)
        {
            FailedLoads[filePath] = 0;
            IPluginLog.Get().Error(exception, $"Unable to load {filePath}; the original file was left untouched.");
            return false;
        }
    }

    public static void SaveFile<T>(T? value, string filePath)
    {
        if (value is null)
        {
            IPluginLog.Get().Error($"Refusing to save a null configuration to {filePath}.");
            return;
        }
        if (File.Exists(filePath) && FailedLoads.ContainsKey(filePath))
        {
            IPluginLog.Get().Error($"Refusing to overwrite {filePath} because it failed to load. Restart after repairing or moving the file.");
            return;
        }

        try
        {
            var contents = JsonSerializer.Serialize(value, value.GetType(), SerializerOptions);
            Enqueue(filePath, () => AtomicWriteText(filePath, contents));
        }
        catch (Exception exception)
        {
            IPluginLog.Get().Error(exception, $"Unable to serialize {filePath}.");
        }
    }

    public static byte[] LoadBinaryFile(int length, string filePath)
    {
        if (!File.Exists(filePath)) return new byte[length];
        try
        {
            var bytes = IReliableFileStorage.Get().ReadAllBytesAsync(filePath).GetAwaiter().GetResult();
            return bytes.Length == length ? bytes : new byte[length];
        }
        catch (Exception exception)
        {
            IPluginLog.Get().Error(exception, $"Unable to load {filePath}; the original file was left untouched.");
            return new byte[length];
        }
    }

    public static void SaveBinaryFile(byte[] data, string filePath)
        => Enqueue(filePath, () => AtomicWriteBytes(filePath, data));

    public static async Task FlushAsync(TimeSpan timeout)
    {
        var tasks = SaveQueues.Values.Select(queue => queue.WhenIdle).ToArray();
        if (tasks.Length == 0) return;
        using var cancellation = new CancellationTokenSource(timeout);
        await Task.WhenAll(tasks).WaitAsync(cancellation.Token).ConfigureAwait(false);
        TrimIdleQueues();
    }

    private static void Enqueue(string filePath, Func<Task> operation)
    {
        TrimIdleQueues();
        var queue = SaveQueues.GetOrAdd(filePath, path => new LatestWorkQueue(exception =>
            IPluginLog.Get().Error(exception, $"Unable to save {path}; the previous file was preserved.")));
        queue.Enqueue(operation);
    }

    private static void TrimIdleQueues()
    {
        if (SaveQueues.Count <= MaximumIdleSaveQueues) return;
        foreach (var pair in SaveQueues)
        {
            if (SaveQueues.Count <= MaximumIdleSaveQueues) break;
            if (pair.Value.IsIdle) SaveQueues.TryRemove(new KeyValuePair<string, LatestWorkQueue>(pair.Key, pair.Value));
        }
    }

    private static async Task AtomicWriteText(string filePath, string contents)
    {
        EnsureParentDirectory(filePath);
        var temporaryPath = filePath + ".tmp";
        await IReliableFileStorage.Get().WriteAllTextAsync(temporaryPath, contents).ConfigureAwait(false);
        ReplaceFile(temporaryPath, filePath);
    }

    private static async Task AtomicWriteBytes(string filePath, byte[] contents)
    {
        EnsureParentDirectory(filePath);
        var temporaryPath = filePath + ".tmp";
        await IReliableFileStorage.Get().WriteAllBytesAsync(temporaryPath, contents).ConfigureAwait(false);
        ReplaceFile(temporaryPath, filePath);
    }

    private static void ReplaceFile(string temporaryPath, string filePath)
    {
        if (File.Exists(filePath))
        {
            File.Replace(temporaryPath, filePath, filePath + ".previous", true);
        }
        else
        {
            File.Move(temporaryPath, filePath);
        }
    }

    private static void EnsureParentDirectory(string filePath)
        => Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? throw new InvalidOperationException("Configuration path has no parent directory."));

    public static FileInfo GetFileInfo(params string[] path)
    {
        var directory = SortaKinda.PluginInterface.ConfigDirectory;
        for (var index = 0; index < path.Length - 1; index++)
        {
            directory = new DirectoryInfo(Path.Combine(directory.FullName, path[index]));
        }
        return new FileInfo(Path.Combine(directory.FullName, path[^1]));
    }

    public static string GetCharacterPath()
    {
        if (!IClientState.Get().IsLoggedIn) throw new InvalidOperationException("Character is not logged in.");
        return IPlayerState.Get().ContentId.ToString("X");
    }
}
