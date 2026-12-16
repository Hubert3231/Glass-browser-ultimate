using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace GlassBrowserUltimate;

public partial class MainWindow
{
    private async Task StoreLoadAsync(CoreWebView2 cw)
    {
        try
        {
            var idx = await StoreManager.FetchIndexAsync();
            Post(cw, new { t = "store-index", index = idx, installed = StoreManager.State(S) });
        }
        catch (Exception ex)
        {
            Post(cw, new { t = "store-error", msg = "Nie udało się połączyć ze sklepem: " + ex.Message });
        }
    }

    private async Task StoreInstallAsync(CoreWebView2 cw, string id)
    {
        try
        {
            var found = StoreManager.Find(id);
            if (found is not { } ext) { Post(cw, new { t = "store-done", id, ok = false, msg = "Nie znaleziono rozszerzenia.", installed = StoreManager.State(S) }); return; }
            var name = ext.GetProperty("name").GetString() ?? id;
            if (ext.GetProperty("type").GetString() == "userscript")
            {
                var hosts = string.Join(", ", StoreManager.Permissions(ext).Select(h => h == "*" ? "wszystkich stronach" : h));
                var ans = MessageBox.Show(this,
                    "„" + name + "” doda skrypt i style działające na: " + hosts + ".\n\nSkrypty stron mogą czytać i zmieniać to, co widzisz na tych stronach. Instaluj tylko rozszerzenia, którym ufasz.\n\nZainstalować?",
                    "Zgoda na skrypt", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                if (ans != MessageBoxResult.Yes) { Post(cw, new { t = "store-done", id, ok = false, msg = "Anulowano.", installed = StoreManager.State(S) }); return; }
            }
            var (ok, msg) = await StoreManager.InstallAsync(S, id);
            if (ok) { SaveSettings(); ApplyEverywhere(); }
            Post(cw, new { t = "store-done", id, ok, msg, installed = StoreManager.State(S) });
        }
        catch (Exception ex)
        {
            Post(cw, new { t = "store-done", id, ok = false, msg = ex.Message, installed = StoreManager.State(S) });
        }
    }

    private bool HandleStoreMessage(CoreWebView2 cw, string type, System.Text.Json.JsonElement r)
    {
        switch (type)
        {
            case "store-load": _ = StoreLoadAsync(cw); return true;
            case "store-install": _ = StoreInstallAsync(cw, Str(r, "id")); return true;
            case "store-remove":
                StoreManager.Remove(S, Str(r, "id"));
                SaveSettings(); ApplyEverywhere();
                Post(cw, new { t = "store-state", installed = StoreManager.State(S) });
                return true;
            case "store-toggle":
            {
                var it = S.StoreInstalled.FirstOrDefault(x => x.Id == Str(r, "id"));
                if (it != null) { it.Enabled = r.GetProperty("enabled").GetBoolean(); SaveSettings(); }
                Post(cw, new { t = "store-state", installed = StoreManager.State(S) });
                return true;
            }
            case "store-links":
            {
                var n = StoreManager.ApplyLinks(S, Str(r, "id"));
                if (n > 0) SaveSettings();
                Post(cw, new { t = "toast", text = n > 0 ? "Dodano " + n + " stron do ulubionych." : "Te strony już są w ulubionych." });
                Post(cw, new { t = "store-state", installed = StoreManager.State(S) });
                return true;
            }
            case "store-apply":
            {
                var before = S.UiStyle;
                var ok = StoreManager.ApplyPreset(S, Str(r, "id"), r.GetProperty("index").GetInt32());
                if (ok && S.UiStyle != before) ApplyStylePreset();
                if (ok) { SaveSettings(); ApplyEverywhere(); }
                Post(cw, new { t = "toast", text = ok ? "Układ zastosowany." : "Nie udało się zastosować układu." });
                return true;
            }
            case "store-theme":
            {
                var ok = StoreManager.UseTheme(S, Str(r, "id"));
                if (ok) { SaveSettings(); ApplyEverywhere(); }
                Post(cw, new { t = "toast", text = ok ? "Motyw zastosowany." : "Nie znaleziono motywu." });
                Post(cw, new { t = "store-state", installed = StoreManager.State(S) });
                return true;
            }
            case "store-wall":
            {
                bool ok;
                try { ok = StoreManager.UseWallpaper(S, Str(r, "id"), Str(r, "f")); } catch { ok = false; }
                if (ok) { SaveSettings(); ApplyEverywhere(); Post(cw, new { t = "wall", file = S.WallpaperFile, ver = S.WallpaperVer, wallpaper = S.Wallpaper }); }
                Post(cw, new { t = "toast", text = ok ? "Tapeta ustawiona." : "Nie udało się ustawić tapety." });
                Post(cw, new { t = "store-state", installed = StoreManager.State(S) });
                return true;
            }
        }
        return false;
    }
}
