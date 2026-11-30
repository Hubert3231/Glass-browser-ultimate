namespace GlassBrowserUltimate;

/// <summary>Wbudowana strona startowa (nowa karta).</summary>
internal static class StartPage
{
    public const string Html = """
<!doctype html>
<html lang="pl">
<head>
<meta charset="utf-8">
<title>Nowa karta</title>
<style>
  * { box-sizing: border-box; }
  html, body { height: 100%; margin: 0; }
  body {
    font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
    color: #f2f6fc;
    background:
      radial-gradient(800px 500px at 15% 10%, #3a4fa0 0, transparent 60%),
      radial-gradient(700px 500px at 90% 20%, #6a3a9a 0, transparent 60%),
      radial-gradient(700px 520px at 55% 110%, #1f7a8a 0, transparent 60%),
      #141a2e;
    display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 28px;
  }
  h1 { margin: 0; font-weight: 600; font-size: 28px; letter-spacing: .3px; }
  h1 span { opacity: .6; font-weight: 400; }
  form { width: min(640px, 86vw); }
  input {
    width: 100%; height: 48px; border-radius: 24px; border: 1px solid rgba(255,255,255,.22);
    background: rgba(255,255,255,.12); color: #fff; font-size: 16px; padding: 0 22px; outline: none;
    backdrop-filter: blur(12px);
  }
  input::placeholder { color: rgba(255,255,255,.6); }
  input:focus { background: rgba(255,255,255,.2); border-color: rgba(255,255,255,.5); }
  .tiles { display: grid; grid-template-columns: repeat(4, 112px); gap: 14px; }
  .tile {
    display: flex; flex-direction: column; align-items: center; gap: 10px; padding: 16px 8px;
    border-radius: 20px; text-decoration: none; color: #f2f6fc; font-size: 13px;
    background: rgba(255,255,255,.1); border: 1px solid rgba(255,255,255,.16);
    transition: transform .15s, background .15s;
  }
  .tile:hover { transform: translateY(-3px); background: rgba(255,255,255,.2); }
  .ic {
    width: 44px; height: 44px; border-radius: 14px; display: grid; place-items: center;
    font-weight: 700; font-size: 18px; color: #fff;
  }
  p { margin: 0; opacity: .55; font-size: 12px; }
</style>
</head>
<body>
  <h1>Glass Browser <span>Ultimate</span></h1>
  <form id="f"><input id="q" placeholder="Szukaj w Google lub wpisz adres" autofocus autocomplete="off"></form>
  <div class="tiles">
    <a class="tile" href="https://open.spotify.com"><div class="ic" style="background:#1db954">S</div>Spotify</a>
    <a class="tile" href="https://www.youtube.com"><div class="ic" style="background:#ff2d2d">Y</div>YouTube</a>
    <a class="tile" href="https://www.messenger.com"><div class="ic" style="background:#0a84ff">M</div>Messenger</a>
    <a class="tile" href="https://web.whatsapp.com"><div class="ic" style="background:#25d366">W</div>WhatsApp</a>
    <a class="tile" href="https://discord.com/app"><div class="ic" style="background:#5865f2">D</div>Discord</a>
    <a class="tile" href="https://www.google.com"><div class="ic" style="background:#4285f4">G</div>Google</a>
    <a class="tile" href="https://github.com"><div class="ic" style="background:#30363d">GH</div>GitHub</a>
    <a class="tile" href="https://shaka-player-demo.appspot.com/"><div class="ic" style="background:#8a5cff">DRM</div>Test DRM</a>
  </div>
  <p>Wersja 0.1 – testowa</p>
<script>
  document.getElementById('f').addEventListener('submit', function (e) {
    e.preventDefault();
    var q = document.getElementById('q').value.trim();
    if (!q) return;
    var u;
    if (/^https?:\/\//i.test(q)) u = q;
    else if (/^[^\s]+\.[^\s]+$/.test(q)) u = 'https://' + q;
    else u = 'https://www.google.com/search?q=' + encodeURIComponent(q);
    location.href = u;
  });
</script>
</body>
</html>
""";
}
