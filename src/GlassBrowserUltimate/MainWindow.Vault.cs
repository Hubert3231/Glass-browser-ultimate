using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace GlassBrowserUltimate;

public record Login(string Origin, string User, string Password);

// Menedżer haseł: AES-256-GCM, klucz z hasła głównego (PBKDF2). Nic nie jest wypełniane bez kliknięcia.
partial class MainWindow
{
    private static readonly string VaultFile = Path.Combine(AppData.Dir, "passwords.vault");
    private byte[]? _vaultKey;
    private byte[] _vaultSalt = Array.Empty<byte>();
    private List<Login> _logins = new();
    private DispatcherTimer? _vaultTimer;

    private static byte[] DeriveKey(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600_000, HashAlgorithmName.SHA256, 32);

    private void LockVault()
    {
        if (_vaultKey != null) CryptographicOperations.ZeroMemory(_vaultKey);
        _vaultKey = null;
        _logins = new();
        _vaultTimer?.Stop();
    }

    private void SaveVault()
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(_logins);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var tag = new byte[16];
        var data = new byte[plain.Length];
        using (var aes = new AesGcm(_vaultKey!, 16)) aes.Encrypt(nonce, plain, data, tag);
        File.WriteAllBytes(VaultFile + ".tmp", _vaultSalt.Concat(nonce).Concat(tag).Concat(data).ToArray());
        File.Move(VaultFile + ".tmp", VaultFile, true);
    }

    private bool Unlock()
    {
        if (_vaultKey == null)
        {
            var exists = File.Exists(VaultFile);
            var p1 = new PasswordBox();
            var p2 = new PasswordBox();
            var fields = exists
                ? new (string, FrameworkElement)[] { ("Hasło główne", p1) }
                : new (string, FrameworkElement)[] { ("Nowe hasło główne (min. 12 znaków). Nie da się go odzyskać!", p1), ("Powtórz hasło", p2) };
            if (!VaultDialog("Menedżer haseł", fields)) return false;
            try
            {
                if (exists)
                {
                    var f = File.ReadAllBytes(VaultFile);
                    var key = DeriveKey(p1.Password, f[..16]);
                    var plain = new byte[f.Length - 44];
                    using (var aes = new AesGcm(key, 16)) aes.Decrypt(f.AsSpan(16, 12), f.AsSpan(44), f.AsSpan(28, 16), plain);
                    _logins = JsonSerializer.Deserialize<List<Login>>(plain) ?? new();
                    _vaultSalt = f[..16];
                    _vaultKey = key;
                }
                else
                {
                    if (p1.Password.Length < 12 || p1.Password != p2.Password)
                    {
                        MessageBox.Show("Hasło musi mieć min. 12 znaków i oba pola muszą być takie same.");
                        return false;
                    }
                    _vaultSalt = RandomNumberGenerator.GetBytes(16);
                    _vaultKey = DeriveKey(p1.Password, _vaultSalt);
                    _logins = new();
                    SaveVault();
                }
            }
            catch (Exception) { MessageBox.Show("Złe hasło albo uszkodzony plik haseł."); return false; }
        }
        // Blokada po 5 minutach od ostatniego użycia.
        _vaultTimer?.Stop();
        _vaultTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
        _vaultTimer.Tick += (_, _) => LockVault();
        _vaultTimer.Start();
        return true;
    }

    private bool VaultDialog(string title, (string Label, FrameworkElement Input)[] fields)
    {
        var panel = new StackPanel { Margin = new Thickness(18) };
        foreach (var (label, input) in fields)
        {
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 4) });
            input.MinHeight = 28;
            panel.Children.Add(input);
        }
        var ok = new Button { Content = "OK", IsDefault = true, Margin = new Thickness(0, 14, 0, 0), Padding = new Thickness(0, 5, 0, 5) };
        panel.Children.Add(ok);
        var win = new Window { Title = title, Width = 380, SizeToContent = SizeToContent.Height, Owner = this, Content = panel, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        win.Resources.MergedDictionaries.Add(Resources);
        win.SetResourceReference(BackgroundProperty, "WindowBrush");
        win.SetResourceReference(ForegroundProperty, "FgBrush");
        ok.Click += (_, _) => win.DialogResult = true;
        return win.ShowDialog() == true;
    }

    private string CurrentOrigin() =>
        Uri.TryCreate(_current?.View.CoreWebView2?.Source, UriKind.Absolute, out var u) && u.Scheme == "https" && u.Host != "gb.internal"
            ? u.GetLeftPart(UriPartial.Authority) : "";

    private void ShowPasswords()
    {
        if (!Unlock()) return;
        var m = NewMenu(SiteBtn);
        var origin = CurrentOrigin();
        foreach (var login in _logins.OrderByDescending(l => l.Origin == origin).ThenBy(l => l.Origin))
        {
            var item = new MenuItem { Header = new TextBlock { Text = $"{login.User} · {login.Origin}" } };
            m.Items.Add(item);
            item.Click += (_, _) =>
            {
                var actions = NewMenu(SiteBtn);
                AddItem(actions, "Wypełnij na tej stronie", () => _ = FillAsync(login), login.Origin == CurrentOrigin());
                AddItem(actions, "Kopiuj hasło (schowek czyści się po 30 s)", () => CopySecret(login.Password));
                AddItem(actions, "Usuń", () =>
                {
                    if (_vaultKey == null || MessageBox.Show("Usunąć to hasło?", "Hasła", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                    _logins.Remove(login);
                    SaveVault();
                });
                actions.IsOpen = true;
            };
        }
        AddSep(m);
        AddItem(m, "Dodaj hasło…", AddLogin);
        AddItem(m, "Zablokuj menedżer", LockVault);
        m.IsOpen = true;
    }

    private void AddLogin()
    {
        var site = new TextBox { Text = CurrentOrigin() };
        var user = new TextBox();
        var pass = new PasswordBox();
        var gen = new CheckBox { Content = "Wygeneruj mocne hasło (pole hasła zostaw puste)" };
        if (!VaultDialog("Nowe hasło", new (string, FrameworkElement)[] { ("Adres (https://…)", site), ("Login", user), ("Hasło", pass), ("", gen) })) return;
        const string chars = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@#$%*-_";
        var secret = gen.IsChecked == true && pass.Password.Length == 0
            ? new string(Enumerable.Range(0, 20).Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray())
            : pass.Password;
        if (_vaultKey == null || secret.Length == 0 || !Uri.TryCreate(site.Text.Trim(), UriKind.Absolute, out var u) || u.Scheme != "https")
        {
            MessageBox.Show("Nie zapisano: podaj adres https i hasło (albo menedżer zdążył się zablokować).");
            return;
        }
        _logins.Add(new Login(u.GetLeftPart(UriPartial.Authority), user.Text.Trim(), secret));
        SaveVault();
    }

    private async Task FillAsync(Login login)
    {
        if (_current?.View.CoreWebView2 is not { } cw || CurrentOrigin() != login.Origin) return;
        var args = JsonSerializer.Serialize(new[] { login.Origin, login.User, login.Password });
        var ok = await cw.ExecuteScriptAsync(@"((o,u,p)=>{
 if(location.origin!==o) return false;
 const seen=e=>e.offsetParent!==null&&!e.disabled;
 const all=[...document.querySelectorAll('input')].filter(seen);
 const pw=all.find(e=>e.type==='password'); if(!pw) return false;
 const set=(e,v)=>{Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(e,v);e.dispatchEvent(new Event('input',{bubbles:true}));e.dispatchEvent(new Event('change',{bubbles:true}));};
 const name=all.slice(0,all.indexOf(pw)).reverse().find(e=>['text','email','tel'].includes(e.type));
 if(name) set(name,u); set(pw,p); return true;})(..." + args + ")");
        if (ok != "true") MessageBox.Show("Nie znalazłem widocznego pola hasła na tej stronie.");
    }

    private static void CopySecret(string secret)
    {
        try
        {
            var data = new DataObject(DataFormats.UnicodeText, secret);
            data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(data, true);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                try { if (Clipboard.GetText() == secret) Clipboard.Clear(); } catch { }
            };
            timer.Start();
        }
        catch { }
    }
}
