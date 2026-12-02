using System.Text.Json;

namespace GlassBrowserUltimate;

/// <summary>Strony wewnętrzne (https://gb.internal/...): nowa karta, ustawienia, zakładki, historia.</summary>
internal static class Pages
{
    private const string Shell = """
<!doctype html>
<html lang="pl"><head><meta charset="utf-8"><title>%%TITLE%%</title>
<style id="tv">%%VARS%%</style>
<style>
*{box-sizing:border-box}html,body{margin:0;min-height:100%}
body{font-family:"Segoe UI Variable Text","Segoe UI",system-ui,sans-serif;color:var(--fg);background:var(--page);background-attachment:fixed;color-scheme:var(--scheme);animation:fade .35s ease}
@keyframes fade{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:none}}
a{color:inherit;text-decoration:none}button,input,select,textarea{font:inherit;color:var(--fg)}
input[type=text],input[type=url],select,textarea{background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:9px 12px;outline:none;min-width:0}
input:focus,select:focus,textarea:focus{border-color:var(--accent)}
select option{color:#111}
.b{background:var(--panel);border:1px solid var(--edge);border-radius:12px;padding:8px 14px;cursor:pointer;transition:transform .12s,background .12s}
.b:hover{background:var(--hover);transform:translateY(-1px)}.b.pri{background:var(--accent);border-color:transparent;color:#fff}.b.dng{color:#ff6b7a}
.panel{background:var(--panel);border:1px solid var(--edge);border-radius:20px;backdrop-filter:blur(14px)}
%%CSS%%
</style></head><body>%%BODY%%
<script>
const D=%%DATA%%;
const post=m=>window.chrome.webview.postMessage(m);
window.chrome.webview.addEventListener('message',e=>{const m=e.data;if(m.t==='css')document.getElementById('tv').textContent=m.css;if(window.onMsg)window.onMsg(m);});
const el=(tag,props,...kids)=>{const e=document.createElement(tag);for(const k in props||{}){if(k==='class')e.className=props[k];else if(k.startsWith('on'))e[k]=props[k];else e.setAttribute(k,props[k]);}for(const c of kids.flat())if(c!=null&&c!==false)e.append(c.nodeType?c:document.createTextNode(c));return e;};
%%SCRIPT%%
</script></body></html>
""";

    private static string Render(string title, Settings s, string css, string body, string script, object data) =>
        Shell.Replace("%%TITLE%%", title).Replace("%%VARS%%", Themes.CssVars(s)).Replace("%%CSS%%", css)
             .Replace("%%BODY%%", body).Replace("%%SCRIPT%%", script).Replace("%%DATA%%", JsonSerializer.Serialize(data));

    // ================= NOWA KARTA =================
    public static string NewTab(Settings s, Store st, Blocker b)
    {
        var tiles = st.Bookmarks.Take(8).Select(x => new { t = x.Title, u = x.Url }).ToList();
        foreach (var t in st.TopSites(12)) if (tiles.Count < 12 && !tiles.Any(x => x.u.TrimEnd('/') == t.Url.TrimEnd('/'))) tiles.Add(new { t = t.Title, u = t.Url });
        if (tiles.Count == 0)
            tiles = new[] { ("Spotify", "https://open.spotify.com"), ("YouTube", "https://www.youtube.com"), ("Messenger", "https://www.messenger.com"),
                            ("WhatsApp", "https://web.whatsapp.com"), ("Discord", "https://discord.com/app"), ("GitHub", "https://github.com") }
                    .Select(x => new { t = x.Item1, u = x.Item2 }).ToList();
        var data = new { s.ShowClock, s.Hour12, s.ClockSeconds, s.ShowTitle, s.ShowTiles, s.ShowSearch, engine = s.SearchName, tpl = s.SearchTemplate, tiles, blocked = s.TotalBlocked };
        const string css = """
.nt{min-height:100vh;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:22px;padding:30px}
#clock{font-size:76px;font-weight:300;letter-spacing:-1px;line-height:1}h1#title{margin:0;font-size:34px;font-weight:600;letter-spacing:.3px}h1#title span{opacity:.55;font-weight:400}.ic{position:relative;overflow:hidden}.fav{width:26px;height:26px;object-fit:contain}
#f{width:min(640px,88vw)}#q{width:100%;height:52px;border-radius:26px;padding:0 24px;font-size:16px;backdrop-filter:blur(12px)}
.tiles{display:grid;grid-template-columns:repeat(6,minmax(96px,120px));gap:14px;justify-content:center}
.tile{display:flex;flex-direction:column;align-items:center;gap:9px;padding:16px 8px;border-radius:20px;background:var(--panel);border:1px solid var(--edge);font-size:12.5px;transition:transform .15s,background .15s;animation:fade .5s ease both;max-width:120px}
.tile:hover{transform:translateY(-4px);background:var(--hover)}.tile span{max-width:100%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.ic{width:44px;height:44px;border-radius:14px;display:grid;place-items:center;color:#fff;font-weight:700;font-size:18px}
.foot{display:flex;gap:10px;flex-wrap:wrap;justify-content:center;font-size:13px;opacity:.85}.foot a{padding:6px 12px;border-radius:999px;background:var(--panel);border:1px solid var(--edge)}
.stat{font-size:12.5px;opacity:.65}
@media(max-width:760px){.tiles{grid-template-columns:repeat(3,1fr)}#clock{font-size:54px}}
""";
        const string body = """<div class="nt"><h1 id="title">Glass Browser <span>Ultimate</span></h1><div id="clock"></div><form id="f"><input id="q" type="text" autocomplete="off" autofocus></form><div class="tiles" id="tiles"></div><div class="stat" id="stat"></div><div class="foot"><a href="https://gb.internal/bookmarks">Zakładki</a><a href="https://gb.internal/history">Historia</a><a href="https://gb.internal/settings">Ustawienia</a></div></div>""";
        const string script = """
function tick(){const d=new Date();let h=d.getHours(),m=String(d.getMinutes()).padStart(2,'0'),sec=String(d.getSeconds()).padStart(2,'0'),suf='';
 if(D.Hour12){suf=h>=12?' PM':' AM';h=h%12||12;}else h=String(h).padStart(2,'0');
 clock.textContent=h+':'+m+(D.ClockSeconds?':'+sec:'')+suf;}
if(D.ShowClock){tick();setInterval(tick,1000);}else clock.style.display='none';
if(!D.ShowTitle)title.style.display='none';
if(!D.ShowSearch)f.style.display='none';
q.placeholder='Szukaj w '+D.engine+' lub wpisz adres';
f.addEventListener('submit',e=>{e.preventDefault();const v=q.value.trim();if(!v)return;let u;
 if(/^https?:\/\//i.test(v))u=v;else if(/^[^\s]+\.[^\s]+$/.test(v))u='https://'+v;else u=D.tpl.replace('%s',encodeURIComponent(v));location.href=u;});
const cols=['#4f8cff','#8a5cff','#e0479e','#1fa971','#f08a24','#e5484d','#14a3c7'];
function drawTiles(){tiles.replaceChildren();if(!D.ShowTiles)return;D.tiles.forEach((t,i)=>{let host=t.u;try{host=new URL(t.u).hostname.replace(/^www\./,'');}catch(e){}
 const ic=el('div',{class:'ic',style:'background:'+cols[(host.charCodeAt(0)+host.length)%cols.length]},(t.t||host).charAt(0).toUpperCase());
 const img=new Image();img.className='fav';img.onload=()=>{ic.style.background='rgba(255,255,255,.92)';ic.textContent='';ic.append(img);};img.src='https://gb.internal/fav/'+host+'.png?'+Date.now();
 tiles.append(el('a',{class:'tile',href:t.u,style:'animation-delay:'+(i*40)+'ms'},ic,el('span',{},t.t||host)));});}
drawTiles();
window.onMsg=m=>{if(m.t==='favs')drawTiles();};
if(D.blocked>0)stat.textContent='Zablokowano łącznie '+D.blocked.toLocaleString('pl-PL')+' reklam i trackerów';
""";
        return Render("Nowa karta", s, css, body, script, data);
    }

    // ================= USTAWIENIA =================
    public static string SettingsPage(Settings s, Blocker b, string engineVersion)
    {
        var data = new
        {
            s,
            langs = Settings.Langs.Select(l => new[] { l.Key, l.Value }),
            themes = Themes.All.Select(t => new { t.Id, t.Name, t.Sub, Grad = Themes.PageGradient(t.P1, t.P2, t.P3, t.PB) }),
            engines = Engines.All.Select(e => new { id = e.Id, name = e.Name }),
            packs = Icons.Packs.Select(p => new
            {
                id = p.Id, name = p.Name, font = p.Font,
                sample = new[] { "back", "forward", "reload", "home", "star", "download" }.Select(k => Icons.Glyph(p.Id == "brave" ? "fluent" : p.Id, k)),
                paths = p.Id == "brave" ? new[] { "back", "forward", "reload", "home", "star", "download" }.Select(k => Icons.PathOf(k)).ToArray() : null,
            }),
            summary = b.Summary,
            ver = "1.0",
            engine = engineVersion,
        };
        const string css = """
.wrap{display:grid;grid-template-columns:210px 1fr;gap:26px;max-width:1040px;margin:0 auto;padding:34px 22px 80px}
nav{position:sticky;top:24px;align-self:start;display:flex;flex-direction:column;gap:4px}nav h1{font-size:20px;margin:0 0 12px}
nav a{padding:9px 14px;border-radius:12px;font-size:14px;transition:background .15s,transform .15s}nav a:hover{background:var(--panel);transform:translateX(3px)}
section{padding:22px 24px;margin-bottom:18px;animation:fade .45s ease both}section h2{margin:0 0 4px;font-size:18px}section .sub{opacity:.65;font-size:13px;margin:0 0 14px}
.row{display:flex;align-items:center;justify-content:space-between;gap:18px;padding:12px 0;border-top:1px solid var(--edge)}.row .t{font-size:14px}.row .d{font-size:12px;opacity:.62;margin-top:2px;max-width:480px}
.cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(138px,1fr));gap:12px;margin:8px 0 14px}
.card{border-radius:16px;padding:8px;border:2px solid transparent;background:var(--panel);cursor:pointer;transition:transform .15s,border-color .15s}.card:hover{transform:translateY(-2px)}.card.sel{border-color:var(--accent)}
.prev{height:70px;border-radius:10px;margin-bottom:7px;position:relative;overflow:hidden}.prev i{position:absolute;left:8px;right:8px;top:8px;height:14px;border-radius:7px;background:rgba(255,255,255,.35)}
.prev u{position:absolute;left:8px;right:8px;bottom:8px;top:28px;border-radius:8px;background:rgba(255,255,255,.18)}
.cn{font-size:13px;font-weight:600}.cs{font-size:11px;opacity:.65}
.tabprev{display:flex;gap:4px;align-items:flex-end;height:56px;padding:0 6px 0 6px;margin-bottom:6px}.tabprev i{flex:1;height:26px;background:var(--hover);opacity:.8}.tabprev i:first-child{background:var(--accent);opacity:.9}
.gl{display:flex;gap:10px;justify-content:center;font-size:20px;height:56px;align-items:center}
.sw{position:relative;display:inline-block;width:46px;height:26px}.sw input{opacity:0;width:0;height:0}.sw span{position:absolute;inset:0;background:var(--field);border:1px solid var(--edge);border-radius:999px;transition:.2s;cursor:pointer}
.sw span:before{content:"";position:absolute;width:20px;height:20px;left:3px;top:2px;background:#fff;border-radius:50%;transition:.2s;box-shadow:0 1px 3px rgba(0,0,0,.35)}.sw input:checked+span{background:var(--accent);border-color:transparent}.sw input:checked+span:before{transform:translateX(19px)}
.rg{display:flex;align-items:center;gap:10px}.rg input{accent-color:var(--accent);width:170px}.rv{min-width:44px;text-align:right;font-size:13px;opacity:.8}
.swatches{display:flex;gap:10px;align-items:center;flex-wrap:wrap}.sa{width:30px;height:30px;border-radius:50%;cursor:pointer;border:3px solid transparent;transition:transform .12s}.sa:hover{transform:scale(1.12)}.sa.sel{border-color:var(--fg)}
input[type=color]{width:42px;height:32px;padding:2px;border-radius:10px;background:var(--field);border:1px solid var(--edge)}
textarea{width:100%;resize:vertical;margin-top:8px}.chips{display:flex;gap:8px;flex-wrap:wrap;margin-top:8px}.chip{padding:5px 12px;border-radius:999px;background:var(--field);border:1px solid var(--edge);font-size:12.5px;cursor:pointer}
.ext{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:10px 0;border-top:1px solid var(--edge)}.note{font-size:12.5px;opacity:.7;line-height:1.5}
#toast{position:fixed;bottom:22px;left:50%;transform:translateX(-50%);background:var(--accent);color:#fff;padding:10px 18px;border-radius:999px;opacity:0;transition:opacity .25s;pointer-events:none}#toast.on{opacity:1}
@media(max-width:780px){.wrap{grid-template-columns:1fr}nav{position:static;flex-direction:row;flex-wrap:wrap}}
""";
        const string body = """<div class="wrap"><nav><h1>Ustawienia</h1><a href="#wyglad">Wygląd</a><a href="#karty">Karty</a><a href="#szukaj">Wyszukiwanie</a><a href="#tlumacz">Tłumacz i komunikatory</a><a href="#start">Strona startowa</a><a href="#bloker">Bloker i prywatność</a><a href="#pobieranie">Pobieranie</a><a href="#rozszerzenia">Rozszerzenia</a><a href="#zaawansowane">Zaawansowane</a></nav><main id="main"></main></div><div id="toast"></div>""";
        const string script = """
const S=D.s;
function set(k,v){S[k]=v;post({t:'set',k:k,v:v});}
function toast(x){const t=document.getElementById('toast');t.textContent=x;t.classList.add('on');clearTimeout(window._tt);window._tt=setTimeout(()=>t.classList.remove('on'),2600);}
function row(label,desc,ctrl){return el('div',{class:'row'},el('div',{},el('div',{class:'t'},label),desc?el('div',{class:'d'},desc):null),ctrl);}
function toggle(k){const i=el('input',{type:'checkbox'});i.checked=!!S[k];i.onchange=()=>set(k,i.checked);return el('label',{class:'sw'},i,el('span'));}
function select(k,opts){const s=el('select');for(const o of opts){const op=el('option',{value:o[0]},o[1]);if(S[k]===o[0])op.selected=true;s.append(op);}s.onchange=()=>set(k,s.value);return s;}
function range(k,min,max,unit){const i=el('input',{type:'range',min:min,max:max});i.value=S[k];const o=el('span',{class:'rv'},S[k]+(unit||''));i.oninput=()=>{o.textContent=i.value+(unit||'');};i.onchange=()=>set(k,+i.value);return el('div',{class:'rg'},i,o);}
function text(k,ph,w){const i=el('input',{type:'text',placeholder:ph||''});i.value=S[k]||'';if(w)i.style.width=w;i.onchange=()=>set(k,i.value);return i;}
function area(k,ph){const i=el('textarea',{placeholder:ph||'',rows:5});i.value=S[k]||'';i.onchange=()=>set(k,i.value);return i;}
function btn(l,fn,c){return el('button',{class:'b '+(c||''),onclick:fn},l);}
function sec(id,title,sub,...kids){return el('section',{class:'panel',id:id},el('h2',{},title),sub?el('p',{class:'sub'},sub):null,...kids);}
function pick(containerSel,node){document.querySelectorAll(containerSel).forEach(x=>x.classList.remove('sel'));node.classList.add('sel');}
function themeCards(){return el('div',{class:'cards'},D.themes.map(t=>{const c=el('div',{class:'card tc'+(S.Theme===t.Id?' sel':'')},el('div',{class:'prev',style:'background:'+t.Grad},el('i'),el('u')),el('div',{class:'cn'},t.Name),el('div',{class:'cs'},t.Sub));c.onclick=()=>{set('Theme',t.Id);pick('.tc',c);};return c;}));}
function tabCards(){const st=[['round','Okrągłe','Zaokrąglone, miękkie','16px'],['semi','Półkwadratowe','Lekko zaokrąglone rogi','5px'],['classic','Klasyczne','Jak w przeglądarkach desktop','9px 9px 0 0']];
 return el('div',{class:'cards'},st.map(x=>{const c=el('div',{class:'card ts'+(S.TabStyle===x[0]?' sel':'')},el('div',{class:'tabprev'},[1,2,3].map(()=>el('i',{style:'border-radius:'+x[3]}))),el('div',{class:'cn'},x[1]),el('div',{class:'cs'},x[2]));c.onclick=()=>{set('TabStyle',x[0]);pick('.ts',c);};return c;}));}
function svgIcon(d){const s=document.createElementNS('http://www.w3.org/2000/svg','svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('width','20');s.setAttribute('height','20');s.setAttribute('fill','none');s.setAttribute('stroke','currentColor');s.setAttribute('stroke-width','1.8');s.setAttribute('stroke-linecap','round');s.setAttribute('stroke-linejoin','round');const p=document.createElementNS('http://www.w3.org/2000/svg','path');p.setAttribute('d',d);s.append(p);return s;}
function iconCards(){return el('div',{class:'cards'},D.packs.map(p=>{const c=el('div',{class:'card ip'+(S.IconPack===p.id?' sel':'')},el('div',{class:'gl',style:'font-family:'+p.font},p.paths?p.paths.map(svgIcon):p.sample.map(g=>el('span',{},g))),el('div',{class:'cn'},p.name));c.onclick=()=>{set('IconPack',p.id);pick('.ip',c);};return c;}));}
function accents(){const cs=['#4F8CFF','#8A5CFF','#E0479E','#1FA971','#F08A24','#E5484D','#14A3C7','#C0A060'];const w=el('div',{class:'swatches'});
 cs.forEach(c=>{const a=el('div',{class:'sa'+(S.Accent.toLowerCase()===c.toLowerCase()?' sel':''),style:'background:'+c});a.onclick=()=>{set('Accent',c);w.querySelectorAll('.sa').forEach(x=>x.classList.remove('sel'));a.classList.add('sel');custom.value=c;};w.append(a);});
 const custom=el('input',{type:'color'});custom.value=S.Accent;custom.onchange=()=>{set('Accent',custom.value);w.querySelectorAll('.sa').forEach(x=>x.classList.remove('sel'));};w.append(custom);return w;}
function siteChips(){const box=el('div',{class:'chips'});const draw=()=>{box.replaceChildren();if(!S.DisabledSites.length)box.append(el('span',{class:'note'},'Brak wyjątków.'));S.DisabledSites.forEach(h=>{const c=el('span',{class:'chip',title:'Kliknij, aby usunąć'},h+'  ✕');c.onclick=()=>{S.DisabledSites=S.DisabledSites.filter(x=>x!==h);set('DisabledSites',S.DisabledSites);draw();};box.append(c);});};draw();return box;}
const wall=[['theme','Z motywu'],['aurora','Zorza'],['ocean','Ocean'],['sunset','Zachód słońca'],['forest','Las'],['graphite','Grafit'],['candy','Cukierek']];
const main=document.getElementById('main');
main.append(
 sec('wyglad','Wygląd','Motyw, kolory, ikony i przezroczystość.',
  el('div',{class:'t'},'Motyw'),themeCards(),
  el('div',{class:'t'},'Kształt kart'),tabCards(),
  el('div',{class:'t'},'Ikony w aplikacji'),iconCards(),
  row('Kolor akcentu','Wybierz gotowy kolor albo własny.',accents()),
  row('Przezroczystość szkła','Mniej = bardziej przezroczyste paski (motywy szklane).',range('Glass',0,100,'%')),
  row('Tło okna','Akryl – rozmyte szkło, Mika – subtelne tło Windows 11, Brak – jednolite.',select('Backdrop',[['acrylic','Akryl'],['mica','Mika'],['none','Brak']])),
  row('Gęstość paska','Wysokość paska z adresem.',select('Density',[['compact','Kompaktowy'],['normal','Normalny'],['comfy','Przestronny']])),
  row('Animacje','Płynne animacje kart i pasków.',toggle('Animations'))),
 sec('karty','Karty','Wygląd i zachowanie kart.',
  row('Szerokość kart','',select('TabWidth',[['narrow','Wąskie'],['normal','Normalne'],['wide','Szerokie']])),
  row('Usypianie kart w tle','Po ilu minutach uśpić nieużywaną kartę (oszczędza RAM, nie dotyczy kart z dźwiękiem).',range('SleepMinutes',1,60,' min')),
  row('Autouzupełnianie formularzy','',toggle('Autofill')),
  row('Proponuj zapisywanie haseł','',toggle('SavePasswords'))),
 sec('szukaj','Wyszukiwanie','Wyszukiwarka używana w pasku adresu i na stronie startowej.',
  row('Domyślna wyszukiwarka','',select('Search',D.engines.map(e=>[e.id,e.name]))),
  row('Adres własnej wyszukiwarki','Użyj %s w miejscu zapytania.',text('CustomSearch','https://example.com/?q=%s','280px'))),
 sec('tlumacz','Tłumacz i komunikatory','Tłumaczenie stron, czytnik PDF i rozmowy przez komunikatory.',
  row('Język tłumaczenia','Na ten język tłumaczone są strony (przycisk w pasku adresu, Ctrl+Shift+L).',select('TranslateTo',D.langs)),
  row('Tłumacz automatycznie','Gdy język strony jest inny niż docelowy.',toggle('AutoTranslate')),
  row('Komunikatory: zezwalaj na kamerę, mikrofon i powiadomienia','Messenger, WhatsApp, Discord, Teams, Meet, Zoom i inne – bez pytania.',toggle('AutoAllowCalls')),
  row('Nie usypiaj kart komunikatorów','Żeby nie tracić wiadomości i połączeń w tle.',toggle('NoSleepMessengers')),
  row('Zapamiętane uprawnienia stron','Zapisane odpowiedzi „Zezwól” i „Zablokuj”.',btn('Wyczyść',()=>post({t:'act',a:'resetPerms'}))),
  el('p',{class:'note'},'Pliki PDF otwierają się we wbudowanym czytniku (drukowanie, zapis, powiększanie). Plik z dysku otworzysz skrótem Ctrl+O.')),
 sec('start','Strona startowa','Co widać po otwarciu nowej karty.',
  row('Przy uruchomieniu','',select('Startup',[['newtab','Nowa karta'],['restore','Przywróć poprzednie karty'],['home','Strona domowa']])),
  row('Strona domowa','',text('HomePage','https://','280px')),
  row('Pasek zakładek','',toggle('ShowBookmarksBar')),
  row('Zegar','',toggle('ShowClock')),row('Zegar 12-godzinny','',toggle('Hour12')),row('Sekundy w zegarze','',toggle('ClockSeconds')),
  row('Nazwa przeglądarki na stronie startowej','Napis „Glass Browser Ultimate” nad zegarem.',toggle('ShowTitle')),
  row('Pole wyszukiwania','',toggle('ShowSearch')),row('Kafelki z ulubionymi stronami','',toggle('ShowTiles')),
  row('Tło strony startowej','',select('Wallpaper',wall))),
 sec('bloker','Bloker i prywatność','Blokuje reklamy i trackery na poziomie sieci, z listami filtrów.',
  el('p',{class:'note',id:'bsum'},D.summary||'Używane są wbudowane listy. Kliknij „Aktualizuj listy”, aby pobrać pełne listy.'),
  row('Blokuj reklamy','',toggle('BlockAds')),row('Blokuj trackery','',toggle('BlockTrackers')),
  row('Ukrywaj puste miejsca po reklamach','Filtr kosmetyczny.',toggle('CosmeticFilter')),
  row('Reklamy YouTube','Pomijanie i ukrywanie reklam w odtwarzaczu.',toggle('YoutubeAds')),
  row('Usuwaj parametry śledzące z adresów','utm_*, fbclid, gclid itd.',toggle('StripParams')),
  row('Sygnał „Nie śledź” (GPC/DNT)','',toggle('Gpc')),
  row('Listy filtrów','EasyList, EasyPrivacy, uBlock, Peter Lowe, polskie reklamy.',btn('Aktualizuj listy',()=>{post({t:'act',a:'updateLists'});toast('Pobieranie list…');},'pri')),
  el('div',{class:'t',style:'margin-top:10px'},'Wyjątki (strony z wyłączonym blokowaniem)'),siteChips(),
  el('div',{class:'t',style:'margin-top:14px'},'Własne reguły'),el('div',{class:'note'},'Jedna domena w linii, np. reklamy.example.com'),area('CustomRules','reklamy.example.com'),
  row('Dane przeglądania','Czyści ciasteczka, dane stron i pamięć podręczną.',btn('Wyczyść dane',()=>{if(confirm('Wyczyścić ciasteczka i dane stron? Zostaniesz wylogowany z serwisów.')){post({t:'act',a:'clearData'});}},'dng'))),
 sec('pobieranie','Pobieranie','',
  row('Folder pobierania','Puste = systemowy folder Pobrane.',text('DownloadDir','C:\\Users\\...\\Downloads','300px')),
  row('Pytaj, gdzie zapisać każdy plik','',toggle('AskDownload')),
  row('Menedżer pobierania','Ctrl+J',btn('Otwórz folder pobierania',()=>post({t:'act',a:'openDlFolder'})))),
 sec('rozszerzenia','Rozszerzenia','Obsługa rozpakowanych rozszerzeń Chromium (Manifest V3 i część V2).',
  el('p',{class:'note'},'Sklep Chrome nie jest podłączony. Pobierz rozszerzenie jako plik CRX/ZIP, rozpakuj do folderu i wskaż ten folder. Nie wszystkie rozszerzenia będą działać.'),
  el('div',{id:'extlist'}),btn('Dodaj rozszerzenie (folder)…',()=>post({t:'act',a:'addExt'}),'pri')),
 sec('zaawansowane','Zaawansowane','',
  row('Strony wewnętrzne','',el('div',{style:'display:flex;gap:8px'},btn('Zakładki',()=>location.href='https://gb.internal/bookmarks'),btn('Historia',()=>location.href='https://gb.internal/history'))),
  row('Przywróć ustawienia domyślne','',btn('Resetuj',()=>{if(confirm('Przywrócić wszystkie ustawienia domyślne?'))post({t:'act',a:'reset'});},'dng')),
  row('O programie','Glass Browser Ultimate '+D.ver+' – silnik WebView2 '+D.engine,el('span',{}))));
function drawExt(items){const box=document.getElementById('extlist');box.replaceChildren();if(!items.length){box.append(el('p',{class:'note'},'Brak zainstalowanych rozszerzeń.'));return;}
 items.forEach(x=>{const t=el('input',{type:'checkbox'});t.checked=x.enabled;t.onchange=()=>post({t:'ext-toggle',id:x.id,on:t.checked});
  box.append(el('div',{class:'ext'},el('div',{},el('div',{class:'t'},x.name),el('div',{class:'note'},x.id)),el('div',{style:'display:flex;gap:12px;align-items:center'},el('label',{class:'sw'},t,el('span')),btn('Usuń',()=>post({t:'ext-remove',id:x.id}),'dng'))));});}
window.onMsg=m=>{if(m.t==='toast')toast(m.text);if(m.t==='bsum')document.getElementById('bsum').textContent=m.text;if(m.t==='ext')drawExt(m.items);};
post({t:'ext-list'});
""";
        return Render("Ustawienia", s, css, body, script, data);
    }

    // ================= ZAKŁADKI =================
    public static string BookmarksPage(Settings s, Store st)
    {
        var data = new { items = st.Bookmarks.Select(b => new { b.Id, b.Title, b.Url, b.Folder }), folders = st.Folders };
        const string css = """
.wrap{max-width:900px;margin:0 auto;padding:34px 22px 80px}h1{margin:0 0 6px}.bar{display:flex;gap:10px;flex-wrap:wrap;margin:14px 0;align-items:center}.bar input[type=text]{flex:1;min-width:150px}.bar.panel{padding:12px}
.fh{display:flex;align-items:center;gap:10px;margin:24px 0 8px;font-weight:600;font-size:15px}.fh .sp{flex:1}.fh input{max-width:260px}
.it{display:flex;align-items:center;gap:12px;padding:10px 14px;margin-bottom:7px;border-radius:16px;background:var(--panel);border:1px solid var(--edge);animation:fade .35s ease both;transition:transform .15s}.it:hover{transform:translateX(3px)}
.ic{width:34px;height:34px;border-radius:11px;display:grid;place-items:center;color:#fff;font-weight:700;background:var(--accent);flex:none;overflow:hidden}.ic img{width:22px;height:22px;object-fit:contain}
.tx{flex:1;min-width:0}.tx b{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.tx small{opacity:.6;display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.tx input{width:100%;margin-bottom:4px}.empty{opacity:.6;padding:16px;text-align:center}.it select{max-width:150px;padding:6px 8px}
""";
        const string body = """<div class="wrap"><h1>Zakładki</h1><div class="bar"><input type="text" id="s" placeholder="Szukaj w zakładkach"><button class="b" id="imp">Importuj (HTML)</button><button class="b" id="exp">Eksportuj (HTML)</button></div><div class="bar panel"><input type="text" id="nt" placeholder="Nazwa"><input type="text" id="nu" placeholder="https://adres"><select id="nf"></select><button class="b pri" id="add">Dodaj zakładkę</button></div><div class="bar panel"><input type="text" id="fn" placeholder="Nazwa nowego folderu"><button class="b pri" id="fadd">Utwórz folder</button></div><div id="list"></div></div>""";
        const string script = """
let items=D.items.slice(),folders=D.folders.slice();
const hostOf=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return '';}};
function ico(x){const d=el('div',{class:'ic'},(x.Title||x.Url).charAt(0).toUpperCase());const h=hostOf(x.Url);if(h){const img=new Image();img.onload=()=>{d.style.background='rgba(255,255,255,.92)';d.textContent='';d.append(img);};img.src='https://gb.internal/fav/'+h+'.png?'+Date.now();}return d;}
function fsel(cur,fn){const sel=el('select');sel.append(el('option',{value:''},'Pasek zakładek'));folders.forEach(f=>{const o=el('option',{value:f},f);if(f===cur)o.selected=true;sel.append(o);});sel.onchange=()=>fn(sel.value);return sel;}
function fillNf(){nf.replaceChildren();nf.append(el('option',{value:''},'Pasek zakładek'));folders.forEach(f=>nf.append(el('option',{value:f},f)));}
function rowOf(x,i){const row=el('div',{class:'it',style:'animation-delay:'+Math.min(i,10)*25+'ms'});
 const view=()=>{row.replaceChildren(ico(x),el('div',{class:'tx'},el('b',{},x.Title||x.Url),el('small',{},x.Url)),fsel(x.Folder||'',v=>{x.Folder=v;post({t:'bm-move',id:x.Id,folder:v});draw();}),
  el('a',{class:'b',href:x.Url},'Otwórz'),el('button',{class:'b',onclick:edit},'Zmień nazwę'),el('button',{class:'b dng',onclick:()=>{post({t:'bm-del',id:x.Id});items=items.filter(y=>y.Id!==x.Id);draw();}},'Usuń'));};
 const edit=()=>{const a=el('input',{type:'text'}),u=el('input',{type:'text'});a.value=x.Title;u.value=x.Url;
  const save=()=>{x.Title=a.value.trim()||x.Title;x.Url=u.value.trim()||x.Url;post({t:'bm-edit',id:x.Id,title:x.Title,url:x.Url,folder:x.Folder||''});view();};
  a.onkeydown=u.onkeydown=e=>{if(e.key==='Enter')save();if(e.key==='Escape')view();};
  row.replaceChildren(el('div',{class:'ic'},'✎'),el('div',{class:'tx'},a,u),el('button',{class:'b pri',onclick:save},'Zapisz'),el('button',{class:'b',onclick:view},'Anuluj'));a.focus();a.select();};
 view();return row;}
function draw(){const f=s.value.toLowerCase();list.replaceChildren();fillNf();
 const match=x=>(x.Title+' '+x.Url).toLowerCase().includes(f);let n=0;
 const sect=(name,head)=>{const its=items.filter(x=>(x.Folder||'')===name&&match(x));if(f&&!its.length)return;list.append(head);if(!its.length)list.append(el('div',{class:'empty'},'Pusto.'));its.forEach((x,i)=>list.append(rowOf(x,n++)));};
 sect('',el('div',{class:'fh'},'Pasek zakładek'));
 folders.forEach(name=>{const head=el('div',{class:'fh'},'📁 '+name,el('span',{class:'sp'}),
  el('button',{class:'b',onclick:()=>{const inp=el('input',{type:'text'});inp.value=name;const ok=()=>{const v=inp.value.trim();if(v&&v!==name&&!folders.includes(v)){post({t:'fld-rename',old:name,name:v});folders=folders.map(z=>z===name?v:z);items.forEach(z=>{if(z.Folder===name)z.Folder=v;});}draw();};inp.onkeydown=e=>{if(e.key==='Enter')ok();if(e.key==='Escape')draw();};head.replaceChildren(inp,el('button',{class:'b pri',onclick:ok},'Zapisz'));inp.focus();inp.select();}},'Zmień nazwę'),
  el('button',{class:'b dng',onclick:()=>{if(confirm('Usunąć folder „'+name+'”? Zakładki zostaną na pasku.')){post({t:'fld-del',name:name});folders=folders.filter(z=>z!==name);items.forEach(z=>{if(z.Folder===name)z.Folder='';});draw();}}},'Usuń folder'));
  sect(name,head);});
 if(!list.children.length)list.append(el('div',{class:'empty'},'Brak zakładek.'));}
s.oninput=draw;draw();
add.onclick=()=>{const t=nt.value.trim(),u=nu.value.trim();if(!u)return;post({t:'bm-add',title:t||u,url:u,folder:nf.value});nt.value='';nu.value='';};
fadd.onclick=()=>{const v=fn.value.trim();if(!v||folders.includes(v))return;post({t:'fld-add',name:v});folders.push(v);fn.value='';draw();};
imp.onclick=()=>post({t:'bm-import'});exp.onclick=()=>post({t:'bm-export'});
window.onMsg=m=>{if(m.t==='bms'){items=m.items;folders=m.folders||folders;draw();}if(m.t==='favs')draw();};
""";
        return Render("Zakładki", s, css, body, script, data);
    }

    // ================= HISTORIA =================
    public static string HistoryPage(Settings s, Store st)
    {
        var data = new { items = st.History.Take(1500).Select(h => new { h.Title, h.Url, t = h.Time.ToString("yyyy-MM-dd HH:mm") }) };
        const string css = """
.wrap{max-width:860px;margin:0 auto;padding:34px 22px 80px}h1{margin:0 0 6px}.bar{display:flex;gap:10px;margin:16px 0}.bar input{flex:1}
h3{margin:22px 0 8px;font-size:14px;opacity:.75}.it{display:flex;align-items:center;gap:12px;padding:9px 14px;margin-bottom:6px;border-radius:14px;background:var(--panel);border:1px solid var(--edge)}
.tm{opacity:.55;font-size:12px;width:44px;flex:none}.tx{flex:1;min-width:0}.tx b{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font-weight:500}.tx small{opacity:.6;display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.empty{opacity:.6;padding:30px;text-align:center}
""";
        const string body = """<div class="wrap"><h1>Historia</h1><div class="bar"><input type="text" id="s" placeholder="Szukaj w historii"><button class="b dng" id="clr">Wyczyść historię</button></div><div id="list"></div></div>""";
        const string script = """
let items=D.items.slice();
function draw(){const f=s.value.toLowerCase();list.replaceChildren();const sh=items.filter(x=>(x.Title+' '+x.Url).toLowerCase().includes(f)).slice(0,600);
 if(!sh.length){list.append(el('div',{class:'empty'},'Brak wpisów.'));return;}let day='';
 sh.forEach(x=>{const d=x.t.slice(0,10);if(d!==day){day=d;list.append(el('h3',{},d));}
  list.append(el('div',{class:'it'},el('div',{class:'tm'},x.t.slice(11)),el('a',{class:'tx',href:x.Url},el('b',{},x.Title||x.Url),el('small',{},x.Url)),
   el('button',{class:'b',onclick:()=>{post({t:'hist-del',url:x.Url});items=items.filter(y=>y.Url!==x.Url);draw();}},'✕')));});}
s.oninput=draw;draw();
clr.onclick=()=>{if(confirm('Wyczyścić całą historię?')){post({t:'hist-clear'});items=[];draw();}};
""";
        return Render("Historia", s, css, body, script, data);
    }

    // ================= POWITANIE (pierwsze uruchomienie) =================
    public static string Welcome(Settings s)
    {
        var data = new
        {
            s,
            themes = Themes.All.Select(t => new { t.Id, t.Name, t.Sub, Grad = Themes.PageGradient(t.P1, t.P2, t.P3, t.PB) }),
            engines = Engines.All.Where(e => e.Id != "custom").Select(e => new { id = e.Id, name = e.Name }),
        };
        const string css = """
.wz{min-height:100vh;display:flex;align-items:center;justify-content:center;padding:24px}
.wiz{width:min(760px,96vw);padding:34px 36px 26px;animation:fade .6s ease both}
.step{animation:fade .45s ease both;min-height:330px}.step h2{margin:6px 0 6px;font-size:26px}.step p{opacity:.75;margin:0 0 18px;line-height:1.55}
.hero{display:flex;flex-direction:column;align-items:center;text-align:center;padding-top:10px}.hero img{width:104px;height:104px;margin-bottom:12px;filter:drop-shadow(0 10px 24px rgba(0,0,0,.35));animation:pop .8s ease both}
@keyframes pop{from{transform:scale(.6) rotate(-8deg);opacity:0}to{transform:none;opacity:1}}
.chips{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;margin-top:10px}.chip{padding:6px 14px;border-radius:999px;background:var(--field);border:1px solid var(--edge);font-size:13px}
.cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(130px,1fr));gap:12px}
.card{border-radius:16px;padding:8px;border:2px solid transparent;background:var(--panel);cursor:pointer;transition:transform .15s,border-color .15s}.card:hover{transform:translateY(-2px)}.card.sel{border-color:var(--accent)}
.prev{height:62px;border-radius:10px;margin-bottom:7px;position:relative;overflow:hidden}.prev i{position:absolute;left:8px;right:8px;top:8px;height:13px;border-radius:7px;background:rgba(255,255,255,.35)}
.prev u{position:absolute;left:8px;right:8px;bottom:8px;top:27px;border-radius:8px;background:rgba(255,255,255,.18)}
.cn{font-size:13px;font-weight:600}.cs{font-size:11px;opacity:.65}
.tabprev{display:flex;gap:4px;align-items:flex-end;height:50px;margin-bottom:6px}.tabprev i{flex:1;height:24px;background:var(--hover);opacity:.8}.tabprev i:first-child{background:var(--accent);opacity:.9}
.row{display:flex;align-items:center;justify-content:space-between;gap:18px;padding:12px 0;border-top:1px solid var(--edge)}.row .d{font-size:12px;opacity:.62;margin-top:2px}
.sw{position:relative;display:inline-block;width:46px;height:26px}.sw input{opacity:0;width:0;height:0}.sw span{position:absolute;inset:0;background:var(--field);border:1px solid var(--edge);border-radius:999px;transition:.2s;cursor:pointer}
.sw span:before{content:"";position:absolute;width:20px;height:20px;left:3px;top:2px;background:#fff;border-radius:50%;transition:.2s}.sw input:checked+span{background:var(--accent);border-color:transparent}.sw input:checked+span:before{transform:translateX(19px)}
.nav{display:flex;justify-content:space-between;align-items:center;margin-top:18px}.dots{display:flex;gap:7px}.dots i{width:8px;height:8px;border-radius:50%;background:var(--edge);transition:.25s}.dots i.on{background:var(--accent);width:22px;border-radius:6px}
.skip{opacity:.6;cursor:pointer;font-size:13px;background:none;border:none}
""";
        const string body = """<div class="wz"><div class="panel wiz"><div id="step"></div><div class="nav"><button class="skip" id="skip">Pomiń</button><div class="dots" id="dots"></div><div style="display:flex;gap:8px"><button class="b" id="back">Wstecz</button><button class="b pri" id="next">Dalej</button></div></div></div></div>""";
        const string script = """
const S=D.s;let cur=0;
function set(k,v){S[k]=v;post({t:'set',k:k,v:v});}
function pick(sel,node){document.querySelectorAll(sel).forEach(x=>x.classList.remove('sel'));node.classList.add('sel');}
function toggle(k){const i=el('input',{type:'checkbox'});i.checked=!!S[k];i.onchange=()=>set(k,i.checked);return el('label',{class:'sw'},i,el('span'));}
function row(l,d,c){return el('div',{class:'row'},el('div',{},el('div',{},l),d?el('div',{class:'d'},d):null),c);}
const steps=[
 ()=>el('div',{class:'step hero'},el('img',{src:'https://gb.internal/logo.png'}),el('h2',{},'Witaj w Glass Browser Ultimate'),el('p',{},'Szybka, szklana przeglądarka z blokerem reklam, grupami kart i tłumaczem stron. Ustawimy kilka rzeczy w minutę.'),
  el('div',{class:'chips'},['Bloker reklam','Grupy kart','Tłumacz stron','Czytnik PDF','Komunikatory','Zakładki z folderami'].map(x=>el('span',{class:'chip'},x)))),
 ()=>el('div',{class:'step'},el('h2',{},'Wybierz motyw'),el('p',{},'Zawsze możesz go zmienić w ustawieniach.'),el('div',{class:'cards'},D.themes.map(t=>{const c=el('div',{class:'card tc'+(S.Theme===t.Id?' sel':'')},el('div',{class:'prev',style:'background:'+t.Grad},el('i'),el('u')),el('div',{class:'cn'},t.Name),el('div',{class:'cs'},t.Sub));c.onclick=()=>{set('Theme',t.Id);pick('.tc',c);};return c;}))),
 ()=>{const sel=el('select');D.engines.forEach(e=>{const o=el('option',{value:e.id},e.name);if(S.Search===e.id)o.selected=true;sel.append(o);});sel.onchange=()=>set('Search',sel.value);
  const st=[['round','Okrągłe','16px'],['semi','Półkwadratowe','5px'],['classic','Klasyczne','9px 9px 0 0']];
  return el('div',{class:'step'},el('h2',{},'Wyszukiwarka i karty'),el('p',{},'Wybierz wyszukiwarkę i kształt kart.'),row('Wyszukiwarka',null,sel),
   el('div',{class:'cards',style:'margin-top:16px'},st.map(x=>{const c=el('div',{class:'card ts'+(S.TabStyle===x[0]?' sel':'')},el('div',{class:'tabprev'},[1,2,3].map(()=>el('i',{style:'border-radius:'+x[2]}))),el('div',{class:'cn'},x[1]));c.onclick=()=>{set('TabStyle',x[0]);pick('.ts',c);};return c;})));},
 ()=>el('div',{class:'step'},el('h2',{},'Prywatność'),el('p',{},'Bloker działa na poziomie sieci i nie wysyła danych na zewnątrz.'),
  row('Blokuj reklamy',null,toggle('BlockAds')),row('Blokuj trackery',null,toggle('BlockTrackers')),row('Reklamy YouTube','Pomijanie reklam w odtwarzaczu.',toggle('YoutubeAds')),row('Usuwaj parametry śledzące z adresów','utm_*, fbclid, gclid…',toggle('StripParams')),
  row('Komunikatory bez pytania o zgodę','Kamera, mikrofon i powiadomienia dla Messengera, WhatsAppa, Discorda, Teams, Meet…',toggle('AutoAllowCalls'))),
 ()=>el('div',{class:'step hero'},el('img',{src:'https://gb.internal/logo.png'}),el('h2',{},'Wszystko gotowe!'),el('p',{},'Miłego przeglądania. Ustawienia znajdziesz w menu ⋯ → Ustawienia (Ctrl+,).'))
];
function show(){const box=document.getElementById('step');box.replaceChildren(steps[cur]());
 dots.replaceChildren(...steps.map((_,i)=>el('i',{class:i===cur?'on':''})));
 back.style.visibility=cur===0?'hidden':'visible';next.textContent=cur===steps.length-1?'Zaczynamy':(cur===0?'Rozpocznij':'Dalej');}
const done=()=>post({t:'welcome-done'});
next.onclick=()=>{if(cur===steps.length-1)done();else{cur++;show();}};
back.onclick=()=>{if(cur>0){cur--;show();}};
skip.onclick=done;show();
""";
        return Render("Witaj", s, css, body, script, data);
    }
}
