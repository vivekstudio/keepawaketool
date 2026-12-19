using System;
using System.IO;
using System.Runtime.InteropServices;
using KeepAwakeTool.App;
using KeepAwakeTool.App.Notifications;
using KeepAwakeTool.Core.Activity;
using KeepAwakeTool.Core.Config;
using KeepAwakeTool.Core.Diagnostics;
using KeepAwakeTool.Core.Platform;
using KeepAwakeTool.Core.Power;
using KeepAwakeTool.Core.Scheduling;
using KeepAwakeTool.Platform.Win;
using Microsoft.Extensions.DependencyInjection;

namespace KeepAwakeTool.App.Composition;

public static class ServiceRegistration
{
    public static IServiceProvider Build()
    {
        var services = new ServiceCollection();

        var configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeepAwakeTool", "config.json");

        services.AddSingleton(new FileLogger(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "KeepAwakeTool", "logs")));

        var store = new ConfigurationStore(configPath);
        var initial = store.Load();
        store.StartWatching();
        services.AddSingleton(store);

        AppConfig configSnapshot = initial;
        store.Changed += (_, cfg) => configSnapshot = cfg;
        services.AddSingleton<Func<AppConfig>>(_ => () => configSnapshot);

        services.AddSingleton<IClock, SystemClock>();

        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            throw new PlatformNotSupportedException("v1 supports Windows only.");

        var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName!;
        services.AddSingleton<IInputSimulator, WindowsInputSimulator>();
        services.AddSingleton<IIdleMonitor, WindowsIdleMonitor>();
        services.AddSingleton<IPowerManager, WindowsPowerManager>();
        services.AddSingleton<IAutoStartManager>(_ => new WindowsAutoStartManager(exePath));
        services.AddSingleton<ISessionInfo, WindowsSessionInfo>();
        services.AddSingleton<WindowsSystemConditions>();
        services.AddSingleton<ISystemConditions>(sp => sp.GetRequiredService<WindowsSystemConditions>());
        services.AddSingleton<IGlobalHotkeyService>(sp =>
        {
            var fl = sp.GetRequiredService<KeepAwakeTool.Core.Diagnostics.FileLogger>();
            return new WindowsGlobalHotkeyService((level, msg) => fl.Log(level, msg));
        });

        services.AddSingleton<ActivityEngine>(sp => new ActivityEngine(
            sp.GetRequiredService<IInputSimulator>(),
            sp.GetRequiredService<IIdleMonitor>(),
            sp.GetRequiredService<IPowerManager>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<Func<AppConfig>>()()));

        services.AddSingleton<Scheduler>(sp => new Scheduler(
            sp.GetRequiredService<ActivityEngine>(),
            sp.GetRequiredService<Func<AppConfig>>(),
            sp.GetRequiredService<IClock>(),
            sp.GetRequiredService<ISystemConditions>()));

        services.AddSingleton<PowerModeController>(sp => new PowerModeController(sp.GetRequiredService<IPowerManager>()));

        services.AddSingleton<EnginePump>(sp => new EnginePump(sp, sp.GetRequiredService<KeepAwakeTool.Core.Diagnostics.FileLogger>()));

        services.AddSingleton<ToastService>();

        return services.BuildServiceProvider();
    }
}
