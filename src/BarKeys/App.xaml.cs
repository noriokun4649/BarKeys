using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace BarKeys;

/// <summary>アプリの起動と終了</summary>
public partial class App : Application
{
    private readonly CommandLineOptions _options;
    private readonly SingleInstance _instance;
    private AppController? _controller;

    public App(CommandLineOptions options, SingleInstance instance)
    {
        _options = options;
        _instance = instance;
        InitializeComponent();
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var dispatcher = DispatcherQueue.GetForCurrentThread();
        _instance.Listen(
            show: () => dispatcher.TryEnqueue(() => _controller?.OpenSettings()),
            exit: () => dispatcher.TryEnqueue(Shutdown));

        _controller = new AppController(_options, Shutdown);
        bool startsInTray = _options.StartsInTray || _controller.Config.Settings.StartsInTray;
        if (_controller.IsFirstRun || !startsInTray || _options.PreviousProcessId is not null)
        {
            _controller.OpenSettings();
        }
    }

    private void Shutdown()
    {
        _controller?.Dispose();
        _controller = null;
        Exit();
    }
}
