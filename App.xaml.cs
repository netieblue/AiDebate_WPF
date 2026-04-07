using System.Windows;
using AiDebate.Helpers;
using AiDebate.Services;
using AiDebate.Services.Interfaces;
using AiDebate.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiDebate;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var settings = config.Get<AppSettings>()
            ?? throw new InvalidOperationException("appsettings.json 로드 실패");

        var services = new ServiceCollection();

        services.AddSingleton(settings);
        services.AddSingleton<IChatGptService, ChatGptService>();
        services.AddSingleton<IGeminiService,  GeminiService>();
        services.AddHttpClient<IClaudeService, ClaudeService>();
        services.AddTransient<IDebateService,  DebateService>();
        services.AddTransient<MainViewModel>();

        _services = services.BuildServiceProvider();

        var mainVm = _services.GetRequiredService<MainViewModel>();
        new MainWindow { DataContext = mainVm }.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}
