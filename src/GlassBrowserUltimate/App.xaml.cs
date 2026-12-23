using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace GlassBrowserUltimate;

public partial class App : Application
{
    private bool _shown;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnError;
        base.OnStartup(e);
    }

    // Pojedynczy błąd w interfejsie nie zamyka całej przeglądarki (i kart).
    private void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Błąd przed pokazaniem okna: niech program się zamknie, zamiast wisieć w tle.
        if (MainWindow is not { IsLoaded: true }) return;
        e.Handled = true;
        var log = Path.Combine(Path.GetTempPath(), "GlassBrowserUltimate-errors.log");
        try { File.AppendAllText(log, $"{DateTime.Now:s} {e.Exception}\n\n"); } catch { }
        if (_shown) return;
        _shown = true;
        MessageBox.Show("Wystąpił błąd, ale przeglądarka działa dalej.\nSzczegóły: " + log,
            "Glass Browser Ultimate");
    }
}
