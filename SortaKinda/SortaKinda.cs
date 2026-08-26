using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using KamiToolKit;
using SortaKinda.Classes;
using SortaKinda.Configuration;
using SortaKinda.FilterRules;
using SortaKinda.OrderRules;
using SortaKinda.Utilities;
using SortaKinda.Windows;

namespace SortaKinda;

public sealed class SortaKinda : IAsyncDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; set; } = null!;

    public Task LoadAsync(CancellationToken cancellationToken)
    {
        System.SystemConfiguration = SystemConfiguration.Load();
        System.SortingController = new SortingController();
        KamiToolKitLibrary.Initialize(PluginInterface, "SortaKinda");
        System.NativeInventoryButtons = new NativeInventoryButtonController();

        System.ConfigWindow = new ConfigWindow();

        System.OrderingRuleTypes =
            Assembly.GetExecutingAssembly()
                    .GetTypes()
                    .Where(type => type.IsSubclassOf(typeof(OrderingRuleBase)))
                    .Where(type => !type.IsAbstract)
                    .ToList();

        System.FilteringRuleTypes =
            Assembly.GetExecutingAssembly()
                    .GetTypes()
                    .Where(type => type.IsSubclassOf(typeof(FilteringRuleBase)))
                    .Where(type => !type.IsAbstract)
                    .ToList();

        System.WindowSystem = new WindowSystem("SortaKinda");
        System.WindowSystem.AddWindow(System.ConfigWindow);
        if (ConfigurationMigrator.PendingSourceChoice)
        {
            System.WindowSystem.AddWindow(new MigrationSourceWindow());
        }

        ICommandManager.Get().AddHandler("/sortakinda", new CommandInfo(OnCommand)
        {
            ShowInHelp = true,
            HelpMessage = "Open SortaKinda Config",
        });

        ICommandManager.Get().AddHandler("/sorta", new CommandInfo(OnCommand)
        {
            ShowInHelp = true,
            HelpMessage = "Open SortaKinda Config",
        });

        ICommandManager.Get().AddHandler("/sort", new CommandInfo(OnCommand)
        {
            ShowInHelp = true,
            HelpMessage = "Sort all configured inventories",
        });

        PluginInterface.UiBuilder.Draw += System.WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += System.ConfigWindow.Toggle;
        PluginInterface.UiBuilder.OpenMainUi += System.ConfigWindow.Toggle;

        IClientState.Get().Login += OnLogin;
        IClientState.Get().Logout += OnLogout;

        if (IClientState.Get().IsLoggedIn)
        {
            OnLogin();

            if (System.SystemConfiguration.IsDebugMode)
            {
                System.ConfigWindow.DebugOpen();
            }
        }

        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            IClientState.Get().Login -= OnLogin;
            IClientState.Get().Logout -= OnLogout;

            PluginInterface.UiBuilder.Draw -= System.WindowSystem.Draw;
            PluginInterface.UiBuilder.OpenConfigUi -= System.ConfigWindow.Toggle;
            PluginInterface.UiBuilder.OpenMainUi -= System.ConfigWindow.Toggle;

            ICommandManager.Get().RemoveHandler("/sortakinda");
            ICommandManager.Get().RemoveHandler("/sorta");
            ICommandManager.Get().RemoveHandler("/sort");

            System.WindowSystem.RemoveAllWindows();
            InventoryRenderer.ResetEditingSession();

            System.NativeInventoryButtons.Dispose();
            System.SortingController.Dispose();

            KamiToolKitLibrary.Cleanup();

            await FileHelpers.FlushAsync(TimeSpan.FromSeconds(2));
        }
        catch (Exception exception)
        {
            IPluginLog.Get().Error(exception, "Error while disposing SortaKinda.");
        }
    }

    private void OnLogin()
    {
        InventoryRenderer.ResetEditingSession();
        System.CharacterConfiguration = CharacterConfiguration.Load();

        if (System.CharacterConfiguration.PurgeInvalidSlotSets())
        {
            System.CharacterConfiguration.Save();
        }

        System.SortingController.OnLogin();
    }

    private void OnLogout(int type, int code)
    {
        InventoryRenderer.ResetEditingSession();
        System.SortingController.OnLogout();
        System.CharacterConfiguration = null;
    }

    private static void OnCommand(string command, string arguments)
    {
        if (command == "/sort")
        {
            System.SortingController.LaunchSortTask();
            return;
        }

        if (command is not ("/sortakinda" or "/sorta")) return;

        switch (arguments.Split(' '))
        {
            case [""] or []:
                System.ConfigWindow.Toggle();
                return;

            case ["debug"]:
                System.SystemConfiguration.IsDebugMode = !System.SystemConfiguration.IsDebugMode;
                IChatGui.Get().Print($"Debug mode is now {(System.SystemConfiguration.IsDebugMode ? "Enabled" : "Disabled")}", "VanillaPlus");
                IPluginLog.Get().Info($"Debug mode is now {(System.SystemConfiguration.IsDebugMode ? "Enabled" : "Disabled")}");
                System.SystemConfiguration.Save(false);

                if (!System.ConfigWindow.IsOpen)
                {
                    System.ConfigWindow.IsOpen = true;
                }
                break;

            case ["sort"]:
                System.SortingController.LaunchSortTask();
                return;
        }
    }
}
