using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace GlassBrowserUltimate;

internal enum Verdict { Allow, Ad, Tracker }

/// <summary>Bloker reklam i trackerów: listy domen (wbudowane + EasyList, EasyPrivacy, uBlock, Peter Lowe, polskie), reguły własne, filtr kosmetyczny.</summary>
internal sealed class Blocker
{
    public static readonly (string Id, string Name, string Url, bool Tracker)[] Lists =
    {
        ("easylist", "EasyList (reklamy)", "https://easylist.to/easylist/easylist.txt", false),
        ("easyprivacy", "EasyPrivacy (trackery)", "https://easylist.to/easylist/easyprivacy.txt", true),
        ("ublock", "uBlock filters", "https://ublockorigin.github.io/uAssets/filters/filters.txt", false),
        ("peter", "Peter Lowe (serwery reklam)", "https://pgl.yoyo.org/adservers/serverlist.php?hostformat=hosts&showintro=0&mimetype=plaintext", false),
        ("polish", "Polskie reklamy (MajkiIT)", "https://raw.githubusercontent.com/MajkiIT/polish-ads-filter/master/polish-adblock-filters/adblock.txt", false),
    };

    private const string BuiltinAds = """
        doubleclick.net googlesyndication.com googleadservices.com adservice.google.com pagead2.googlesyndication.com tpc.googlesyndication.com
        adnxs.com adsrvr.org adform.net advertising.com criteo.com criteo.net taboola.com outbrain.com rubiconproject.com pubmatic.com openx.net
        casalemedia.com indexww.com smartadserver.com amazon-adsystem.com media.net moatads.com adcolony.com applovin.com mopub.com
        unityads.unity3d.com ads.yahoo.com yieldmo.com sharethrough.com 33across.com teads.tv adroll.com bidswitch.net contextweb.com lijit.com
        sovrn.com gumgum.com triplelift.com spotxchange.com springserve.com tremorhub.com innovid.com serving-sys.com flashtalking.com
        mathtag.com rlcdn.com yieldlab.net adtech.de adition.com onetag-sys.com adocean.pl adocean-global.com adkontekst.pl rtbhouse.com
        smaato.net yieldbird.com adview.pl adscale.de admeld.com admixer.net adblade.com revcontent.com mgid.com zemanta.com
        propellerads.com popads.net popcash.net exoclick.com juicyads.com trafficjunky.com trafficfactory.biz adsterra.com hilltopads.net
        richpush.co clickadu.com bidvertiser.com infolinks.com intellitxt.com kontera.com yllix.com adskeeper.com adf.ly shorte.st
        ad.gt adsafeprotected.com doubleverify.com integralads.com 2mdn.net adgrx.com adsymptotic.com connextra.com bannerflow.net
        amazon-adsystem.com a-ads.com ad-delivery.net ads.pubmatic.com ib.adnxs.com cdn.adsafeprotected.com pixel.adsafeprotected.com
        """;

    private const string BuiltinTrackers = """
        google-analytics.com analytics.google.com googletagmanager.com googletagservices.com stats.g.doubleclick.net hotjar.com hotjar.io
        fullstory.com mouseflow.com crazyegg.com luckyorange.com clarity.ms scorecardresearch.com quantserve.com quantcount.com chartbeat.com
        chartbeat.net nr-data.net mixpanel.com amplitude.com heapanalytics.com appsflyer.com kochava.com optimizely.com omtrdc.net demdex.net
        everesttech.net 2o7.net bluekai.com krxd.net exelator.com agkn.com tapad.com bat.bing.com bat.r.msn.com analytics.yahoo.com
        ads.linkedin.com px.ads.linkedin.com snap.licdn.com analytics.tiktok.com ads-twitter.com analytics.twitter.com static.ads-twitter.com
        ct.pinterest.com log.pinterest.com tr.snapchat.com mc.yandex.ru an.yandex.ru counter.yadro.ru top-fwz1.mail.ru gemius.pl gemius.com
        hit.gemius.pl nsaudience.pl segment.io sentry-cdn.com bugsnag.com loggly.com newrelic.com browser-intake-datadoghq.com
        adobedtm.com tiqcdn.com ensighten.com tealiumiq.com piwik.pro statcounter.com histats.com mc.webvisor.com yandex.ru/metrika
        taboolasyndication.com addthis.com sharethis.com disqusads.com pippio.com id5-sync.com liadm.com permutive.com adsco.re
        """;

    private static readonly string[] AdPatterns =
    {
        "/pagead/", "/adserver/", "/adframe", "/doubleclick/", "/googleads", "/prebid", "/adsbygoogle", "/ad-banner", "/advert/", "/adview?", "/ads/js/",
    };

    private static readonly string[] TrackerPatterns =
    {
        "google-analytics.com/", "/gtag/js", "/analytics.js", "facebook.com/tr?", "facebook.com/tr/", "/fbevents.js", "/piwik.js", "/matomo.js",
        "/pixel.gif?", "/track.gif", "/beacon.js", "/collect?v=1",
    };

    private static readonly string[] BypassDomains =
    {
        "spotify.com", "scdn.co", "spotifycdn.com", "gb.internal", "messenger.com", "whatsapp.com", "whatsapp.net", "discord.com",
        "discordapp.com", "teams.microsoft.com", "teams.live.com", "zoom.us", "slack.com", "telegram.org", "skype.com", "webex.com",
    };

    private static readonly HashSet<string> AllowedOpts = new()
        { "third-party", "3p", "script", "image", "stylesheet", "xmlhttprequest", "xhr", "subdocument", "media", "font", "ping", "websocket", "other", "important" };

    private HashSet<string> _ads = new(), _trk = new(), _custom = new();
    private Dictionary<string, List<string>> _adPaths = new(), _trkPaths = new();
    public string Summary { get; private set; } = "";

    public Blocker()
    {
        var ads = new HashSet<string>(); var trk = new HashSet<string>();
        foreach (var d in BuiltinAds.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) ads.Add(d);
        foreach (var d in BuiltinTrackers.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) trk.Add(d);
        _ads = ads; _trk = trk;
    }

    public static string ListsDir
    {
        get { var d = Path.Combine(AppData.Dir, "lists"); Directory.CreateDirectory(d); return d; }
    }

    /// <summary>Wczytuje pobrane listy z dysku (w tle), dokładając je do wbudowanych.</summary>
    public Task LoadAsync(string customRules) => Task.Run(() =>
    {
        var ads = new HashSet<string>(); var trk = new HashSet<string>();
        var ap = new Dictionary<string, List<string>>(); var tp = new Dictionary<string, List<string>>();
        foreach (var d in BuiltinAds.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) ads.Add(d);
        foreach (var d in BuiltinTrackers.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) trk.Add(d);
        var loaded = 0;
        foreach (var l in Lists)
        {
            var p = Path.Combine(ListsDir, l.Id + ".txt");
            if (!File.Exists(p)) continue;
            try { Parse(File.ReadAllText(p), l.Tracker ? trk : ads, l.Tracker ? tp : ap); loaded++; } catch { }
        }
        _adPaths = ap; _trkPaths = tp; _ads = ads; _trk = trk;
        SetCustom(customRules);
        Summary = $"Domen reklam: {ads.Count:N0}, trackerów: {trk.Count:N0}, list pobranych: {loaded}/{Lists.Length}";
    });

    public void SetCustom(string rules)
    {
        var set = new HashSet<string>(); var paths = new Dictionary<string, List<string>>();
        foreach (var line in (rules ?? "").Split('\n'))
        {
            var t = line.Trim();
            if (t.Length == 0 || t.StartsWith('!') || t.StartsWith('#')) continue;
            if (!t.StartsWith("||")) t = "||" + t.TrimStart('*', '.');
            ParseLine(t, set, paths);
        }
        _custom = set;
    }

    public async Task UpdateAsync(Action<string> progress)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GlassBrowserUltimate/1.0");
        foreach (var l in Lists)
        {
            progress("Pobieranie: " + l.Name + "…");
            try
            {
                var text = await http.GetStringAsync(l.Url);
                if (text.Length > 1000) File.WriteAllText(Path.Combine(ListsDir, l.Id + ".txt"), text, Encoding.UTF8);
            }
            catch (Exception ex) { progress("Błąd (" + l.Name + "): " + ex.Message); }
        }
    }

    private static void Parse(string text, HashSet<string> set, Dictionary<string, List<string>> paths)
    {
        foreach (var raw in text.Split('\n')) ParseLine(raw.Trim(), set, paths);
    }

    private static bool ValidHost(string h)
    {
        if (h.Length < 4 || h.IndexOf('.') < 0) return false;
        foreach (var c in h) if (!(char.IsAsciiLetterOrDigit(c) || c == '.' || c == '-')) return false;
        return true;
    }

    private static void ParseLine(string line, HashSet<string> set, Dictionary<string, List<string>> paths)
    {
        if (line.Length < 4 || line[0] == '!' || line[0] == '[' || line.StartsWith("@@") || line.Contains("##") || line.Contains("#@#") || line.Contains("#?#") || line.Contains("#$#"))
            return;

        if (line.StartsWith("0.0.0.0 ") || line.StartsWith("127.0.0.1 "))
        {
            var h = line[(line.IndexOf(' ') + 1)..].Trim().ToLowerInvariant();
            var hash = h.IndexOf('#'); if (hash >= 0) h = h[..hash].Trim();
            if (ValidHost(h)) set.Add(h);
            return;
        }

        if (!line.StartsWith("||")) return;
        var body = line[2..];
        var dollar = body.IndexOf('$');
        if (dollar >= 0)
        {
            var opts = body[(dollar + 1)..].Split(',');
            foreach (var o in opts) if (!AllowedOpts.Contains(o.Trim())) return;
            body = body[..dollar];
        }
        body = body.TrimEnd('^', '|');
        if (body.Contains('*') || body.Contains('^') || body.Contains('?')) return;
        var slash = body.IndexOf('/');
        var host = (slash >= 0 ? body[..slash] : body).ToLowerInvariant();
        if (!ValidHost(host)) return;
        if (slash < 0 || slash == body.Length - 1) { set.Add(host); return; }
        var path = body[slash..];
        if (path.Length < 4) return;
        if (!paths.TryGetValue(host, out var list)) paths[host] = list = new List<string>();
        if (list.Count < 50) list.Add(path);
    }

    public static string Registrable(string host)
    {
        var parts = host.Split('.');
        if (parts.Length <= 2) return host;
        var sld = parts[^2];
        if (parts[^1].Length == 2 && (sld is "co" or "com" or "org" or "net" or "gov" or "edu" or "ac") && parts.Length >= 3)
            return string.Join('.', parts[^3..]);
        return string.Join('.', parts[^2..]);
    }

    public static bool IsBypass(string host)
    {
        var r = Registrable(host.ToLowerInvariant());
        return BypassDomains.Contains(r);
    }

    public Verdict Check(Uri uri, string? topHost, Settings s)
    {
        if (!s.BlockAds && !s.BlockTrackers) return Verdict.Allow;
        var host = uri.Host.ToLowerInvariant();
        if (host.Length == 0 || IsBypass(host)) return Verdict.Allow;

        for (var h = host; ;)
        {
            if (_custom.Contains(h)) return Verdict.Ad;
            if (s.BlockAds)
            {
                if (_ads.Contains(h)) return Verdict.Ad;
                if (_adPaths.TryGetValue(h, out var ap) && MatchPath(uri.PathAndQuery, ap)) return Verdict.Ad;
            }
            if (s.BlockTrackers)
            {
                if (_trk.Contains(h)) return Verdict.Tracker;
                if (_trkPaths.TryGetValue(h, out var tp) && MatchPath(uri.PathAndQuery, tp)) return Verdict.Tracker;
            }
            var i = h.IndexOf('.');
            if (i < 0 || h.IndexOf('.', i + 1) < 0) break;
            h = h[(i + 1)..];
        }

        // wzorce ogólne – tylko dla żądań do innych domen niż odwiedzana strona
        if (topHost != null && Registrable(host) != Registrable(topHost.ToLowerInvariant()))
        {
            var url = uri.AbsoluteUri.ToLowerInvariant();
            if (s.BlockAds) foreach (var p in AdPatterns) if (url.Contains(p)) return Verdict.Ad;
            if (s.BlockTrackers) foreach (var p in TrackerPatterns) if (url.Contains(p)) return Verdict.Tracker;
        }
        return Verdict.Allow;
    }

    private static bool MatchPath(string pathAndQuery, List<string> prefixes)
    {
        foreach (var p in prefixes) if (pathAndQuery.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    // ---------- usuwanie parametrów śledzących ----------

    private static readonly HashSet<string> TrackParams = new(StringComparer.OrdinalIgnoreCase)
    {
        "utm_source", "utm_medium", "utm_campaign", "utm_term", "utm_content", "utm_id", "fbclid", "gclid", "gclsrc", "dclid", "msclkid",
        "mc_eid", "mc_cid", "igshid", "yclid", "_ga", "_gl", "twclid", "ttclid", "wbraid", "gbraid", "vero_id",
    };

    public static string? CleanUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || string.IsNullOrEmpty(u.Query) || u.Host == "gb.internal") return null;
        var parts = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
        var keep = parts.Where(p => !TrackParams.Contains(Uri.UnescapeDataString(p.Split('=')[0]))).ToArray();
        if (keep.Length == parts.Length) return null;
        return new UriBuilder(u) { Query = string.Join("&", keep) }.Uri.AbsoluteUri;
    }

    // ---------- skrypty wstrzykiwane do stron ----------

    private const string CosmeticCss =
        "ins.adsbygoogle,.adsbygoogle,[id^='google_ads'],[id*='div-gpt-ad'],[id^='ad-slot'],[class*='adsbygoogle'],.ad-banner,.ad-container,.ad-slot,.advert,.advertisement," +
        ".ads-banner,.ads-container,.banner-ads,.sponsored-ad,.sponsored-post,.taboola,#taboola-below-article,.OUTBRAIN,.ob-widget,[id^='taboola-'],[data-ad-slot]," +
        "iframe[src*='doubleclick.net'],iframe[src*='googlesyndication.com'],iframe[id^='google_ads_iframe'],a[href*='doubleclick.net/'],.cookie-ad,.adsbox,.adthrive-ad," +
        "[class^='ad-wrapper'],#ad-container,#ads,#adbox,.GoogleActiveViewElement{display:none!important;visibility:hidden!important;height:0!important;min-height:0!important}";

    private const string YoutubeJs = """
        (function(){
          if(!/(^|\.)youtube\.com$/.test(location.hostname)) return;
          function tick(){
            var p=document.querySelector('.html5-video-player'); if(!p) return;
            var ad=p.classList.contains('ad-showing')||p.classList.contains('ad-interrupting');
            var skip=document.querySelector('.ytp-skip-ad-button,.ytp-ad-skip-button,.ytp-ad-skip-button-modern'); if(skip) skip.click();
            var v=p.querySelector('video');
            if(v){
              if(ad){ if(!v.__gbm){v.__gbm=1; v.__gbp=v.muted;} try{ v.muted=true; v.playbackRate=16; if(isFinite(v.duration)&&v.duration>0) v.currentTime=v.duration; }catch(e){} }
              else if(v.__gbm){ v.muted=v.__gbp; v.playbackRate=1; v.__gbm=0; }
            }
            document.querySelectorAll('ytd-ad-slot-renderer,ytd-in-feed-ad-layout-renderer,#masthead-ad,ytd-banner-promo-renderer,.ytp-ad-overlay-container,ytd-display-ad-renderer,ytd-promoted-sparkles-web-renderer,ytd-player-legacy-desktop-watch-ads-renderer').forEach(function(e){e.style.display='none';});
          }
          setInterval(tick,400);
        })();
        """;

    public static string BuildScript(Settings s)
    {
        var sb = new StringBuilder();
        var off = JsonSerializer.Serialize(s.DisabledSites);
        sb.Append("(function(){var off=").Append(off).Append(";var h=location.hostname.replace(/^www\\./,'');for(var i=0;i<off.length;i++){if(h===off[i]||h.endsWith('.'+off[i]))return;}");
        if (s.CosmeticFilter && (s.BlockAds || s.BlockTrackers))
        {
            sb.Append("var css=").Append(JsonSerializer.Serialize(CosmeticCss)).Append(";");
            sb.Append("function add(){if(document.getElementById('__gbc'))return;var st=document.createElement('style');st.id='__gbc';st.textContent=css;(document.head||document.documentElement).appendChild(st);}");
            sb.Append("if(document.documentElement)add();else new MutationObserver(function(_,o){if(document.documentElement){add();o.disconnect();}}).observe(document,{childList:true});");
        }
        if (s.YoutubeAds && s.BlockAds) sb.Append(YoutubeJs.Replace("\n", " "));
        sb.Append("})();");
        return sb.ToString();
    }
}
