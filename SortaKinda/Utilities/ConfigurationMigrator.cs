using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using SortaKinda.Classes;
using SortaKinda.Configuration;
using SortaKinda.Extensions;

namespace SortaKinda.Utilities;

internal static class ConfigurationMigrator
{
    private static readonly JsonSerializerOptions LegacyOptions = new()
    {
        IncludeFields = true,
        PropertyNameCaseInsensitive = true,
    };
    private static bool backupCreated;
    public static bool PendingSourceChoice { get; private set; }

    public static SystemConfiguration LoadSystemConfiguration()
    {
        var v4Path = Config.GetConfigFile("System.v4.json");
        if (File.Exists(v4Path)) return FileHelpers.LoadFile<SystemConfiguration>(v4Path);

        var v3Path = Config.GetConfigFile("System.config.json");
        if (!File.Exists(v3Path)) return new SystemConfiguration();

        if (HasLegacy2Files())
        {
            PendingSourceChoice = true;
            return FileHelpers.TryLoadFile<SystemConfiguration>(v3Path, out var pendingV3)
                ? pendingV3
                : new SystemConfiguration();
        }

        EnsureBackup();
        if (!FileHelpers.TryLoadFile<SystemConfiguration>(v3Path, out var migrated)) return new SystemConfiguration();
        migrated.Version = 4;
        FileHelpers.SaveFile(migrated, v4Path);
        IPluginLog.Get().Information("Migrated SortaKinda 3.x system configuration to V4.");
        return migrated;
    }

    public static CharacterConfiguration LoadCharacterConfiguration()
    {
        var v4Path = Config.GetCharacterConfigFile("Layout.v4.json");
        if (File.Exists(v4Path)) return FileHelpers.LoadFile<CharacterConfiguration>(v4Path);

        var v3Path = Config.GetCharacterConfigFile("Character.config.json");
        if (PendingSourceChoice)
        {
            return FileHelpers.TryLoadFile<CharacterConfiguration>(v3Path, out var pendingCharacter)
                ? pendingCharacter
                : new CharacterConfiguration();
        }

        if (File.Exists(v3Path))
        {
            EnsureBackup();
            if (!FileHelpers.TryLoadFile<CharacterConfiguration>(v3Path, out var migrated)) return new CharacterConfiguration();
            FileHelpers.SaveFile(migrated, v4Path);
            IPluginLog.Get().Information("Migrated SortaKinda 3.x character layout to V4.");
            return migrated;
        }

        return TryMigrateLegacy2(v4Path) ?? new CharacterConfiguration();
    }

    public static bool ResolvePendingSource(bool useV3)
    {
        if (!PendingSourceChoice || !IClientState.Get().IsLoggedIn) return false;
        EnsureBackup();

        if (useV3)
        {
            var systemPath = Config.GetConfigFile("System.config.json");
            if (!FileHelpers.TryLoadFile<SystemConfiguration>(systemPath, out var systemConfiguration)) return false;
            var characterPath = Config.GetCharacterConfigFile("Character.config.json");
            var characterConfiguration = FileHelpers.TryLoadFile<CharacterConfiguration>(characterPath, out var loadedCharacter)
                ? loadedCharacter
                : new CharacterConfiguration();

            NormalizeSystem(systemConfiguration);
            System.SystemConfiguration = systemConfiguration;
            System.CharacterConfiguration = characterConfiguration;
            FileHelpers.SaveFile(systemConfiguration, Config.GetConfigFile("System.v4.json"));
            FileHelpers.SaveFile(characterConfiguration, Config.GetCharacterConfigFile("Layout.v4.json"));
        }
        else
        {
            var systemConfiguration = new SystemConfiguration();
            NormalizeSystem(systemConfiguration);
            System.SystemConfiguration = systemConfiguration;
            System.CharacterConfiguration = TryMigrateLegacy2(Config.GetCharacterConfigFile("Layout.v4.json"))
                ?? new CharacterConfiguration();
            System.SystemConfiguration.Save(false);
        }

        System.CharacterConfiguration?.PurgeInvalidSlotSets();
        System.CharacterConfiguration?.Save();
        PendingSourceChoice = false;
        IPluginLog.Get().Information($"Completed V4 migration using {(useV3 ? "3.x" : "2.x")} as the base source.");
        return true;
    }

    private static CharacterConfiguration? TryMigrateLegacy2(string destinationPath)
    {
        var rulesPath = FindLegacyFile("SortingRules.config.json");
        var mainPath = FindLegacyFile("MainInventory.config.json");
        var armoryPath = FindLegacyFile("ArmoryInventory.config.json");
        if (rulesPath is null || (mainPath is null && armoryPath is null)) return null;

        try
        {
            EnsureBackup();
            var export = JsonSerializer.Deserialize<LegacyExport>(File.ReadAllText(rulesPath), LegacyOptions) ?? new LegacyExport();
            if (mainPath is not null) export.MainInventory = JsonSerializer.Deserialize<LegacyInventoryRoot>(File.ReadAllText(mainPath), LegacyOptions);
            if (armoryPath is not null) export.Armory = JsonSerializer.Deserialize<LegacyInventoryRoot>(File.ReadAllText(armoryPath), LegacyOptions);

            var migratedRules = LegacyPresetMigrator.BuildRuleSets(export);
            foreach (var rule in migratedRules)
            {
                var existingIndex = System.SystemConfiguration.RuleSets.FindIndex(existing => existing.RuleSetId == rule.RuleSetId);
                if (existingIndex >= 0) System.SystemConfiguration.RuleSets[existingIndex] = rule;
                else System.SystemConfiguration.RuleSets.Add(rule);
            }

            var knownIds = System.SystemConfiguration.RuleSets.Select(rule => rule.RuleSetId).ToHashSet();
            var layouts = LegacyPresetMigrator.BuildSlotSets(export, knownIds);
            var character = new CharacterConfiguration();
            foreach (var (inventoryType, sets) in layouts) character.Inventories[inventoryType] = new InventoryConfig { SlotSets = sets };

            System.SystemConfiguration.Save(false);
            FileHelpers.SaveFile(character, destinationPath);
            IPluginLog.Get().Information($"Migrated {migratedRules.Count} legacy SortaKinda rules and {layouts.Count} inventory layouts to V4.");
            return character;
        }
        catch (Exception exception)
        {
            IPluginLog.Get().Error(exception, "Failed to migrate legacy SortaKinda configuration; source files were left untouched.");
            return null;
        }
    }

    private static string? FindLegacyFile(string name)
    {
        var root = SortaKinda.PluginInterface.ConfigDirectory.FullName;
        var contentId = FileHelpers.GetCharacterPath();
        var candidates = Directory.EnumerateFiles(root, name, SearchOption.AllDirectories)
            .Where(path => !path.Contains("MigrationBackups", StringComparison.OrdinalIgnoreCase))
            .ToList();
        return candidates.FirstOrDefault(path => path.Contains(contentId, StringComparison.OrdinalIgnoreCase))
               ?? (candidates.Count == 1 ? candidates[0] : null);
    }

    private static bool HasLegacy2Files()
    {
        var root = SortaKinda.PluginInterface.ConfigDirectory.FullName;
        if (!Directory.Exists(root)) return false;
        return Directory.EnumerateFiles(root, "SortingRules.config.json", SearchOption.AllDirectories)
            .Any(path => !path.Contains("MigrationBackups", StringComparison.OrdinalIgnoreCase));
    }

    private static void NormalizeSystem(SystemConfiguration configuration)
    {
        configuration.Version = 4;
        if (configuration.RuleSets.All(rule => rule.RuleSetId != SlotSet.IgnoreSlotsId))
        {
            configuration.RuleSets.Add(new RuleSet
            {
                Name = "Unsorted",
                RuleSetId = SlotSet.IgnoreSlotsId,
                Color = KnownColor.White.Vector(),
            });
        }
    }

    private static void EnsureBackup()
    {
        if (backupCreated) return;
        backupCreated = true;

        var source = SortaKinda.PluginInterface.ConfigDirectory.FullName;
        if (!Directory.Exists(source)) return;
        var destination = Path.Combine(source, "MigrationBackups", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            if (file.Contains(Path.DirectorySeparatorChar + "MigrationBackups" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            var relative = Path.GetRelativePath(source, file);
            var target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
        }
    }
}
