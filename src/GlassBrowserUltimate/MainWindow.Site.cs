using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public class WsTab { public string Url { get; set; } = ""; public string Profile { get; set; } = "main"; }
public class Workspaces
{
    public string Current { get; set; } = "Dom";
    public bool Hidden { get; set; }
    public Dictionary<string, string> Colors { get; set; } = new();
    public List<string> Names { get; set; } = new() { "Dom", "Praca", "Nauka" };
    public Dictionary<string, List<WsTab>> Saved { get; set; } = new();
}

// Panel pod kłódką i przestrzenie robocze.
partial class MainWindow
{
    private static readonly string WsFile = Path.Combine(AppData.Dir, "workspaces.json");
    private bool _switching;

    private static Workspaces LoadWorkspaces()
    {
        try { return JsonSerializer.Deserialize<Workspaces>(File.ReadAllText(WsFile)) ?? new(); }
        catch { return new(); }
    }

    private void WsBtn_Loaded(object sender, RoutedEventArgs e)
    {
        var data = LoadWorkspaces();
        WsBtn.Visibility = data.Hidden ? Visibility.Collapsed : Visibility.Visible;
        ApplyWorkspaceLook(data);
    }

    private void ApplyWorkspaceLook(Workspaces data)
    {
        WsBtn.Content = data.Current;
        if (data.Colors.TryGetValue(data.Current, out var hex))
            WsBtn.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(hex)!;
        else WsBtn.ClearValue(Control.BackgroundProperty);
    }

    private void PickWorkspaceColor()
    {
        var m = NewMenu(WsBtn);
        foreach (var (name, hex) in new[] { ("Niebieski", "#554C8DFF"), ("Zielony", "#5540C070"), ("Fioletowy", "#559B6CFF"), ("Pomarańczowy", "#55FF9540"), ("Różowy", "#55FF5C9D"), ("Bez koloru", "") })
            AddItem(m, name, () =>
            {
                var data = LoadWorkspaces();
                if (hex.Length == 0) data.Colors.Remove(data.Current); else data.Colors[data.Current] = hex;
                File.WriteAllText(WsFile, JsonSerializer.Serialize(data));
                ApplyWorkspaceLook(data);
            });
        m.IsOpen = true;
    }

    private void ToggleWorkspaces()
    {
        var data = LoadWorkspaces();
        data.Hidden = !data.Hidden;
        File.WriteAllText(WsFile, JsonSerializer.Serialize(data));
        WsBtn.Visibility = data.Hidden ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SiteBtn_Click(object sender, RoutedEventArgs e)
    {
        var tab = _current;
        if (tab?.View.CoreWebView2 is not { } cw || !Uri.TryCreate(cw.Source, UriKind.Absolute, out var u)) return;
        if (u.Host.Length == 0 || u.Host == "gb.internal") return;
        var m = NewMenu(SiteBtn);
        AddItem(m, u.Host, () => { }, false);
        AddItem(m, u.Scheme == "https" ? "Połączenie szyfrowane (HTTPS)" : "Uwaga: połączenie nieszyfrowane", () => { }, false);
        AddSep(m);
        var zoom = tab.View.ZoomFactor;
        AddItem(m, $"Powiększ (teraz {zoom * 100:0}%)", () => tab.View.ZoomFactor = Math.Min(3, zoom + 0.1));
        AddItem(m, "Pomniejsz", () => tab.View.ZoomFactor = Math.Max(0.3, zoom - 0.1));
        AddItem(m, "Zoom 100%", () => tab.View.ZoomFactor = 1);
        AddSep(m);
        var noJs = "noscript:" + u.Host;
        AddItem(m, Marks.ContainsKey(noJs) ? "Włącz skrypty na tej stronie" : "Wyłącz skrypty na tej stronie", () =>
        {
            if (!Marks.Remove(noJs)) Marks[noJs] = new();
            SaveMarks();
            cw.Reload();
        });
        var dark = "dark:" + u.Host;
        AddItem(m, Marks.ContainsKey(dark) ? "Wyłącz przyciemnienie tej strony" : "Przyciemnij tę stronę", () =>
        {
            if (!Marks.Remove(dark)) Marks[dark] = new();
            SaveMarks();
            cw.Reload();
        });
        var host = SiteKey(tab.TopHost);
        var adsOff = IsSiteDisabled(host);
        AddItem(m, adsOff ? "Włącz blokowanie reklam" : "Wyłącz blokowanie reklam", () =>
        {
            if (adsOff) S.DisabledSites.RemoveAll(d => d == host || host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));
            else S.DisabledSites.Add(host);
            SaveSettings();
            ReinstallScripts();
            cw.Reload();
            UpdateShield();
        });
        foreach (var (key, value) in S.Permissions.Where(p => p.Key.StartsWith(host + "|")).ToList())
        {
            var kind = key[(host.Length + 1)..];
            var label = Enum.TryParse<CoreWebView2PermissionKind>(kind, out var k) ? PermLabel(k) ?? kind : kind;
            AddItem(m, $"Cofnij decyzję: {label} ({(value == "allow" ? "zezwolono" : "zablokowano")})", () => { S.Permissions.Remove(key); SaveSettings(); cw.Reload(); });
        }
        m.IsOpen = true;
    }

    private void WsBtn_Click(object sender, RoutedEventArgs e)
    {
        var data = LoadWorkspaces();
        var m = NewMenu(WsBtn);
        foreach (var name in data.Names)
            AddItem(m, name == data.Current ? name + "  ✓" : name, () => _ = SwitchWorkspaceAsync(name), name != data.Current);
        AddSep(m);
        AddItem(m, "Zmień nazwę bieżącej…", () => NameWorkspace(false));
        AddItem(m, "Nowa przestrzeń…", () => NameWorkspace(true));
        AddItem(m, "Kolor tej przestrzeni…", PickWorkspaceColor);
        AddItem(m, "Usuń przycisk z paska", ToggleWorkspaces);
        m.IsOpen = true;
    }

    private void NameWorkspace(bool create)
    {
        var data = LoadWorkspaces();
        var name = Ask("Nazwa przestrzeni", create ? "" : data.Current);
        if (string.IsNullOrWhiteSpace(name) || data.Names.Contains(name)) return;
        if (create) data.Names.Add(name);
        else
        {
            var i = data.Names.IndexOf(data.Current);
            if (i < 0) return;
            data.Names[i] = name;
            if (data.Saved.Remove(data.Current, out var tabs)) data.Saved[name] = tabs;
            if (data.Colors.Remove(data.Current, out var color)) data.Colors[name] = color;
            data.Current = name;
        }
        File.WriteAllText(WsFile, JsonSerializer.Serialize(data));
        ApplyWorkspaceLook(data);
        if (create) _ = SwitchWorkspaceAsync(name);
    }

    private async Task SwitchWorkspaceAsync(string name)
    {
        if (_switching) return;
        _switching = true;
        try
        {
            var data = LoadWorkspaces();
            var old = _tabs.Where(t => !t.Private && !t.Pinned).ToList();
            var urls = old.Select(t => new WsTab { Url = t.View.CoreWebView2?.Source ?? "", Profile = t.ProfileId })
                .Where(t => t.Url.Length > 0 && !t.Url.StartsWith("https://gb.internal/newtab", StringComparison.OrdinalIgnoreCase))
                .ToList();
            // Najpierw zapis, żeby nic nie przepadło przy błędzie. Pusty zestaw nie nadpisuje zapisanego.
            if (urls.Count > 0) data.Saved[data.Current] = urls;
            data.Current = name;
            File.WriteAllText(WsFile, JsonSerializer.Serialize(data));

            // Nowe karty otwieramy przed zamknięciem starych, żeby okno nie zostało bez kart.
            if (data.Saved.TryGetValue(name, out var next) && next.Count > 0)
                foreach (var t in next) await AddTabAsync(t.Url, false, t.Profile);
            else await AddTabAsync(null);
            foreach (var t in old) CloseTab(t);
            ApplyWorkspaceLook(data);
        }
        catch (Exception ex) { MessageBox.Show("Nie udało się przełączyć przestrzeni: " + ex.Message); }
        finally { _switching = false; }
    }
}
