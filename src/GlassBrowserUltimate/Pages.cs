using System.Text.Json;

namespace GlassBrowserUltimate;

/// <summary>Strony wewnętrzne (https://gb.internal/...): nowa karta, ustawienia, zakładki, historia.</summary>
internal static class Pages
{
    internal static Func<object>? ShortcutData;

    private const string Shell = """
<!doctype html>
<html lang="pl"><head><meta charset="utf-8"><title>%%TITLE%%</title>
<style id="tv">%%VARS%%</style>
<style>
*{box-sizing:border-box}html,body{margin:0;min-height:100%}html{scroll-behavior:smooth}
body{font-family:"Segoe UI Variable Text","Segoe UI",system-ui,sans-serif;color:var(--fg);background:var(--page);background-attachment:fixed;color-scheme:var(--scheme);animation:fade .35s ease}
@keyframes fade{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:none}}
@keyframes pagein{from{opacity:0}to{opacity:1}}
body{animation:pagein .4s ease both}
button,a,.card,.chip,.tile,.sw,select,input{transition:background-color .18s ease,border-color .18s ease,color .18s ease,box-shadow .22s ease,transform .18s ease,opacity .18s ease}
@media (prefers-reduced-motion:reduce){*,*:before,*:after{animation-duration:.01ms!important;animation-iteration-count:1!important;transition-duration:.01ms!important;scroll-behavior:auto!important}}
a{color:inherit;text-decoration:none}button,input,select,textarea{font:inherit;color:var(--fg)}
input[type=text],input[type=url],select,textarea{background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:9px 12px;outline:none;min-width:0}
input:focus,select:focus,textarea:focus{border-color:var(--accent)}
select option{color:#111}
.b{background:var(--panel);border:1px solid var(--edge);border-radius:12px;padding:8px 14px;cursor:pointer;transition:transform .12s,background .12s}
.b:hover{background:var(--hover);transform:translateY(-1px)}.b.pri{background:var(--accent);border-color:transparent;color:#fff}.b.dng{color:#ff6b7a}
.panel{background:var(--panel);border:1px solid var(--edge);border-radius:20px;backdrop-filter:blur(14px)}
.dd{position:relative;min-width:190px}.ddb{width:100%;display:flex;justify-content:space-between;align-items:center;gap:12px;background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:9px 12px;cursor:pointer;text-align:left;transition:border-color .15s,background .15s}.ddb:hover{background:var(--hover)}.dd.open .ddb{border-color:var(--accent)}
.ddc{width:7px;height:7px;border-right:2px solid currentColor;border-bottom:2px solid currentColor;transform:rotate(45deg) translateY(-2px);opacity:.7;transition:transform .2s;flex:none}.dd.open .ddc{transform:rotate(-135deg) translateY(-2px)}
.ddm{display:none;position:absolute;right:0;top:calc(100% + 6px);min-width:100%;max-height:300px;overflow:auto;z-index:60;background:var(--menu);border:1px solid var(--edge);border-radius:14px;padding:5px;box-shadow:0 16px 40px -12px rgba(0,0,0,.55)}.dd.open .ddm{display:block;animation:fade .15s ease}
.ddo{padding:8px 12px;border-radius:9px;cursor:pointer;white-space:nowrap}.ddo:hover{background:var(--hover)}.ddo.sel{background:var(--accent);color:#fff}
%%CSS%%
</style></head><body>%%BODY%%
<script>
const D=%%DATA%%;
const post=m=>window.chrome.webview.postMessage(m);
window.chrome.webview.addEventListener('message',e=>{const m=e.data;if(m.t==='css')document.getElementById('tv').textContent=m.css;if(window.onMsg)window.onMsg(m);});
const el=(tag,props,...kids)=>{const e=document.createElement(tag);for(const k in props||{}){if(k==='class')e.className=props[k];else if(k.startsWith('on'))e[k]=props[k];else e.setAttribute(k,props[k]);}for(const c of kids.flat())if(c!=null&&c!==false)e.append(c.nodeType?c:document.createTextNode(c));return e;};
function ddl(opts,value,onchange){const box=el('div',{class:'dd'});const cur=el('button',{class:'ddb',type:'button'});const menu=el('div',{class:'ddm'});
 const label=v=>(opts.find(o=>o[0]===v)||opts[0])[1];
 const setv=v=>{value=v;cur.replaceChildren(el('span',{},label(v)),el('i',{class:'ddc'}));menu.querySelectorAll('.ddo').forEach(x=>x.classList.toggle('sel',x.dataset.v===v));};
 opts.forEach(o=>{const it=el('div',{class:'ddo','data-v':o[0]},o[1]);it.onclick=e=>{e.stopPropagation();setv(o[0]);box.classList.remove('open');onchange(o[0]);};menu.append(it);});
 cur.onclick=e=>{e.stopPropagation();document.querySelectorAll('.dd.open').forEach(x=>{if(x!==box)x.classList.remove('open');});box.classList.toggle('open');};
 box.append(cur,menu);setv(value);return box;}
document.addEventListener('click',()=>document.querySelectorAll('.dd.open').forEach(x=>x.classList.remove('open')));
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
        var data = new { s.ShowClock, s.Hour12, s.ClockSeconds, s.ShowTitle, s.ShowTiles, s.ShowSearch, engine = s.SearchName, tpl = s.SearchTemplate, tiles, blocked = s.TotalBlocked, lumen = s.UiStyle == "lumen", prisma = s.UiStyle == "prisma",
            privacy = new { total = s.TotalBlocked, top = s.BlockedTop.OrderByDescending(v => v.Value).Take(3).Select(kv => new { host = kv.Key, n = kv.Value }).ToList() },
            reading = s.ReadingList.Where(x => !x.Read).Take(4).Select(x => new { x.Title, x.Url }).ToList(), engineId = s.Search, searchShape = s.SearchShape, lumenOrder = s.LumenOrder, lumenHidden = s.LumenHidden, tileOrder = s.TileOrder, animBg = s.AnimBg, utInit = s.UserTilesInit,
            userTiles = s.UserTiles.Select(x => new { x.Id, x.Title, x.Url }),
            sug = st.Bookmarks.Select(b4 => new { t = b4.Title, u = b4.Url }).Concat(st.History.Take(400).Select(h4 => new { t = h4.Title, u = h4.Url })), searchPos = s.SearchPos, clockPos = s.ClockPos,
            reminders = s.Reminders.Where(x => !x.Done).Select(x => new { x.Id, x.Text, x.At, x.Repeat }),
            bmAll = st.Bookmarks.Select(b3 => new { b3.Id, b3.Title, b3.Url, b3.Folder }), folders = st.Folders, s.ShowWidgets, widgets = s.Widgets.Select(w => new { w.Id, w.Type, w.Data, w.W, w.H }), bm = st.Bookmarks.Take(10).Select(b2 => new { t = b2.Title, u = b2.Url }) };
        const string css = """
.nt{min-height:100vh;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:22px;padding:30px}
#clock{font-size:76px;font-weight:300;letter-spacing:-1px;line-height:1}h1#title{margin:0;font-size:34px;font-weight:600;letter-spacing:.3px}h1#title span{opacity:.55;font-weight:400}.ic{position:relative;overflow:hidden}.fav{width:26px;height:26px;object-fit:contain}
#f{width:min(640px,88vw)}#q{width:100%;height:52px;border-radius:26px;padding:0 24px;font-size:16px;backdrop-filter:blur(12px)}
.tiles{display:grid;grid-template-columns:repeat(6,minmax(96px,120px));gap:14px;justify-content:center}
.tile{display:flex;flex-direction:column;align-items:center;gap:9px;padding:16px 8px;border-radius:20px;background:var(--panel);border:1px solid var(--edge);font-size:12.5px;transition:transform .15s,background .15s;animation:fade .5s ease backwards;max-width:120px}
.tile:hover{transform:translateY(-4px);background:var(--hover)}.tile.tdrag{position:fixed;z-index:80;animation:none;transition:none;box-shadow:0 30px 60px -22px rgba(0,0,0,.55);opacity:.97;cursor:grabbing}.tile.tph{opacity:.28;border-style:dashed;background:transparent;animation:none}.tile span{max-width:100%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.ic{width:44px;height:44px;border-radius:14px;display:grid;place-items:center;color:#fff;font-weight:700;font-size:18px}
.foot{display:flex;gap:10px;flex-wrap:wrap;justify-content:center;font-size:13px;opacity:.85}.foot a{padding:6px 12px;border-radius:999px;background:var(--panel);border:1px solid var(--edge)}
.stat{font-size:12.5px;opacity:.65}
.wg{display:grid;grid-template-columns:repeat(auto-fill,minmax(270px,1fr));grid-auto-rows:minmax(200px,auto);grid-auto-flow:dense;gap:14px;width:min(1100px,94vw);margin-top:6px}
.wc{background:var(--panel);border:1px solid var(--edge);border-radius:20px;padding:16px;min-height:190px;display:flex;flex-direction:column;backdrop-filter:blur(14px);animation:fade .45s ease backwards;position:relative}
.wc.w2{grid-column:span 2}@media(max-width:760px){.wc.w2{grid-column:span 1}}
.wh{display:flex;align-items:center;gap:8px;font-weight:600;font-size:14px;margin-bottom:10px}.wc.edit .wh{cursor:grab}
.wx{margin-left:auto;cursor:pointer;opacity:.6;padding:0 6px;font-size:16px;line-height:1}.wx:hover{opacity:1}
.wb{display:flex;flex-direction:column;gap:8px;flex:1;min-width:0}
.wnote{font-size:12.5px;opacity:.68}.wlink{font-size:12.5px;opacity:.75;cursor:pointer;text-decoration:underline}
.wtop{display:flex;align-items:center;gap:14px}.wico{font-size:44px;line-height:1}.wtemp{font-size:38px;font-weight:300;line-height:1}
.wdays{display:flex;gap:8px;justify-content:space-between;margin-top:6px}.wday{text-align:center;font-size:12px;flex:1;background:var(--field);border-radius:12px;padding:8px 4px}
.wnotes{flex:1;min-height:130px;resize:none;background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:10px;outline:none;line-height:1.5}
.wtd{display:flex;align-items:center;gap:8px;font-size:13.5px}.wtd.done span{text-decoration:line-through;opacity:.5}.wtd span{flex:1}.wtd .wx{margin-left:0}
.wb input[type=text]{width:100%}.wb input[type=checkbox]{accent-color:var(--accent);width:16px;height:16px}
.cal{display:grid;grid-template-columns:repeat(7,1fr);gap:3px;text-align:center;font-size:12.5px}.cal b{opacity:.55;font-weight:500}.cal span{padding:5px 0;border-radius:9px}.cal .today{background:var(--accent);color:#fff;font-weight:700}
.calh{display:flex;align-items:center;justify-content:space-between}.calh .wx{margin:0;font-size:20px}
.wbig{font-size:42px;font-weight:300}.wbm{display:flex;align-items:center;gap:9px;padding:5px 6px;border-radius:9px;font-size:13px;overflow:hidden;white-space:nowrap;text-overflow:ellipsis}.wbm:hover{background:var(--hover)}.wbm img{width:16px;height:16px;flex:none}
.wadd{align-items:center;justify-content:center;cursor:pointer;border-style:dashed;opacity:.8}.wadd:hover{opacity:1;background:var(--hover)}.wplus{font-size:34px;line-height:1}
.wres{display:flex;flex-direction:column;gap:4px}.wopt{padding:7px 10px;border-radius:9px;cursor:pointer;font-size:13px;background:var(--field)}.wopt:hover{background:var(--hover)}
.wov{overflow:auto;position:fixed;inset:0;background:rgba(0,0,0,.45);display:grid;place-items:center;z-index:100;animation:fade .2s ease}.wmodal{background:var(--menu);border:1px solid var(--edge);border-radius:22px;padding:22px;width:min(440px,92vw);display:flex;flex-direction:column;gap:10px;max-height:88vh;overflow-y:auto;overscroll-behavior:contain;scrollbar-width:thin}
.wmodal h3{margin:0 0 6px}.wtype{display:flex;align-items:center;gap:14px;padding:10px 12px;border-radius:14px;cursor:pointer;background:var(--field)}.wtype:hover{background:var(--hover)}.wti{font-size:26px}
.brc{width:92px;height:92px;border-radius:50%;background:radial-gradient(circle at 35% 30%,#fff,var(--accent));transform:scale(.6);transition:transform 4s ease-in-out;opacity:.92;box-shadow:0 0 42px var(--accent)}
.wchips{display:flex;flex-wrap:wrap;gap:6px}.wchips .chip{cursor:pointer;padding:5px 12px;border-radius:999px;background:var(--field);border:1px solid var(--edge);font-size:12.5px;transition:background .15s}.wchips .chip:hover{background:var(--hover)}.wchips .chip.on{background:var(--accent);color:#fff;border-color:transparent}
.wb input[type=range]{accent-color:var(--accent);width:100%}
.wi{background:var(--field);border:1px solid var(--edge);border-radius:10px;padding:7px 10px;color:inherit;outline:none;width:100%;box-sizing:border-box;font:inherit}.wi:focus{border-color:var(--accent)}
.cvrow{display:flex;gap:8px}.cvrow .wi:first-child{flex:1.4;min-width:0}.wcn{flex:1}.wct{opacity:.9}
.rwhen{width:100%;background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:8px 10px;outline:none;color-scheme:var(--scheme)}
.wsz{margin-left:auto;background:var(--field);border:1px solid var(--edge);border-radius:8px;padding:2px 6px;font-size:11px;color:inherit;max-width:130px;outline:none}.wghost{position:absolute;border:2px dashed var(--accent);border-radius:20px;background:color-mix(in srgb,var(--accent) 12%,transparent);pointer-events:none;z-index:50;transition:width .12s,height .12s}.wg{position:relative}.wc{overflow:hidden}.wc>.wb{flex:1;min-height:0;overflow:auto}
.wrs{position:absolute;right:6px;bottom:6px;width:20px;height:20px;cursor:nwse-resize;opacity:.65;touch-action:none}.wrs:after{content:'';position:absolute;right:4px;bottom:4px;width:9px;height:9px;border-right:2px solid currentColor;border-bottom:2px solid currentColor;border-radius:0 0 3px 0}.wrs:hover{opacity:1}
.tile{position:relative}.tedit{position:absolute;top:6px;right:8px;font-size:12px;opacity:0;transition:opacity .15s;padding:2px 6px;border-radius:8px;background:var(--hover);z-index:2}.tile:hover .tedit{opacity:.9}
.tadd .ic.plus{background:transparent;border:2px dashed var(--edge);font-size:24px;display:grid;place-items:center}.tadd{cursor:pointer;opacity:.75}.tadd:hover{opacity:1}.tlink{grid-column:1/-1;text-align:center;font-size:12px;opacity:.7;cursor:pointer;margin-top:4px}
#abg{position:fixed;inset:0;z-index:-1;pointer-events:none}
.lumen .nt{justify-content:flex-start;padding-top:10vh}
.lumen #tiles{width:min(720px,92vw);grid-template-columns:repeat(auto-fill,96px);justify-content:start;gap:20px 12px}
.lumen .tile{background:transparent;border:0;box-shadow:none;backdrop-filter:none;padding:0;width:96px}
.lumen .tile:hover{transform:none;box-shadow:none;background:transparent}
.lumen .tile .ic{width:64px;height:64px;border-radius:15px;font-size:26px;box-shadow:0 2px 8px rgba(0,0,0,.18),0 0 0 .5px rgba(0,0,0,.12);transition:transform .18s}
.lumen .tile:hover .ic{transform:scale(1.07)}
.lumen .tile span{font-size:11.5px;margin-top:6px;opacity:.9;max-width:92px}
.lumen .tadd .ic.plus{border-radius:15px}
.lsec{width:min(720px,92vw);font-size:13px;font-weight:600;opacity:.65;margin:34px 0 12px;text-align:left}
.lumen .lm{display:flex;flex-direction:column;width:min(720px,92vw);margin-top:0;gap:0}
.lumen .lc.lp{flex-direction:row;align-items:center;gap:16px;cursor:pointer;padding:16px 20px;border-radius:16px}
.lpt{display:flex;flex-direction:column;gap:4px;min-width:0}
.lrow{display:flex;gap:14px;overflow-x:auto;padding-bottom:10px;width:100%}
.lcard{flex:0 0 200px;background:var(--panel);border:1px solid var(--edge);border-radius:14px;overflow:hidden;text-decoration:none;color:inherit;transition:transform .2s,box-shadow .2s;display:flex;flex-direction:column;animation:fade .45s ease backwards}
.lcard:hover{transform:translateY(-3px);box-shadow:0 14px 28px -18px rgba(0,0,0,.5)}
.lth{height:92px;display:grid;place-items:center;font-size:30px;font-weight:300;background:var(--field)}
.ltt{padding:10px 12px 2px;font-size:13px;font-weight:500;overflow:hidden;display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical}
.lcard .sm{padding:0 12px 10px}
.lsecs{display:flex;flex-direction:column;align-items:center;width:100%}.lw{width:min(720px,92vw)}.lw .lsec{width:100%}.lw #tiles,.lw .wg{width:100%}
.prisma #clock{background:linear-gradient(120deg,var(--accent),#ff7ad9 60%,#ffc86b);-webkit-background-clip:text;background-clip:text;color:transparent;font-weight:200;font-size:96px;filter:drop-shadow(0 8px 30px color-mix(in srgb,var(--accent) 45%,transparent))}
.prisma #f{width:min(720px,90vw)}
.prisma #q{height:58px;border-radius:999px;background:var(--field);border:1px solid rgba(255,255,255,.3);backdrop-filter:blur(24px);box-shadow:0 18px 50px -22px var(--accent)}
.prisma #q:focus{box-shadow:0 0 0 3px color-mix(in srgb,var(--accent) 40%,transparent),0 24px 60px -24px var(--accent)}
.prisma .tile{border-radius:22px;backdrop-filter:blur(18px);background:linear-gradient(160deg,rgba(255,255,255,.18),rgba(255,255,255,.05));border:1px solid rgba(255,255,255,.2)}
.prisma .tile:hover{box-shadow:0 22px 44px -22px var(--accent),inset 0 1px 0 rgba(255,255,255,.25)}
.prisma .wc{border-radius:24px;background:linear-gradient(160deg,rgba(255,255,255,.16),rgba(255,255,255,.04));border:1px solid rgba(255,255,255,.18);backdrop-filter:blur(20px)}
.prisma .wc:hover{box-shadow:0 26px 56px -28px var(--accent),inset 0 1px 0 rgba(255,255,255,.22)}
.lcust{position:fixed;right:22px;bottom:22px;z-index:40;padding:9px 16px;border-radius:12px;border:1px solid var(--edge);background:var(--panel);color:inherit;cursor:pointer;font:inherit;font-size:13px;backdrop-filter:blur(14px);transition:transform .18s,box-shadow .18s;box-shadow:0 10px 26px -16px rgba(0,0,0,.6)}
.lcust:hover{transform:translateY(-2px)}
.cpan{max-width:480px}.cpan h4{margin:16px 0 6px;font-size:12px;text-transform:uppercase;letter-spacing:.7px;opacity:.6}.crow{display:flex;align-items:center;gap:10px;padding:6px 2px}.crow input[type=checkbox]{accent-color:var(--accent)}
.lm{display:grid;grid-template-columns:repeat(auto-fit,minmax(290px,1fr));gap:16px;width:min(900px,92vw);margin-top:28px}
.lc{background:var(--panel);border:1px solid var(--edge);border-radius:20px;padding:18px 20px;backdrop-filter:blur(14px);cursor:pointer;display:flex;flex-direction:column;gap:6px;transition:transform .2s,box-shadow .2s;box-shadow:inset 0 1px 0 rgba(255,255,255,.08)}
.lc:hover{transform:translateY(-3px);box-shadow:0 20px 40px -26px rgba(0,0,0,.55),inset 0 1px 0 rgba(255,255,255,.12)}
.lh{display:flex;align-items:center;gap:10px;font-size:15px}.lbig{font-size:38px;font-weight:300;letter-spacing:-.5px}
.lr{color:inherit;text-decoration:none;padding:7px 0;border-top:1px solid var(--edge);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;font-size:13.5px}.lr:first-of-type{border-top:0}.lr:hover{color:var(--accent)}
.tile{border:1px solid rgba(255,255,255,.08);box-shadow:inset 0 1px 0 rgba(255,255,255,.1)}.tile:hover{box-shadow:0 18px 36px -18px rgba(0,0,0,.55),inset 0 1px 0 rgba(255,255,255,.16)}
.tile .ic{box-shadow:0 8px 18px -10px rgba(0,0,0,.6)}
.wc{border:1px solid rgba(255,255,255,.08);box-shadow:inset 0 1px 0 rgba(255,255,255,.1),0 20px 44px -28px rgba(0,0,0,.55)}.wh{font-weight:600}
.qgrid{display:grid;grid-template-columns:repeat(auto-fill,minmax(76px,1fr));gap:10px}.qtile{display:flex;flex-direction:column;align-items:center;gap:6px;padding:10px 4px;border-radius:16px;background:var(--field);cursor:pointer;font-size:11.5px;text-align:center;overflow:hidden;transition:transform .15s,background .15s;color:inherit}.qtile:hover{transform:translateY(-3px);background:var(--hover)}.qtile span{max-width:100%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.qic{width:40px;height:40px;border-radius:13px;display:grid;place-items:center;background:var(--accent);color:#fff;font-weight:700;overflow:hidden}.qic.has{background:rgba(255,255,255,.92)}.qic img{width:62%;height:62%;object-fit:contain}
.qfold{width:44px;height:44px;border-radius:14px;background:var(--panel);border:1px solid var(--edge);display:grid;grid-template-columns:1fr 1fr;gap:3px;padding:5px;place-items:center}.qpick{max-height:46vh;overflow:auto;display:flex;flex-direction:column;gap:6px}
.pos-top .nt{justify-content:flex-start;padding-top:13vh}.pos-bottom .nt{justify-content:flex-end;padding-bottom:13vh}.pos-left #f{align-self:flex-start;margin-left:5vw}.pos-right #f{align-self:flex-end;margin-right:5vw}
.clock-left #clock{align-self:flex-start;margin-left:5vw}.clock-right #clock{align-self:flex-end;margin-right:5vw}
#f{animation:rise .7s cubic-bezier(.2,.8,.2,1) both}@keyframes rise{from{opacity:0;transform:translateY(16px) scale(.97)}to{opacity:1;transform:none}}
#q{transition:transform .25s cubic-bezier(.2,.8,.2,1),box-shadow .25s,background .25s}#q:focus{transform:translateY(-2px) scale(1.012);box-shadow:0 0 0 3px color-mix(in srgb,var(--accent) 38%,transparent),0 22px 54px -26px rgba(0,0,0,.55)}
#q::placeholder{transition:opacity .2s}#q:focus::placeholder{opacity:.35}
.lumen #clock{font-weight:200;font-size:96px}.lumen .wc{border-radius:28px;box-shadow:0 22px 54px -28px rgba(60,60,130,.45)}.lumen .tile{border-radius:24px}
#f{position:relative}#eng{position:absolute;left:20px;top:50%;transform:translateY(-50%);width:22px;height:22px;display:none;z-index:2}#eng img{width:22px;height:22px}
#sg{display:none;position:absolute;top:calc(100% + 8px);left:0;right:0;background:var(--panel);border:1px solid var(--edge);border-radius:22px;padding:6px;box-shadow:0 26px 60px -24px rgba(0,0,0,.55);backdrop-filter:blur(22px);z-index:30;animation:fade .18s ease;text-align:left}
.pos-bottom #sg{top:auto;bottom:calc(100% + 8px)}
.sgr{display:flex;align-items:center;gap:12px;padding:9px 14px;border-radius:15px;cursor:pointer;font-size:14px}.sgr.on,.sgr:hover{background:var(--hover)}
.sgi{width:22px;height:22px;border-radius:7px;display:grid;place-items:center;background:var(--accent);color:#fff;font-size:11px;font-weight:700;overflow:hidden;flex:none}.sgi.has{background:rgba(255,255,255,.92)}.sgi img{width:15px;height:15px}.sgi svg{width:15px;height:15px}
.sgt{flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sgr small{opacity:.55;font-size:12px;max-width:40%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.lumen #eng{display:block}.lumen #f{width:min(680px,88vw)}.lumen #q{border-radius:30px;height:58px;padding-left:56px;background:var(--field);border:1px solid rgba(255,255,255,.55);backdrop-filter:blur(22px);box-shadow:0 16px 46px -20px rgba(20,40,30,.5)}
.wico2{width:30px;height:30px;border-radius:10px;display:grid;place-items:center;background:linear-gradient(135deg,var(--accent),rgba(255,255,255,.22));color:#fff;flex:none}
.wc.drag{position:fixed;z-index:80;animation:none;transition:none;box-shadow:0 34px 70px -24px rgba(0,0,0,.55);cursor:grabbing;opacity:.97}.wph{opacity:.3;border-style:dashed;background:transparent;box-shadow:none;animation:none}
.wh.grab{cursor:grab;touch-action:none;user-select:none}.wgrip{opacity:.55;font-size:16px}
.cdisp{font-size:30px;font-weight:300;text-align:right;min-height:38px;overflow:hidden}.csub{font-size:12px;opacity:.6;text-align:right;min-height:16px;overflow:hidden}
.cgrid{display:grid;grid-template-columns:repeat(4,1fr);gap:6px}.ck{padding:9px 0;border-radius:12px;background:var(--field);border:1px solid var(--edge);cursor:pointer;font-size:15px;transition:background .12s,transform .08s}.ck:hover{background:var(--hover)}.ck:active{transform:scale(.95)}.ck.op{background:var(--accent);color:#fff;border-color:transparent}
.tin{width:54px;text-align:center;background:var(--field);border:1px solid var(--edge);border-radius:10px;padding:6px;outline:none}.tinputs{display:flex;gap:4px;align-items:center;justify-content:center}
.tbar{height:5px;border-radius:3px;background:var(--field);width:100%;overflow:hidden}.tbar i{display:block;height:100%;background:var(--accent);width:0;transition:width .25s linear}.mono{font-variant-numeric:tabular-nums}.wlaps{max-height:84px;overflow:auto;width:100%}
@media(max-width:760px){.tiles{grid-template-columns:repeat(3,1fr)}#clock{font-size:54px}}
""";
        const string body = """<div class="nt"><h1 id="title">Glass Browser <span>Ultimate</span></h1><div id="clock"></div><form id="f"><span id="eng"></span><input id="q" type="text" autocomplete="off" autofocus></form><div class="tiles" id="tiles"></div><div class="wg" id="wg"></div><div class="stat" id="stat"></div><div class="foot"><a href="https://gb.internal/bookmarks">Zakładki</a><a href="https://gb.internal/history">Historia</a><a href="https://gb.internal/settings">Ustawienia</a><a href="#" id="wedit">Dostosuj kafelki</a></div></div>""";
        const string script = """
function tick(){const d=new Date();let h=d.getHours(),m=String(d.getMinutes()).padStart(2,'0'),sec=String(d.getSeconds()).padStart(2,'0'),suf='';
 if(D.Hour12){suf=h>=12?' PM':' AM';h=h%12||12;}else h=String(h).padStart(2,'0');
 clock.textContent=h+':'+m+(D.ClockSeconds?':'+sec:'')+suf;}
if(D.ShowClock){tick();setInterval(tick,1000);}else clock.style.display='none';
if(!D.ShowTitle)title.style.display='none';
if(!D.ShowSearch)f.style.display='none';
if(D.searchShape&&D.searchShape!=='auto'){const R={pill:['999px','26px'],round:['16px','18px'],soft:['10px','12px'],square:['3px','6px']}[D.searchShape];if(R){const st=document.createElement('style');st.textContent='#q{border-radius:'+R[0]+'!important}#sg{border-radius:'+R[1]+'!important}';document.head.append(st);}}
q.placeholder='Szukaj w '+D.engine+' lub wpisz adres';
const ENGH={duckduckgo:'duckduckgo.com',google:'google.com',bing:'bing.com',brave:'search.brave.com',ecosia:'ecosia.org',startpage:'startpage.com',qwant:'qwant.com',yahoo:'search.yahoo.com'};
if(ENGH[D.engineId]){const im=new Image();im.onload=()=>eng.append(im);im.src='https://gb.internal/fav/'+ENGH[D.engineId]+'.png?'+Date.now();}
f.addEventListener('submit',e=>{e.preventDefault();const v=q.value.trim();if(!v)return;let u;
 if(/^https?:\/\//i.test(v))u=v;else if(/^[^\s]+\.[^\s]+$/.test(v))u='https://'+v;else u=D.tpl.replace('%s',encodeURIComponent(v));location.href=u;});
const cols=['#4f8cff','#8a5cff','#e0479e','#1fa971','#f08a24','#e5484d','#14a3c7'];
let utiles=(D.userTiles||[]).map(x=>({Id:x.Id,Title:x.Title,Url:x.Url}));
const utsave=()=>post({t:'utiles-save',items:utiles});
const hostOfU=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return u;}};
function tileDialog(t){const isNew=!t;const ov=el('div',{class:'wov',onclick:e=>{if(e.target===ov)ov.remove();}});
 const nm=el('input',{type:'text',class:'wi',placeholder:'Nazwa (np. Poczta)'}),ur=el('input',{type:'text',class:'wi',placeholder:'Adres (np. wp.pl)'});if(t){nm.value=t.Title||'';ur.value=t.Url||'';}
 const save=()=>{let u=ur.value.trim();if(!u)return;if(!/^[a-z]+:\/\//i.test(u))u='https://'+u;const title=nm.value.trim()||hostOfU(u);
  if(isNew)utiles.push({Id:'t'+Date.now(),Title:title,Url:u});else{t.Title=title;t.Url=u;}utsave();ov.remove();drawTiles();};
 ur.onkeydown=nm.onkeydown=e=>{if(e.key==='Enter')save();};
 ov.append(el('div',{class:'wmodal'},el('h3',{},isNew?'Dodaj stronę':'Edytuj stronę'),nm,ur,
  el('div',{style:'display:flex;gap:8px;justify-content:flex-end;flex-wrap:wrap'},!isNew?el('button',{class:'b',onclick:()=>{utiles=utiles.filter(x=>x!==t);utsave();ov.remove();drawTiles();}},'Usuń'):null,el('button',{class:'b',onclick:()=>ov.remove()},'Anuluj'),el('button',{class:'b pri',onclick:save},'Zapisz'))));
 document.body.append(ov);nm.focus();}
function drawTiles(){tiles.replaceChildren();if(!D.ShowTiles)return;
 utiles.forEach((t,i)=>{const host=hostOfU(t.Url);
  const ic=el('div',{class:'ic',style:'background:'+cols[(host.charCodeAt(0)+host.length)%cols.length]},(t.Title||host).charAt(0).toUpperCase());
  const img=new Image();img.className='fav';img.onload=()=>{ic.style.background='rgba(255,255,255,.92)';ic.textContent='';ic.append(img);};img.src='https://gb.internal/fav/'+host+'.png?'+Date.now();
  const ed=el('span',{class:'tedit',title:'Edytuj nazwę i adres',onclick:e=>{e.preventDefault();e.stopPropagation();tileDialog(t);}},'✎');
  tiles.append(el('a',{class:'tile',href:t.Url,'data-id':t.Id,draggable:'false',ondragstart:e=>e.preventDefault(),style:'animation-delay:'+(i*40)+'ms'},ed,ic,el('span',{},t.Title||host)));});
 tiles.append(el('div',{class:'tile tadd',onclick:()=>tileDialog(null),title:'Dodaj własną stronę'},el('div',{class:'ic plus'},'+'),el('span',{},'Dodaj stronę')));
 if(!utiles.length&&D.tiles&&D.tiles.length)tiles.append(el('a',{class:'tlink',onclick:()=>{utiles=D.tiles.slice(0,8).map((x,i)=>({Id:'i'+Date.now()+i,Title:x.t||hostOfU(x.u),Url:x.u}));utsave();drawTiles();}},'Wstaw najczęściej odwiedzane'));}
function startBg(kind){if(!kind||kind==='none')return;
 const cv=document.createElement('canvas');cv.id='abg';document.body.prepend(cv);const ctx=cv.getContext('2d');let W=0,H=0;const dpr=Math.min(devicePixelRatio||1,1.5);
 const rs=()=>{W=innerWidth;H=innerHeight;cv.width=W*dpr;cv.height=H*dpr;cv.style.width=W+'px';cv.style.height=H+'px';ctx.setTransform(dpr,0,0,dpr,0,0);};rs();addEventListener('resize',rs);
 const acc=(getComputedStyle(document.body).getPropertyValue('--accent')||'#7C83FF').trim();const R=(a,b)=>a+Math.random()*(b-a);
 const N={bubbles:24,stars:150,snow:120,rain:140,fireflies:45,aurora:5,waves:3}[kind]||0;
 const mk=()=>{switch(kind){
  case 'bubbles':return{x:R(0,W),y:R(0,H),r:R(8,46),v:R(.25,.9),ph:R(0,6.28),sw:R(.2,.8)};
  case 'stars':return{x:R(0,W),y:R(0,H),r:R(.4,1.6),ph:R(0,6.28),sp:R(.4,1.6)};
  case 'snow':return{x:R(0,W),y:R(0,H),r:R(1,3.4),v:R(.4,1.3),ph:R(0,6.28),sw:R(.2,.9)};
  case 'rain':return{x:R(0,W),y:R(0,H),l:R(10,24),v:R(8,15)};
  case 'fireflies':return{x:R(0,W),y:R(0,H),r:R(1.5,3.2),a:R(0,6.28),v:R(.15,.5),ph:R(0,6.28)};
  case 'aurora':return{x:R(0,W),y:R(0,H),r:R(Math.max(W,H)*.25,Math.max(W,H)*.45),a:R(0,6.28),v:R(.05,.18),h:R(0,360)};
  default:return{ph:R(0,6.28),amp:R(18,48),y:H*(.62+Math.random()*.3),sp:R(.5,1.4)};}};
 const items=Array.from({length:N},mk);let shoot=null;
 const frame=(t,dt)=>{ctx.clearRect(0,0,W,H);
  if(kind==='aurora'){ctx.globalCompositeOperation='screen';items.forEach(b=>{b.a+=b.v*.01*dt;b.x+=Math.cos(b.a)*.5*dt;b.y+=Math.sin(b.a*1.3)*.4*dt;const h=(b.h+t/90)%360,g=ctx.createRadialGradient(b.x,b.y,0,b.x,b.y,b.r);g.addColorStop(0,'hsla('+h+',85%,62%,.32)');g.addColorStop(1,'hsla('+h+',85%,62%,0)');ctx.fillStyle=g;ctx.fillRect(0,0,W,H);});ctx.globalCompositeOperation='source-over';return;}
  if(kind==='waves'){items.forEach((w,i)=>{ctx.beginPath();ctx.moveTo(0,H);for(let x=0;x<=W;x+=12)ctx.lineTo(x,w.y+Math.sin(x/(140+i*50)+t/1000*w.sp+w.ph)*w.amp);ctx.lineTo(W,H);ctx.closePath();ctx.globalAlpha=.10+i*.05;ctx.fillStyle=acc;ctx.fill();ctx.globalAlpha=1;});return;}
  items.forEach(p=>{
   if(kind==='bubbles'){p.y-=p.v*dt;p.x+=Math.sin(t/1200*p.sw+p.ph)*.4;if(p.y<-60){p.y=H+60;p.x=R(0,W);}
    const g=ctx.createRadialGradient(p.x-p.r*.3,p.y-p.r*.3,p.r*.1,p.x,p.y,p.r);g.addColorStop(0,'rgba(255,255,255,.32)');g.addColorStop(1,'rgba(255,255,255,.04)');ctx.fillStyle=g;ctx.beginPath();ctx.arc(p.x,p.y,p.r,0,6.283);ctx.fill();
    ctx.strokeStyle='rgba(255,255,255,.35)';ctx.lineWidth=1.2;ctx.stroke();ctx.fillStyle='rgba(255,255,255,.5)';ctx.beginPath();ctx.ellipse(p.x-p.r*.35,p.y-p.r*.4,p.r*.18,p.r*.1,-.6,0,6.283);ctx.fill();}
   else if(kind==='stars'){const a=.35+.65*Math.abs(Math.sin(t/1000*p.sp+p.ph));ctx.fillStyle='rgba(255,255,255,'+a+')';ctx.beginPath();ctx.arc(p.x,p.y,p.r,0,6.283);ctx.fill();}
   else if(kind==='snow'){p.y+=p.v*dt;p.x+=Math.sin(t/1000*p.sw+p.ph)*.6;if(p.y>H+6){p.y=-6;p.x=R(0,W);}ctx.fillStyle='rgba(255,255,255,.85)';ctx.beginPath();ctx.arc(p.x,p.y,p.r,0,6.283);ctx.fill();}
   else if(kind==='rain'){p.y+=p.v*dt;p.x-=p.v*.12*dt;if(p.y>H){p.y=-20;p.x=R(0,W+80);}ctx.strokeStyle='rgba(200,220,255,.4)';ctx.lineWidth=1;ctx.beginPath();ctx.moveTo(p.x,p.y);ctx.lineTo(p.x+p.l*.12,p.y-p.l);ctx.stroke();}
   else if(kind==='fireflies'){p.a+=R(-.06,.06);p.x+=Math.cos(p.a)*p.v*dt;p.y+=Math.sin(p.a)*p.v*dt;if(p.x<-10)p.x=W+10;if(p.x>W+10)p.x=-10;if(p.y<-10)p.y=H+10;if(p.y>H+10)p.y=-10;
    const a=.3+.7*Math.abs(Math.sin(t/900+p.ph)),g=ctx.createRadialGradient(p.x,p.y,0,p.x,p.y,p.r*6);g.addColorStop(0,'rgba(255,240,150,'+a+')');g.addColorStop(1,'rgba(255,240,150,0)');ctx.fillStyle=g;ctx.beginPath();ctx.arc(p.x,p.y,p.r*6,0,6.283);ctx.fill();}});
  if(kind==='stars'){if(!shoot&&Math.random()<.004)shoot={x:R(0,W*.8),y:R(0,H*.4),l:0};if(shoot){shoot.l+=14*dt;ctx.strokeStyle='rgba(255,255,255,'+Math.max(0,1-shoot.l/160)+')';ctx.lineWidth=1.6;ctx.beginPath();ctx.moveTo(shoot.x+shoot.l,shoot.y+shoot.l*.55);ctx.lineTo(shoot.x+shoot.l-60,shoot.y+shoot.l*.55-33);ctx.stroke();if(shoot.l>170)shoot=null;}}};
 let last=0;const loop=t=>{requestAnimationFrame(loop);if(document.hidden||t-last<32)return;const dt=Math.min(3,(t-last)/16.7);last=t;frame(t,dt);};requestAnimationFrame(loop);}
function sortable(wrap,keyOf,done){
 wrap.addEventListener('pointerdown',e=>{const card=e.target.closest('.tile');if(!card||card.classList.contains('tadd')||e.target.closest('.tedit')||e.button!==0)return;
  const sx=e.clientX,sy=e.clientY,id=e.pointerId;let drag=false,ph=null;
  const list=()=>[...wrap.children].filter(c=>c.classList.contains('tile')&&!c.classList.contains('tadd')&&c!==card&&c!==ph);
  const start=()=>{drag=true;const r=card.getBoundingClientRect();ph=document.createElement('div');ph.className='tile tph';ph.style.height=r.height+'px';card.after(ph);
   card.classList.add('tdrag');card.style.width=r.width+'px';card.style.height=r.height+'px';card.style.left=r.left+'px';card.style.top=r.top+'px';try{wrap.setPointerCapture(id);}catch(x){}};
  const move=ev=>{if(!drag){if(Math.abs(ev.clientX-sx)+Math.abs(ev.clientY-sy)<8)return;start();}
   card.style.transform='translate('+(ev.clientX-sx)+'px,'+(ev.clientY-sy)+'px)';
   const items=list();let target=null;for(const o of items){const b=o.getBoundingClientRect();if(ev.clientX>b.left&&ev.clientX<b.right&&ev.clientY>b.top&&ev.clientY<b.bottom){target=o;break;}}
   if(!target)return;const before=items.map(o=>[o,o.getBoundingClientRect()]);
   const after=(target.compareDocumentPosition(ph)&Node.DOCUMENT_POSITION_FOLLOWING)!==0;wrap.insertBefore(ph,after?target:target.nextSibling);
   before.forEach(p=>{const o=p[0],a=p[1],b=o.getBoundingClientRect(),dx=a.left-b.left,dy=a.top-b.top;if(dx||dy){o.style.transition='none';o.style.transform='translate('+dx+'px,'+dy+'px)';requestAnimationFrame(()=>{o.style.transition='transform .26s cubic-bezier(.2,.8,.2,1)';o.style.transform='';});}});};
  const up=()=>{wrap.removeEventListener('pointermove',move);wrap.removeEventListener('pointerup',up);wrap.removeEventListener('pointercancel',up);
   if(!drag)return;try{wrap.releasePointerCapture(id);}catch(x){}
   ph.replaceWith(card);card.classList.remove('tdrag');card.style.cssText='';
   const stop=ce=>{ce.preventDefault();ce.stopPropagation();};card.addEventListener('click',stop,{once:true,capture:true});setTimeout(()=>card.removeEventListener('click',stop,true),80);
   done([...wrap.children].filter(c=>c.classList.contains('tile')&&!c.classList.contains('tadd')).map(keyOf));};
  wrap.addEventListener('pointermove',move);wrap.addEventListener('pointerup',up);wrap.addEventListener('pointercancel',up);});}
function svgi(d){const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('fill','none');s.setAttribute('stroke','currentColor');s.setAttribute('stroke-width','2');s.setAttribute('stroke-linecap','round');s.setAttribute('stroke-linejoin','round');const p=document.createElementNS(ns,'path');p.setAttribute('d',d);s.append(p);return s;}
if(!D.utInit&&!utiles.length&&D.tiles&&D.tiles.length){utiles=D.tiles.slice(0,8).map((x,i)=>({Id:'i'+i,Title:x.t||hostOfU(x.u),Url:x.u}));utsave();}
drawTiles();
sortable(tiles,c=>c.dataset.id,keys=>{utiles.sort((a,b)=>keys.indexOf(a.Id)-keys.indexOf(b.Id));utsave();});
startBg(D.animBg);
function lumenCustomize(){
 const ov=el('div',{class:'wov',onclick:e=>{if(e.target===ov)done();}});
 const NAMES={favorites:'Ulubione',privacy:'Raport prywatności',reading:'Lista czytelnicza',widgets:'Kafelki (widżety)'};
 let order=(D.lumenOrder||[]).slice(),hid=(D.lumenHidden||[]).slice();
 const put=(sk,dk,v)=>{D[dk]=v;post({t:'set',k:sk,v:v});};
 const done=()=>{ov.remove();location.reload();};
 const chk=(label,k)=>{const c=el('input',{type:'checkbox'});c.checked=!!D[k];c.onchange=()=>put(k,k,c.checked);return el('label',{class:'crow'},c,el('span',{},label));};
 const sel=(label,sk,dk,opts)=>{const s=el('select',{class:'wi',onchange:()=>put(sk,dk,s.value)},opts.map(o=>el('option',{value:o[0]},o[1])));s.value=D[dk]||opts[0][0];return el('div',{class:'crow'},el('span',{style:'flex:1'},label),el('div',{style:'width:190px'},s));};
 const list=el('div');
 const redraw=()=>{list.replaceChildren(...order.map(k=>{const c=el('input',{type:'checkbox'});c.checked=!hid.includes(k);
  c.onchange=()=>{hid=c.checked?hid.filter(x=>x!==k):hid.concat([k]);D.lumenHidden=hid;post({t:'set',k:'LumenHidden',v:hid});};
  const mv=d=>{const a=order.indexOf(k),b=a+d;if(b<0||b>=order.length)return;const t=order[a];order[a]=order[b];order[b]=t;D.lumenOrder=order;post({t:'set',k:'LumenOrder',v:order});redraw();};
  return el('div',{class:'crow'},c,el('span',{style:'flex:1'},NAMES[k]),el('button',{class:'b sm',onclick:()=>mv(-1)},'▲'),el('button',{class:'b sm',onclick:()=>mv(1)},'▼'));}));};
 redraw();
 ov.append(el('div',{class:'wmodal cpan'},el('h3',{},'Dostosuj stronę startową'),
  el('h4',{},'Sekcje – widoczność i kolejność'),list,
  el('h4',{},'Wyszukiwanie'),chk('Pokaż pole wyszukiwania','ShowSearch'),
  sel('Położenie pola','SearchPos','searchPos',[['center','Środek'],['top','Góra'],['bottom','Dół'],['left','Lewo'],['right','Prawo']]),
  sel('Kształt pola','SearchShape','searchShape',[['auto','Automatyczny'],['pill','Kapsuła'],['round','Zaokrąglony'],['soft','Łagodny'],['square','Prosty']]),
  el('h4',{},'Wygląd'),chk('Pokaż zegar','ShowClock'),chk('Pokaż tytuł','ShowTitle'),chk('Pokaż kafelki (widżety)','ShowWidgets'),
  sel('Animowane tło','AnimBg','animBg',[['none','Brak'],['aurora','Zorza'],['bubbles','Bąbelki'],['stars','Gwiazdy'],['snow','Śnieg'],['rain','Deszcz'],['waves','Fale'],['fireflies','Świetliki']]),
  el('div',{style:'display:flex;gap:8px;justify-content:flex-end;margin-top:14px'},el('button',{class:'b pri',onclick:done},'Gotowe'))));
 document.body.append(ov);}
setTimeout(()=>{if(!D.lumen)return;WI.readlist='M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01';
 const sec=t=>el('div',{class:'lsec'},t);
 const host=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return u;}};
 const p=D.privacy||{total:0,top:[]},r=D.reading||[];
 const note=p.total?('Zablokowano '+p.total.toLocaleString('pl-PL')+' elementów śledzących i reklam.'):'Blokowanie śledzenia jest włączone.';
 const build={
  favorites:()=>el('div',{class:'lw'},sec('Ulubione'),tiles),
  privacy:()=>el('div',{class:'lw'},sec('Raport prywatności'),el('div',{class:'lc lp',onclick:()=>{location.href='https://gb.internal/privacy';}},wIcon('blocker'),el('div',{class:'lpt'},el('b',{},note),el('div',{class:'sm'},(p.top&&p.top.length)?'Najczęściej: '+p.top.map(t=>t.host).join(', '):'Przeglądaj strony, a tutaj zobaczysz, co zablokowano.')))),
  reading:()=>el('div',{class:'lw'},sec('Lista czytelnicza'),el('div',{class:'lrow'},...(r.length?r.map(x=>el('a',{class:'lcard',href:x.Url},el('div',{class:'lth'},(host(x.Url)||'?').charAt(0).toUpperCase()),el('div',{class:'ltt'},x.Title||x.Url),el('div',{class:'sm'},host(x.Url)))):[el('div',{class:'sm'},'Pusta. Dodasz strony ikoną listy na pasku narzędzi.')]))),
  widgets:()=>D.ShowWidgets?el('div',{class:'lw'},sec('Kafelki'),wg):null};
 const hidden=D.lumenHidden||[];
 const secs=el('div',{class:'lsecs'});
 (D.lumenOrder||['favorites','privacy','reading','widgets']).forEach(k=>{if(hidden.includes(k)||!build[k])return;const n=build[k]();if(n)secs.append(n);});
 document.getElementById('stat').before(secs);
 if(hidden.includes('favorites'))tiles.style.display='none';
 if(hidden.includes('widgets')||!D.ShowWidgets)wg.style.display='none';
 document.body.append(el('button',{class:'lcust',onclick:lumenCustomize},'⚙ Dostosuj stronę'));
},0);
const sg=el('div',{id:'sg'});f.append(sg);let sgItems=[],sgI=-1;
const sgHost=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return u;}};
const sgDraw=()=>{sg.replaceChildren();if(!sgItems.length){sg.style.display='none';return;}sg.style.display='block';
 sgItems.forEach((it,i)=>{const row=el('div',{class:'sgr'+(i===sgI?' on':''),onmousedown:e=>{e.preventDefault();if(it.k==='s')f.requestSubmit();else location.href=it.u;}});
  const ic=el('div',{class:'sgi'});
  if(it.k==='s')ic.append(svgi('M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14z M21 21l-4.3-4.3'));
  else{const h=sgHost(it.u);ic.textContent=(h||'?').charAt(0).toUpperCase();const im=new Image();im.onload=()=>{ic.textContent='';ic.classList.add('has');ic.append(im);};im.src='https://gb.internal/fav/'+h+'.png';}
  row.append(ic,el('span',{class:'sgt'},it.t),it.k==='s'?null:el('small',{},sgHost(it.u)));sg.append(row);});};
q.addEventListener('input',()=>{const v=q.value.trim().toLowerCase();sgI=-1;if(!v){sgItems=[];sgDraw();return;}
 const tk=v.split(/\s+/),seen=new Set(),out=[{k:'s',t:'Szukaj: '+q.value.trim(),u:''}];
 for(const x of D.sug){if(out.length>=7)break;const hay=((x.t||'')+' '+x.u).toLowerCase();if(tk.every(t=>hay.includes(t))){const key=x.u.replace(/\/$/,'');if(!seen.has(key)){seen.add(key);out.push({k:'u',t:x.t||sgHost(x.u),u:x.u});}}}
 sgItems=out;sgDraw();});
q.addEventListener('keydown',e=>{if(!sgItems.length)return;
 if(e.key==='ArrowDown'){e.preventDefault();sgI=(sgI+1)%sgItems.length;sgDraw();}
 else if(e.key==='ArrowUp'){e.preventDefault();sgI=(sgI-1+sgItems.length)%sgItems.length;sgDraw();}
 else if(e.key==='Enter'&&sgI>0){e.preventDefault();location.href=sgItems[sgI].u;}
 else if(e.key==='Escape'){sgItems=[];sgDraw();}});
q.addEventListener('blur',()=>setTimeout(()=>{sgItems=[];sgDraw();},150));
window.onMsg=m=>{if(m.t==='favs')drawTiles();if(m.t==='rem'){reminders=m.items;if(window.__remDraw)window.__remDraw();}};
if(D.blocked>0)stat.textContent='Zablokowano łącznie '+D.blocked.toLocaleString('pl-PL')+' reklam i trackerów';
if(D.lumen)document.body.classList.add('lumen');
if(D.prisma)document.body.classList.add('prisma');
document.body.classList.add('pos-'+D.searchPos,'clock-'+D.clockPos);
const WT={weather:['Pogoda'],notes:['Notatki'],todo:['Zadania'],calendar:['Kalendarz'],blocker:['Ochrona'],bookmarks:['Zakładki'],breathing:['Oddech'],sounds:['Dźwięki relaksu'],focus:['Skupienie'],calculator:['Kalkulator'],stopwatch:['Stoper'],timer:['Minutnik']};
const WDESC={weather:'Aktualna pogoda i prognoza na 5 dni',notes:'Szybkie notatki, zapisywane automatycznie',todo:'Lista zadań do odhaczania',calendar:'Kalendarz miesięczny',blocker:'Ile reklam i trackerów zablokowano',bookmarks:'Twoje zakładki pod ręką',breathing:'Spokojne ćwiczenie oddechowe',sounds:'Deszcz, morze i szumy do skupienia',focus:'Licznik pracy i przerw (25/5 minut)',calculator:'Kalkulator z działaniami i nawiasami',stopwatch:'Stoper z okrążeniami (działa też po zamknięciu karty)',timer:'Minutnik na dowolny czas (np. 1 h 30 min)'};
let widgets=D.widgets.map(w=>({Id:w.Id,Type:w.Type,Data:w.Data||'',W:w.W||1,H:w.H||1})),editing=false,dragId=null;
let reminders=(D.reminders||[]).slice();
const wsave=()=>post({t:'w-save',widgets:widgets});
const wdata=w=>{try{return JSON.parse(w.Data||'{}');}catch(e){return {};}};
const wput=(w,o)=>{w.Data=JSON.stringify(o);wsave();};
const WMO=c=>c===0?['☀️','Bezchmurnie']:c===1?['🌤️','Prawie bezchmurnie']:c===2?['⛅','Częściowe zachmurzenie']:c===3?['☁️','Pochmurno']:(c===45||c===48)?['🌫️','Mgła']:(c>=51&&c<=57)?['🌦️','Mżawka']:(c>=61&&c<=67)?['🌧️','Deszcz']:(c>=71&&c<=77)?['❄️','Śnieg']:(c>=80&&c<=82)?['🌦️','Przelotny deszcz']:(c>=85&&c<=86)?['🌨️','Przelotny śnieg']:(c>=95)?['⛈️','Burza']:['🌡️','—'];
function wWeather(w){const box=el('div',{class:'wb'});let d=wdata(w);
 const search=()=>{const inp=el('input',{type:'text',placeholder:'Wpisz miasto…'});const res=el('div',{class:'wres'});
  const go=async()=>{const q=inp.value.trim();if(!q)return;res.textContent='Szukam…';try{const r=await fetch('https://geocoding-api.open-meteo.com/v1/search?name='+encodeURIComponent(q)+'&count=5&language=pl&format=json');const j=await r.json();res.replaceChildren();
   (j.results||[]).forEach(x=>{const nm=x.name+(x.admin1?', '+x.admin1:'');res.append(el('div',{class:'wopt',onclick:()=>{d={city:nm,lat:x.latitude,lon:x.longitude};wput(w,d);show();}},nm+' · '+(x.country||'')));});
   if(!res.children.length)res.textContent='Nie znaleziono.';}catch(e){res.textContent='Brak połączenia z internetem.';}};
  inp.onkeydown=e=>{if(e.key==='Enter')go();};
  box.replaceChildren(el('div',{class:'wnote'},'Wybierz miasto, aby zobaczyć pogodę.'),inp,el('button',{class:'b',onclick:go},'Szukaj'),res);};
 const show=async()=>{if(!d.lat){search();return;}box.replaceChildren(el('div',{class:'wnote'},'Ładowanie…'));
  try{const r=await fetch('https://api.open-meteo.com/v1/forecast?latitude='+d.lat+'&longitude='+d.lon+'&current=temperature_2m,apparent_temperature,weather_code,wind_speed_10m,relative_humidity_2m&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5');
   const j=await r.json();const c=j.current,k=WMO(c.weather_code);const days=['nd','pn','wt','śr','cz','pt','sb'];
   box.replaceChildren(el('div',{class:'wtop'},el('div',{class:'wico'},k[0]),el('div',{},el('div',{class:'wtemp'},Math.round(c.temperature_2m)+'°'),el('div',{class:'wnote'},k[1]))),
    el('div',{class:'wnote'},d.city+' · odczuwalna '+Math.round(c.apparent_temperature)+'° · wiatr '+Math.round(c.wind_speed_10m)+' km/h · wilgotność '+c.relative_humidity_2m+'%'),
    el('div',{class:'wdays'},j.daily.time.map((t,i)=>el('div',{class:'wday'},el('div',{},days[new Date(t).getDay()]),el('div',{},WMO(j.daily.weather_code[i])[0]),el('div',{class:'wnote'},Math.round(j.daily.temperature_2m_max[i])+'°/'+Math.round(j.daily.temperature_2m_min[i])+'°')))),
    el('a',{class:'wlink',onclick:()=>{d={};wput(w,d);show();}},'Zmień miasto'));}
  catch(e){box.replaceChildren(el('div',{class:'wnote'},'Nie udało się pobrać pogody (brak połączenia?).'),el('a',{class:'wlink',onclick:show},'Spróbuj ponownie'));}};
 show();return box;}
function wNotes(w){const d=wdata(w);const t=el('textarea',{class:'wnotes',placeholder:'Zapisz tutaj notatki…'});t.value=d.text||'';let tm;t.oninput=()=>{clearTimeout(tm);tm=setTimeout(()=>wput(w,{text:t.value}),500);};return t;}
function wTodo(w){const d=wdata(w);let items=d.items||[];const box=el('div',{class:'wb'});const save=()=>wput(w,{items:items});
 const draw=()=>{box.replaceChildren();const inp=el('input',{type:'text',placeholder:'Dodaj zadanie i naciśnij Enter'});inp.onkeydown=e=>{if(e.key==='Enter'&&inp.value.trim()){items.unshift({t:inp.value.trim(),d:false});save();draw();}};box.append(inp);
  items.forEach((it,i)=>{const cb=el('input',{type:'checkbox'});cb.checked=it.d;cb.onchange=()=>{it.d=cb.checked;save();draw();};box.append(el('div',{class:'wtd'+(it.d?' done':'')},cb,el('span',{},it.t),el('a',{class:'wx',onclick:()=>{items.splice(i,1);save();draw();}},'×')));});
  if(!items.length)box.append(el('div',{class:'wnote'},'Brak zadań.'));};draw();return box;}
function wCal(){const box=el('div',{class:'wb'});let m=new Date();m=new Date(m.getFullYear(),m.getMonth(),1);
 const names=['Styczeń','Luty','Marzec','Kwiecień','Maj','Czerwiec','Lipiec','Sierpień','Wrzesień','Październik','Listopad','Grudzień'];
 const draw=()=>{const y=m.getFullYear(),mo=m.getMonth(),first=(new Date(y,mo,1).getDay()+6)%7,days=new Date(y,mo+1,0).getDate(),today=new Date();
  const grid=el('div',{class:'cal'});['Pn','Wt','Śr','Cz','Pt','So','Nd'].forEach(x=>grid.append(el('b',{},x)));for(let i=0;i<first;i++)grid.append(el('span'));
  for(let d=1;d<=days;d++){const isT=d===today.getDate()&&mo===today.getMonth()&&y===today.getFullYear();grid.append(el('span',{class:isT?'today':''},d));}
  box.replaceChildren(el('div',{class:'calh'},el('a',{class:'wx',onclick:()=>{m=new Date(y,mo-1,1);draw();}},'‹'),el('b',{},names[mo]+' '+y),el('a',{class:'wx',onclick:()=>{m=new Date(y,mo+1,1);draw();}},'›')),grid);};draw();return box;}
function wBlock(){return el('div',{class:'wb'},el('div',{class:'wbig'},(D.blocked||0).toLocaleString('pl-PL')),el('div',{class:'wnote'},'zablokowanych reklam i trackerów'),el('a',{class:'wlink',href:'https://gb.internal/settings#bloker'},'Ustawienia blokera'));}
function wBm(){const box=el('div',{class:'wb'});if(!D.bm.length)box.append(el('div',{class:'wnote'},'Nie masz jeszcze zakładek. Dodasz je gwiazdką w pasku adresu.'));
 D.bm.forEach(b=>{let h='';try{h=new URL(b.u).hostname.replace(/^www\./,'');}catch(e){}const img=new Image();img.src='https://gb.internal/fav/'+h+'.png?'+Date.now();img.onerror=()=>img.remove();box.append(el('a',{class:'wbm',href:b.u},img,b.t||b.u));});return box;}
function wBreath(){const box=el('div',{class:'wb',style:'align-items:center;justify-content:center;text-align:center'});const c=el('div',{class:'brc'});const t=el('div',{class:'wnote'},'Naciśnij Start (4 s wdech, 6 s wydech).');let tm=null,on=false;
 const stop=()=>{on=false;clearInterval(tm);c.style.transitionDuration='1s';c.style.transform='scale(.6)';t.textContent='Naciśnij Start (4 s wdech, 6 s wydech).';b.textContent='Start';};
 const cycle=()=>{c.style.transitionDuration='4s';c.style.transform='scale(1)';t.textContent='Wdech…';setTimeout(()=>{if(!on)return;c.style.transitionDuration='6s';c.style.transform='scale(.6)';t.textContent='Wydech…';},4000);};
 const b=el('button',{class:'b pri',onclick:()=>{if(on){stop();return;}on=true;b.textContent='Stop';cycle();tm=setInterval(cycle,10000);}},'Start');
 box.append(c,t,b);return box;}
function wSounds(){const box=el('div',{class:'wb'});let ctx=null,src=null,cur='',gain=null;const vol=el('input',{type:'range',min:'0',max:'100',value:'40'});
 const mk=type=>{const n=ctx.sampleRate*4,buf=ctx.createBuffer(1,n,ctx.sampleRate),d=buf.getChannelData(0);let b0=0,b1=0,b2=0,b3=0,b4=0,b5=0,b6=0,last=0;
  for(let i=0;i<n;i++){const w=Math.random()*2-1;
   if(type==='pink'){b0=.99886*b0+w*.0555179;b1=.99332*b1+w*.0750759;b2=.969*b2+w*.153852;b3=.8665*b3+w*.3104856;b4=.55*b4+w*.5329522;b5=-.7616*b5-w*.016898;d[i]=(b0+b1+b2+b3+b4+b5+b6+w*.5362)*.11;b6=w*.115926;}
   else if(type==='brown'){last=(last+.02*w)/1.02;d[i]=last*3.5;}else d[i]=w*.5;}
  const s=ctx.createBufferSource();s.buffer=buf;s.loop=true;return s;};
 const stop=()=>{if(src){try{src.stop();}catch(e){}src=null;}cur='';};
 const play=type=>{stop();ctx=ctx||new (window.AudioContext||window.webkitAudioContext)();if(ctx.state==='suspended')ctx.resume();gain=ctx.createGain();gain.gain.value=vol.value/100;
  const s=mk(type==='rain'?'white':type==='sea'?'brown':type);let node=s;
  if(type==='rain'){const hp=ctx.createBiquadFilter();hp.type='highpass';hp.frequency.value=900;const lp=ctx.createBiquadFilter();lp.type='lowpass';lp.frequency.value=7000;s.connect(hp);hp.connect(lp);node=lp;}
  node.connect(gain);gain.connect(ctx.destination);s.start();src=s;cur=type;draw();};
 vol.oninput=()=>{if(gain)gain.gain.value=vol.value/100;};
 const T=[['rain','Deszcz'],['sea','Morze'],['pink','Różowy szum'],['white','Biały szum'],['brown','Brązowy szum']];
 const draw=()=>{box.replaceChildren(el('div',{class:'wchips'},T.map(x=>el('span',{class:'chip'+(cur===x[0]?' on':''),onclick:()=>{if(cur===x[0]){stop();draw();}else play(x[0]);}},x[1]))),el('div',{class:'wnote'},cur?'Gra: '+T.find(x=>x[0]===cur)[1]:'Wybierz dźwięk, aby zacząć.'),vol);};
 draw();return box;}
function wFocus(){const box=el('div',{class:'wb',style:'align-items:center;justify-content:center;text-align:center'});let work=true,left=1500,tm=null;
 const lbl=el('div',{class:'wnote'}),big=el('div',{class:'wbig'}),b=el('button',{class:'b pri'},'Start'),r=el('button',{class:'b'},'Reset');
 const fmt=s=>String(Math.floor(s/60)).padStart(2,'0')+':'+String(s%60).padStart(2,'0');
 const draw=()=>{big.textContent=fmt(left);lbl.textContent=work?'Skupienie (25 min)':'Przerwa (5 min)';b.textContent=tm?'Pauza':'Start';};
 const beep=()=>{try{const c=new (window.AudioContext||window.webkitAudioContext)();const o=c.createOscillator(),g=c.createGain();o.frequency.value=660;g.gain.value=.15;o.connect(g);g.connect(c.destination);o.start();setTimeout(()=>{o.stop();c.close();},500);}catch(e){}};
 b.onclick=()=>{if(tm){clearInterval(tm);tm=null;}else{tm=setInterval(()=>{left--;if(left<=0){beep();work=!work;left=(work?25:5)*60;}draw();},1000);}draw();};
 r.onclick=()=>{clearInterval(tm);tm=null;work=true;left=1500;draw();};
 draw();box.append(lbl,big,el('div',{style:'display:flex;gap:8px'},b,r));return box;}
const WI={weather:'M17.5 19H9a7 7 0 1 1 6.71-9h1.79a4.5 4.5 0 1 1 0 9Z',notes:'M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z M14 3v6h6 M8 13h8 M8 17h5',todo:'M9 11l3 3L22 4 M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11',calendar:'M8 2v4 M16 2v4 M3 10h18 M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z',blocker:'M12 3L20 6V12C20 16.5 16.5 19.8 12 21C7.5 19.8 4 16.5 4 12V6Z',bookmarks:'M6 3h12a1 1 0 0 1 1 1v17l-7-4.5L5 21V4a1 1 0 0 1 1-1z',breathing:'M17.7 7.7a2.5 2.5 0 1 1 1.8 4.3H2 M9.6 4.6A2 2 0 1 1 11 8H2 M12.6 19.4A2 2 0 1 0 14 16H2',sounds:'M3 14v-2a9 9 0 0 1 18 0v2 M21 15a2 2 0 0 1-2 2h-1v-6h1a2 2 0 0 1 2 2z M3 15a2 2 0 0 0 2 2h1v-6H5a2 2 0 0 0-2 2z',focus:'M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10z M12 11a1 1 0 1 0 0 2 1 1 0 0 0 0-2z',calculator:'M5 3h14a1 1 0 0 1 1 1v16a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z M8 7h8 M8 12h.01 M12 12h.01 M16 12h.01 M8 16h.01 M12 16h.01 M16 16h.01',stopwatch:'M10 2h4 M12 14l3-3 M12 22a8 8 0 1 0 0-16 8 8 0 0 0 0 16z',timer:'M6 2h12 M6 22h12 M7 2v4a5 5 0 0 0 2 4l3 2-3 2a5 5 0 0 0-2 4v4 M17 2v4a5 5 0 0 1-2 4l-3 2 3 2a5 5 0 0 1 2 4v4'};
WT.reminders=['Przypomnienia'];WT.quick=['Moje zakładki'];
WDESC.reminders='Budzik i przypomnienia z powiadomieniem (także po zamknięciu karty)';WDESC.quick='Wybrane zakładki i foldery jako ładne kafelki';
WI.reminders='M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9 M10.3 21a1.9 1.9 0 0 0 3.4 0';WI.quick='M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z';
const rsave=()=>post({t:'rem-save',items:reminders});
function fmtAt(s){const d=new Date(s);if(isNaN(d))return s;const t=new Date(),tm=new Date();tm.setDate(t.getDate()+1);const hm=String(d.getHours()).padStart(2,'0')+':'+String(d.getMinutes()).padStart(2,'0');
 const same=(a,b)=>a.toDateString()===b.toDateString();return (same(d,t)?'dziś':same(d,tm)?'jutro':d.toLocaleDateString('pl-PL',{day:'numeric',month:'short'}))+' '+hm;}
function wRem(){const box=el('div',{class:'wb'});const pad=n=>String(n).padStart(2,'0');
 const toLocal=d=>d.getFullYear()+'-'+pad(d.getMonth()+1)+'-'+pad(d.getDate())+'T'+pad(d.getHours())+':'+pad(d.getMinutes());
 const draw=()=>{box.replaceChildren();
  const txt=el('input',{type:'text',placeholder:'O czym przypomnieć?'}),when=el('input',{type:'datetime-local',class:'rwhen'}),rp=el('input',{type:'checkbox'});
  const plus=m=>{when.value=toLocal(new Date(Date.now()+m*60000));};plus(30);
  const add=()=>{const t=txt.value.trim();if(!t||!when.value)return;reminders.push({Id:'r'+Date.now(),Text:t,At:when.value,Repeat:rp.checked?'daily':''});rsave();draw();};
  txt.onkeydown=e=>{if(e.key==='Enter')add();};
  box.append(txt,when,el('div',{class:'wchips'},[['+5 min',5],['+30 min',30],['+1 h',60],['Jutro 8:00',-1]].map(x=>el('span',{class:'chip',onclick:()=>{if(x[1]<0){const d=new Date();d.setDate(d.getDate()+1);d.setHours(8,0,0,0);when.value=toLocal(d);}else plus(x[1]);}},x[0]))),
   el('label',{class:'wtd'},rp,el('span',{},'Codziennie (budzik)')),el('button',{class:'b pri',onclick:add},'Dodaj przypomnienie'));
  const list=reminders.slice().sort((a,b)=>new Date(a.At)-new Date(b.At));
  list.forEach(r=>box.append(el('div',{class:'wtd'},el('span',{},fmtAt(r.At)+(r.Repeat?' ⟳':'')+' · '+r.Text),el('a',{class:'wx',onclick:()=>{reminders=reminders.filter(x=>x.Id!==r.Id);rsave();draw();}},'×'))));
  if(!list.length)box.append(el('div',{class:'wnote'},'Brak przypomnień. Powiadomienie pojawi się nawet po zamknięciu tej karty.'));};
 draw();window.__remDraw=draw;return box;}
function wQuick(w){const box=el('div',{class:'wb'});const d=wdata(w);let sel=d.ids||null,fsel=d.folders||null;
 const hostOf=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return '';}};
 const fav=(b,size)=>{const ic=el('div',{class:'qic',style:size?'width:'+size+'px;height:'+size+'px;font-size:9px;border-radius:5px':''},(b.Title||hostOf(b.Url)||'?').charAt(0).toUpperCase());const h=hostOf(b.Url);
  if(h){const im=new Image();im.onload=()=>{ic.textContent='';ic.classList.add('has');ic.append(im);};im.src='https://gb.internal/fav/'+h+'.png?'+Date.now();}return ic;};
 const openFolder=name=>{const ov=el('div',{class:'wov',onclick:e=>{if(e.target===ov)ov.remove();}});const items=D.bmAll.filter(b=>b.Folder===name);
  ov.append(el('div',{class:'wmodal'},el('h3',{},name),el('div',{class:'qgrid'},items.map(b=>el('a',{class:'qtile',href:b.Url},fav(b),el('span',{},b.Title||b.Url)))),items.length?null:el('div',{class:'wnote'},'Pusty folder.'),el('button',{class:'b',onclick:()=>ov.remove()},'Zamknij')));document.body.append(ov);};
 const folderTile=name=>{const g=el('div',{class:'qfold'});D.bmAll.filter(b=>b.Folder===name).slice(0,4).forEach(b=>g.append(fav(b,16)));return el('div',{class:'qtile',onclick:()=>openFolder(name)},g,el('span',{},name));};
 const pickDialog=()=>{const ov=el('div',{class:'wov',onclick:e=>{if(e.target===ov)ov.remove();}});
  const selI=new Set(sel||D.bmAll.filter(b=>!b.Folder).slice(0,14).map(b=>b.Id)),selF=new Set(fsel||D.folders);const list=el('div',{class:'qpick'});
  D.folders.forEach(f=>{const cb=el('input',{type:'checkbox'});cb.checked=selF.has(f);cb.onchange=()=>{if(cb.checked)selF.add(f);else selF.delete(f);};list.append(el('label',{class:'wtd'},cb,el('span',{},'📁 '+f)));});
  D.bmAll.forEach(b=>{const cb=el('input',{type:'checkbox'});cb.checked=selI.has(b.Id);cb.onchange=()=>{if(cb.checked)selI.add(b.Id);else selI.delete(b.Id);};list.append(el('label',{class:'wtd'},cb,el('span',{},(b.Title||b.Url)+(b.Folder?'  ('+b.Folder+')':''))));});
  ov.append(el('div',{class:'wmodal'},el('h3',{},'Wybierz zakładki i foldery'),list,el('div',{style:'display:flex;gap:8px;justify-content:flex-end'},el('button',{class:'b',onclick:()=>ov.remove()},'Anuluj'),
   el('button',{class:'b pri',onclick:()=>{sel=[...selI];fsel=[...selF];wput(w,{ids:sel,folders:fsel});ov.remove();draw();}},'Zapisz'))));document.body.append(ov);};
 const draw=()=>{box.replaceChildren();const grid=el('div',{class:'qgrid'});
  (fsel||D.folders).filter(f=>D.folders.includes(f)).forEach(f=>grid.append(folderTile(f)));
  (sel?D.bmAll.filter(b=>sel.includes(b.Id)):D.bmAll.filter(b=>!b.Folder).slice(0,14)).forEach(b=>grid.append(el('a',{class:'qtile',href:b.Url},fav(b),el('span',{},b.Title||b.Url))));
  box.append(grid);if(!grid.children.length)box.append(el('div',{class:'wnote'},'Dodaj zakładki gwiazdką w pasku adresu, a potem wybierz je tutaj.'));
  box.append(el('a',{class:'wlink',onclick:pickDialog},'Wybierz zakładki i foldery…'));};
 draw();return box;}
const SIZES=[['1x1','Mały (1×1)'],['2x1','Szeroki (2×1)'],['1x2','Wysoki (1×2)'],['2x2','Duży (2×2)'],['3x1','Bardzo szeroki (3×1)'],['3x2','Panorama (3×2)'],['4x1','Pasek (4×1)']];
function enableResize(card,w){const hd=el('div',{class:'wrs',title:'Przeciągnij, aby zmienić rozmiar'});card.append(hd);
 hd.addEventListener('pointerdown',e=>{e.preventDefault();e.stopPropagation();const sx=e.clientX,sy=e.clientY,r=card.getBoundingClientRect(),wr=wg.getBoundingClientRect();
  const cs=getComputedStyle(wg),gap=parseFloat(cs.columnGap)||14,cols=Math.max(1,cs.gridTemplateColumns.split(' ').length),colW=(wg.clientWidth-gap*(cols-1))/cols;
  const h0=w.H||1,rowH=(r.height-gap*(h0-1))/h0;
  const ghost=el('div',{class:'wghost'});wg.append(ghost);
  const place=(nw,nh)=>{ghost.style.left=(r.left-wr.left)+'px';ghost.style.top=(r.top-wr.top)+'px';ghost.style.width=(nw*colW+(nw-1)*gap)+'px';ghost.style.height=(nh*rowH+(nh-1)*gap)+'px';};
  let nw=w.W||1,nh=h0;place(nw,nh);hd.setPointerCapture(e.pointerId);
  const move=ev=>{const W=Math.max(120,r.width+ev.clientX-sx),H=Math.max(100,r.height+ev.clientY-sy);
   nw=Math.max(1,Math.min(Math.min(4,cols),Math.round((W+gap)/(colW+gap))));nh=Math.max(1,Math.min(3,Math.round((H+gap)/(rowH+gap))));place(nw,nh);};
  const up=()=>{hd.removeEventListener('pointermove',move);hd.removeEventListener('pointerup',up);hd.removeEventListener('pointercancel',up);ghost.remove();
   card.style.width=r.width+'px';card.style.height=r.height+'px';card.style.zIndex=60;w.W=nw;w.H=nh;card.style.gridColumn='span '+nw;card.style.gridRow='span '+nh;
   const tw=nw*colW+(nw-1)*gap,th=nh*rowH+(nh-1)*gap;
   requestAnimationFrame(()=>{card.style.transition='width .24s cubic-bezier(.2,.8,.2,1),height .24s cubic-bezier(.2,.8,.2,1)';card.style.width=tw+'px';card.style.height=th+'px';});
   setTimeout(()=>{card.style.transition='';card.style.width='';card.style.height='';card.style.zIndex='';},280);wsave();};
  hd.addEventListener('pointermove',move);hd.addEventListener('pointerup',up);hd.addEventListener('pointercancel',up);});}
function wIcon(t){const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('width','18');s.setAttribute('height','18');s.setAttribute('fill','none');s.setAttribute('stroke','currentColor');s.setAttribute('stroke-width','1.9');s.setAttribute('stroke-linecap','round');s.setAttribute('stroke-linejoin','round');const p=document.createElementNS(ns,'path');p.setAttribute('d',WI[t]||WI.notes);s.append(p);return el('span',{class:'wico2'},s);}
function wBeep(){try{const c=new (window.AudioContext||window.webkitAudioContext)();const o=c.createOscillator(),g=c.createGain();o.frequency.value=660;g.gain.value=.15;o.connect(g);g.connect(c.destination);o.start();setTimeout(()=>{o.stop();c.close();},600);}catch(e){}}
function wCalc(){const box=el('div',{class:'wb'});let expr='',res='0';const prec={'+':1,'-':1,'×':2,'÷':2};
 const calc=s=>{const tk=s.match(/\d+\.?\d*|\.\d+|[+\-×÷()]/g)||[];const out=[],ops=[];let prev=null;
  for(let i=0;i<tk.length;i++){const t=tk[i];
   if(/[\d.]/.test(t[0])){out.push(parseFloat(t));prev='n';}
   else if(t==='('){ops.push(t);prev='(';}
   else if(t===')'){while(ops.length&&ops[ops.length-1]!=='(')out.push(ops.pop());ops.pop();prev='n';}
   else{if(t==='-'&&(prev===null||prev==='o'||prev==='('))out.push(0);while(ops.length&&ops[ops.length-1]!=='('&&prec[ops[ops.length-1]]>=prec[t])out.push(ops.pop());ops.push(t);prev='o';}}
  while(ops.length)out.push(ops.pop());
  const st=[];for(const t of out){if(typeof t==='number')st.push(t);else{const b=st.pop(),a=st.pop();if(a===undefined||b===undefined)return NaN;st.push(t==='+'?a+b:t==='-'?a-b:t==='×'?a*b:a/b);}}
  return st.length===1?st[0]:NaN;};
 const disp=el('div',{class:'cdisp'}),sub=el('div',{class:'csub'});const show=()=>{disp.textContent=res;sub.textContent=expr;};
 const press=k=>{if(k==='C'){expr='';res='0';}else if(k==='⌫'){expr=expr.slice(0,-1);res=expr||'0';}
  else if(k==='='){const v=calc(expr);if(isFinite(v)){res=String(+v.toPrecision(12));expr=res;}else{res='Błąd';expr='';}}
  else{if(res==='Błąd')expr='';expr+=k;res=expr;}show();};
 const keys=['C','(',')','÷','7','8','9','×','4','5','6','-','1','2','3','+','0','.','⌫','='];
 box.append(sub,disp,el('div',{class:'cgrid'},keys.map(k=>el('button',{class:'ck'+('÷×-+='.includes(k)?' op':''),onclick:()=>press(k)},k))));show();return box;}
function wStop(w){const box=el('div',{class:'wb',style:'align-items:center;text-align:center'});const d=wdata(w);let acc=d.acc||0,start=d.start||0,laps=d.laps||[],raf=null;
 const now=()=>acc+(start?Date.now()-start:0);
 const fmt=ms=>{const t=Math.floor(ms/10),cs=t%100,s=Math.floor(t/100)%60,m=Math.floor(t/6000);return String(m).padStart(2,'0')+':'+String(s).padStart(2,'0')+'.'+String(cs).padStart(2,'0');};
 const big=el('div',{class:'wbig mono'}),lapBox=el('div',{class:'wlaps'});const save=()=>wput(w,{acc:acc,start:start,laps:laps});
 const draw=()=>{big.textContent=fmt(now());lapBox.replaceChildren(...laps.slice(-4).reverse().map((l,i)=>el('div',{class:'wnote'},'Okrążenie '+(laps.length-i)+': '+fmt(l))));};
 const tick=()=>{draw();if(start)raf=requestAnimationFrame(tick);};
 const b1=el('button',{class:'b pri'}),b2=el('button',{class:'b'},'Okrążenie'),b3=el('button',{class:'b'},'Reset');const upd=()=>{b1.textContent=start?'Pauza':'Start';};
 b1.onclick=()=>{if(start){acc+=Date.now()-start;start=0;cancelAnimationFrame(raf);}else{start=Date.now();tick();}upd();save();draw();};
 b2.onclick=()=>{if(start||acc){laps.push(now());save();draw();}};
 b3.onclick=()=>{cancelAnimationFrame(raf);acc=0;start=0;laps=[];upd();save();draw();};
 upd();draw();if(start)tick();box.append(big,el('div',{style:'display:flex;gap:8px;flex-wrap:wrap;justify-content:center'},b1,b2,b3),lapBox);return box;}
function wTimer(w){const box=el('div',{class:'wb',style:'align-items:center;text-align:center'});const d=wdata(w);let total=d.total||300,end=d.end||0,left=d.left||total,iv=null;
 const inH=el('input',{type:'number',min:'0',max:'99',class:'tin'}),inM=el('input',{type:'number',min:'0',max:'59',class:'tin'}),inS=el('input',{type:'number',min:'0',max:'59',class:'tin'});
 const setInputs=t=>{inH.value=Math.floor(t/3600);inM.value=Math.floor(t%3600/60);inS.value=t%60;};
 const read=()=>Math.max(1,(+inH.value||0)*3600+(+inM.value||0)*60+(+inS.value||0));
 const fmt=s=>{s=Math.max(0,Math.ceil(s));return String(Math.floor(s/3600)).padStart(2,'0')+':'+String(Math.floor(s%3600/60)).padStart(2,'0')+':'+String(s%60).padStart(2,'0');};
 const big=el('div',{class:'wbig mono'}),bar=el('div',{class:'tbar'},el('i')),b1=el('button',{class:'b pri'}),b3=el('button',{class:'b'},'Reset');
 const save=()=>wput(w,{total:total,end:end,left:left});const remaining=()=>end?(end-Date.now())/1000:left;
 const draw=()=>{const r=remaining();big.textContent=fmt(r);bar.firstChild.style.width=(100*(1-Math.max(0,r)/total))+'%';b1.textContent=end?'Pauza':'Start';
  if(end&&r<=0){end=0;left=total;clearInterval(iv);iv=null;wBeep();big.textContent='Koniec!';b1.textContent='Start';save();}};
 const run=()=>{clearInterval(iv);iv=setInterval(draw,250);};
 b1.onclick=()=>{if(end){left=Math.max(0,(end-Date.now())/1000);end=0;clearInterval(iv);iv=null;}else{if(left>=total||left<=0){total=left=read();}end=Date.now()+left*1000;run();}save();draw();};
 b3.onclick=()=>{clearInterval(iv);iv=null;end=0;total=left=read();save();draw();};
 const presets=[60,300,600,900,1500,3600].map(s=>el('span',{class:'chip',onclick:()=>{clearInterval(iv);iv=null;end=0;total=left=s;setInputs(s);save();draw();}},s>=3600?'1 h':(s/60)+' min'));
 setInputs(total);if(end)run();draw();
 box.append(big,bar,el('div',{class:'tinputs'},inH,':',inM,':',inS),el('div',{class:'wchips'},presets),el('div',{style:'display:flex;gap:8px'},b1,b3));return box;}
function enableDrag(card,head){head.addEventListener('pointerdown',e=>{
 if(e.button!==0||(e.target.closest&&e.target.closest('.wx,.wsz')))return;e.preventDefault();
 const sx=e.clientX,sy=e.clientY,r=card.getBoundingClientRect();
 const ph=el('div',{class:'wc wph'+(card.classList.contains('w2')?' w2':''),style:'min-height:'+r.height+'px'});ph.style.gridColumn=card.style.gridColumn;ph.style.gridRow=card.style.gridRow;card.after(ph);
 card.classList.add('drag');card.style.width=r.width+'px';card.style.height=r.height+'px';card.style.left=r.left+'px';card.style.top=r.top+'px';
 const id=e.pointerId;head.setPointerCapture(id);
 const cards=()=>[...wg.children].filter(c=>c!==card&&c!==ph&&c.classList.contains('wc')&&!c.classList.contains('wadd'));
 const move=ev=>{card.style.transform='translate('+(ev.clientX-sx)+'px,'+(ev.clientY-sy)+'px)';
  const list=cards();let target=null;for(const o of list){const b=o.getBoundingClientRect();if(ev.clientX>b.left&&ev.clientX<b.right&&ev.clientY>b.top&&ev.clientY<b.bottom){target=o;break;}}
  if(!target)return;const before=list.map(o=>[o,o.getBoundingClientRect()]);
  const after=(target.compareDocumentPosition(ph)&Node.DOCUMENT_POSITION_FOLLOWING)!==0;wg.insertBefore(ph,after?target:target.nextSibling);
  before.forEach(p=>{const o=p[0],a=p[1],b=o.getBoundingClientRect(),dx=a.left-b.left,dy=a.top-b.top;if(dx||dy){o.style.transition='none';o.style.transform='translate('+dx+'px,'+dy+'px)';requestAnimationFrame(()=>{o.style.transition='transform .26s cubic-bezier(.2,.8,.2,1)';o.style.transform='';});}});};
 const up=()=>{head.removeEventListener('pointermove',move);head.removeEventListener('pointerup',up);head.removeEventListener('pointercancel',up);try{head.releasePointerCapture(id);}catch(x){}
  ph.replaceWith(card);card.classList.remove('drag');card.style.cssText='';
  const ids=[...wg.children].map(c=>c.dataset&&c.dataset.id).filter(Boolean);widgets.sort((a,b)=>ids.indexOf(a.Id)-ids.indexOf(b.Id));wsave();drawW();};
 head.addEventListener('pointermove',move);head.addEventListener('pointerup',up);head.addEventListener('pointercancel',up);});}
WT.worldclock=['Zegar światowy'];WT.aclock=['Zegar'];WT.countdown=['Odliczanie do daty'];WT.yearp=['Postęp roku'];WT.quote=['Myśl dnia'];WT.rates=['Kursy walut'];WT.counter=['Licznik'];WT.dice=['Losowanie'];WT.convert=['Konwerter jednostek'];WT.passgen=['Generator haseł'];
Object.assign(WDESC,{worldclock:'Godzina w wybranych miastach świata',aclock:'Elegancki zegar analogowy',countdown:'Ile dni zostało do ważnego dnia (urlop, urodziny…)',yearp:'Ile procent roku już minęło',quote:'Codzienna krótka myśl na dobry początek',rates:'Aktualne kursy walut z NBP',counter:'Prosty licznik z plusem i minusem',dice:'Kostka, moneta albo losowa liczba',convert:'Długość, masa i temperatura',passgen:'Bezpieczne, losowe hasła z kopiowaniem'});
Object.assign(WI,{worldclock:'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20z M2 12h20 M12 2a15 15 0 0 1 0 20 M12 2a15 15 0 0 0 0 20',aclock:'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20z M12 6v6l4 2',countdown:'M8 2v4 M16 2v4 M3 10h18 M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z M12 14v3l2 1',yearp:'M4 20V10 M10 20V4 M16 20v-8 M22 20H2',quote:'M9 18h6 M10 22h4 M12 2a7 7 0 0 0-4 12.7c.6.5 1 1.2 1 2V17h6v-.3c0-.8.4-1.5 1-2A7 7 0 0 0 12 2z',rates:'M12 2v20 M17 6H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6',counter:'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20z M12 8v8 M8 12h8',dice:'M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z M8 8h.01 M16 8h.01 M8 16h.01 M16 16h.01 M12 12h.01',convert:'M7 10l5-5 5 5 M7 14l5 5 5-5',passgen:'M21 2l-2 2 M15.5 7.5l3 3L22 7l-3-3 M7.5 21a5.5 5.5 0 1 1 5.2-7.2L19 7.5'});
function wWorld(w){const CITIES={'Warszawa':'Europe/Warsaw','Londyn':'Europe/London','Paryż':'Europe/Paris','Kijów':'Europe/Kyiv','Moskwa':'Europe/Moscow','Nowy Jork':'America/New_York','Los Angeles':'America/Los_Angeles','São Paulo':'America/Sao_Paulo','Dubaj':'Asia/Dubai','Delhi':'Asia/Kolkata','Pekin':'Asia/Shanghai','Tokio':'Asia/Tokyo','Sydney':'Australia/Sydney'};
 const d=wdata(w);let list=d.list||['Warszawa','Londyn','Nowy Jork','Tokio'];const box=el('div',{class:'wb'});
 const upd=()=>{[...box.querySelectorAll('.wtd')].forEach((row,i)=>{const tz=CITIES[list[i]];if(tz)row.querySelector('.wct').textContent=new Date().toLocaleTimeString('pl-PL',{timeZone:tz,hour:'2-digit',minute:'2-digit'});});};
 const draw=()=>{box.replaceChildren();
  list.forEach(c=>box.append(el('div',{class:'wtd'},el('span',{class:'wcn'},c),el('span',{class:'wct mono'}),el('a',{class:'wx',onclick:()=>{list=list.filter(x=>x!==c);wput(w,{list:list});draw();}},'×'))));
  const sel=el('select',{class:'wi',onchange:()=>{if(sel.value&&!list.includes(sel.value)){list.push(sel.value);wput(w,{list:list});draw();}}},el('option',{value:''},'+ dodaj miasto'),Object.keys(CITIES).filter(c=>!list.includes(c)).map(c=>el('option',{value:c},c)));
  box.append(sel);upd();};
 draw();const iv=setInterval(()=>{if(!box.isConnected){clearInterval(iv);return;}upd();},10000);return box;}
function wAnalog(){const ns='http://www.w3.org/2000/svg';const box=el('div',{class:'wb',style:'align-items:center;justify-content:center'});
 const s=document.createElementNS(ns,'svg');s.setAttribute('viewBox','-50 -50 100 100');s.setAttribute('width','150');s.setAttribute('height','150');
 const mk=(tag,at)=>{const e=document.createElementNS(ns,tag);for(const k in at)e.setAttribute(k,at[k]);s.append(e);return e;};
 mk('circle',{r:46,fill:'none',stroke:'currentColor','stroke-opacity':.35,'stroke-width':2});
 for(let i=0;i<12;i++){const a=i*Math.PI/6;mk('line',{x1:Math.sin(a)*38,y1:-Math.cos(a)*38,x2:Math.sin(a)*43,y2:-Math.cos(a)*43,stroke:'currentColor','stroke-width':i%3?1:2,'stroke-opacity':.7});}
 const hh=mk('line',{stroke:'currentColor','stroke-width':3.2,'stroke-linecap':'round'}),mm=mk('line',{stroke:'currentColor','stroke-width':2.2,'stroke-linecap':'round'}),ss=mk('line',{stroke:'currentColor','stroke-width':1,'stroke-linecap':'round','stroke-opacity':.75});
 mk('circle',{r:2.4,fill:'currentColor'});
 const ang=(l,a,len)=>{l.setAttribute('x1',0);l.setAttribute('y1',0);l.setAttribute('x2',Math.sin(a)*len);l.setAttribute('y2',-Math.cos(a)*len);};
 const tk=()=>{const d=new Date(),sec=d.getSeconds(),m=d.getMinutes()+sec/60,h=(d.getHours()%12)+m/60;ang(ss,sec*Math.PI/30,40);ang(mm,m*Math.PI/30,35);ang(hh,h*Math.PI/6,24);};
 tk();const iv=setInterval(()=>{if(!box.isConnected){clearInterval(iv);return;}tk();},1000);box.append(s);return box;}
function wCount(w){const d=wdata(w);const box=el('div',{class:'wb',style:'align-items:center;text-align:center'});let name=d.name||'',date=d.date||'';
 const draw=()=>{box.replaceChildren();
  if(date){const t=new Date(date+'T00:00:00'),n=new Date(),days=Math.round((t-new Date(n.getFullYear(),n.getMonth(),n.getDate()))/864e5);
   box.append(el('div',{class:'wbig'},days===0?'Dziś!':String(Math.abs(days))),el('div',{class:'wnote'},days===0?(name||'Wydarzenie'):(days>0?'dni do: ':'dni temu: ')+(name||'wydarzenia')),el('a',{class:'wlink',onclick:()=>{date='';wput(w,{name:name,date:date});draw();}},'Zmień'));return;}
  const nm=el('input',{type:'text',class:'wi',placeholder:'Nazwa wydarzenia (np. Urlop)'}),dt=el('input',{type:'date',class:'wi'});
  box.append(nm,dt,el('button',{class:'b pri',onclick:()=>{if(!dt.value)return;name=nm.value.trim();date=dt.value;wput(w,{name:name,date:date});draw();}},'Odliczaj'));};
 draw();return box;}
function wYear(){const box=el('div',{class:'wb'});const n=new Date(),y=n.getFullYear(),s=new Date(y,0,1),e=new Date(y+1,0,1),p=(n-s)/(e-s),day=Math.floor((n-s)/864e5)+1,total=Math.round((e-s)/864e5);
 box.append(el('div',{class:'wbig'},Math.floor(p*100)+'%'),el('div',{class:'tbar'},el('i',{style:'width:'+(p*100)+'%'})),el('div',{class:'wnote'},'Dzień '+day+' z '+total+' · tydzień '+Math.ceil(day/7)+' · zostało '+(total-day)+' dni'));return box;}
function wQuote(){const Q=['Bez pracy nie ma kołaczy.','Lepiej późno niż wcale.','Kropla drąży skałę.','Nie od razu Kraków zbudowano.','Co masz zrobić jutro, zrób dziś.','Kto pyta, nie błądzi.','Ćwiczenie czyni mistrza.','Wszystko w swoim czasie.','Cicha woda brzegi rwie.','Dobre początki bywają trudne.','Nie ma tego złego, co by na dobre nie wyszło.','Raz na wozie, raz pod wozem.','Kto rano wstaje, temu Pan Bóg daje.','Lepszy wróbel w garści niż gołąb na dachu.','Doświadczenie jest najlepszym nauczycielem.','Małymi krokami też dojdziesz do celu.','Spokój to też forma siły.','Zacznij od najmniejszego kroku.','Odpoczynek to część pracy.','Dziś jest dobry dzień na dobry początek.'];
 const n=new Date(),day=Math.floor((n-new Date(n.getFullYear(),0,0))/864e5);return el('div',{class:'wb',style:'justify-content:center;text-align:center;font-size:17px;font-weight:300;line-height:1.45'},'„'+Q[day%Q.length]+'”');}
function wRates(){const box=el('div',{class:'wb'});box.append(el('div',{class:'wnote'},'Ładowanie kursów…'));const codes=['EUR','USD','GBP','CHF','CZK'];
 fetch('https://api.nbp.pl/api/exchangerates/tables/a/?format=json').then(r=>r.json()).then(j=>{const t=j[0],m={};t.rates.forEach(x=>{m[x.code]=x.mid;});
  box.replaceChildren(...codes.filter(c=>m[c]).map(c=>el('div',{class:'wtd'},el('b',{},c),el('span',{style:'margin-left:auto'},m[c].toFixed(4)+' zł'))),el('div',{class:'wnote'},'Tabela NBP z dnia '+t.effectiveDate));})
 .catch(()=>{box.replaceChildren(el('div',{class:'wnote'},'Nie udało się pobrać kursów (brak internetu?).'));});return box;}
function wCounter(w){const d=wdata(w);let v=d.v||0;const box=el('div',{class:'wb',style:'align-items:center;text-align:center'});const big=el('div',{class:'wbig mono'});
 const set=n=>{v=n;big.textContent=String(v);wput(w,{v:v});};big.textContent=String(v);
 box.append(big,el('div',{style:'display:flex;gap:8px'},el('button',{class:'b',onclick:()=>set(v-1)},'−'),el('button',{class:'b pri',onclick:()=>set(v+1)},'+'),el('button',{class:'b',onclick:()=>set(0)},'Reset')));return box;}
function wDice(){const box=el('div',{class:'wb',style:'align-items:center;text-align:center'});const big=el('div',{class:'wbig'},'🎲'),note=el('div',{class:'wnote'},'Wybierz losowanie');
 const rnd=n=>{const b=new Uint32Array(1);crypto.getRandomValues(b);return b[0]%n;};
 const roll=(label,fn)=>el('button',{class:'b',onclick:()=>{let i=0;const iv=setInterval(()=>{big.textContent=fn();if(++i>7){clearInterval(iv);note.textContent=label;}},50);}},label);
 box.append(big,note,el('div',{class:'wchips',style:'justify-content:center'},roll('Kostka',()=>String(rnd(6)+1)),roll('Moneta',()=>rnd(2)?'Orzeł':'Reszka'),roll('1–100',()=>String(rnd(100)+1))));return box;}
function wConv(){const box=el('div',{class:'wb'});
 const U={'Długość':{mm:.001,cm:.01,m:1,km:1000,'cal':.0254,'stopa':.3048,'jard':.9144,'mila':1609.344},'Masa':{g:.001,dag:.01,kg:1,'funt':.45359237,'uncja':.028349523},'Temperatura':{'°C':1,'°F':1,'K':1}};
 const cat=el('select',{class:'wi'},Object.keys(U).map(k=>el('option',{value:k},k))),a=el('select',{class:'wi'}),b=el('select',{class:'wi'}),inp=el('input',{type:'number',class:'wi',value:'1'}),out=el('div',{class:'cdisp'});
 const calc=()=>{const v=parseFloat(inp.value);if(isNaN(v)){out.textContent='—';return;}let r;
  if(cat.value==='Temperatura'){const toC=(x,u)=>u==='°C'?x:u==='°F'?(x-32)*5/9:x-273.15;const fromC=(c,u)=>u==='°C'?c:u==='°F'?c*9/5+32:c+273.15;r=fromC(toC(v,a.value),b.value);}
  else r=v*U[cat.value][a.value]/U[cat.value][b.value];out.textContent=(+r.toPrecision(7))+' '+b.value;};
 const fill=()=>{const keys=Object.keys(U[cat.value]);a.replaceChildren(...keys.map(k=>el('option',{value:k},k)));b.replaceChildren(...keys.map(k=>el('option',{value:k},k)));b.selectedIndex=Math.min(2,keys.length-1);calc();};
 cat.onchange=fill;a.onchange=calc;b.onchange=calc;inp.oninput=calc;
 box.append(cat,el('div',{class:'cvrow'},inp,a),el('div',{class:'wnote'},'na'),b,out);fill();return box;}
function wPass(){const box=el('div',{class:'wb'});const out=el('input',{type:'text',class:'wi mono',readonly:'true'}),L=el('input',{type:'range',min:'8',max:'40',value:'16'}),lab=el('div',{class:'wnote'}),sy=el('input',{type:'checkbox'});sy.checked=true;
 const gen=()=>{const chars='abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789'+(sy.checked?'!@#$%^&*-_+=?':'');const n=+L.value,buf=new Uint32Array(n);crypto.getRandomValues(buf);out.value=[...buf].map(x=>chars[x%chars.length]).join('');lab.textContent='Długość: '+n;};
 L.oninput=gen;sy.onchange=gen;
 box.append(out,L,lab,el('label',{class:'wtd'},sy,el('span',{},'Znaki specjalne')),el('div',{style:'display:flex;gap:8px'},el('button',{class:'b pri',onclick:gen},'Generuj'),el('button',{class:'b',onclick:()=>{try{navigator.clipboard.writeText(out.value);}catch(e){}}},'Kopiuj')));gen();return box;}
function wCard(w){const T=WT[w.Type];if(!T)return null;
 const body=w.Type==='weather'?wWeather(w):w.Type==='notes'?wNotes(w):w.Type==='todo'?wTodo(w):w.Type==='calendar'?wCal():w.Type==='blocker'?wBlock():w.Type==='breathing'?wBreath():w.Type==='sounds'?wSounds():w.Type==='focus'?wFocus():w.Type==='calculator'?wCalc():w.Type==='stopwatch'?wStop(w):w.Type==='timer'?wTimer(w):w.Type==='reminders'?wRem():w.Type==='quick'?wQuick(w):w.Type==='worldclock'?wWorld(w):w.Type==='aclock'?wAnalog():w.Type==='countdown'?wCount(w):w.Type==='yearp'?wYear():w.Type==='quote'?wQuote():w.Type==='rates'?wRates():w.Type==='counter'?wCounter(w):w.Type==='dice'?wDice():w.Type==='convert'?wConv():w.Type==='passgen'?wPass():wBm();
 const cur=(w.W||1)+'x'+(w.H||1),sizes=SIZES.slice();if(!sizes.some(x=>x[0]===cur))sizes.push([cur,'Własny ('+(w.W||1)+'×'+(w.H||1)+')']);
 const sz=editing?el('select',{class:'wsz',title:'Rozmiar kafelka',onchange:()=>{const p=sz.value.split('x');w.W=+p[0];w.H=+p[1];wsave();drawW();}},sizes.map(x=>el('option',{value:x[0]},x[1]))):null;if(sz)sz.value=cur;
 const head=el('div',{class:'wh'+(editing?' grab':'')},editing?el('span',{class:'wgrip',title:'Przeciągnij, aby zmienić kolejność'},'⠿'):null,wIcon(w.Type),el('span',{},T[0]),sz,editing?el('a',{class:'wx',title:'Usuń kafelek',onclick:()=>{widgets=widgets.filter(x=>x!==w);wsave();drawW();}},'✕'):null);
 const card=el('div',{class:'wc'+(editing?' edit':''),'data-id':w.Id,style:'grid-column:span '+(w.W||1)+';grid-row:span '+(w.H||1)},head,body);
 if(editing){enableDrag(card,head);enableResize(card,w);}return card;}
function addDialog(){const ov=el('div',{class:'wov',onclick:e=>{if(e.target===ov)ov.remove();}});
 ov.append(el('div',{class:'wmodal'},el('h3',{},'Dodaj kafelek'),...Object.keys(WT).map(k=>el('div',{class:'wtype',onclick:()=>{widgets.push({Id:'w'+Date.now(),Type:k,Data:''});wsave();ov.remove();drawW();}},wIcon(k),el('div',{},el('b',{},WT[k][0]),el('div',{class:'wnote'},WDESC[k])))),el('button',{class:'b',onclick:()=>ov.remove()},'Zamknij')));document.body.append(ov);}
function drawW(){wg.replaceChildren();if(!D.ShowWidgets){wg.style.display='none';return;}
 widgets.forEach(w=>{const c=wCard(w);if(c)wg.append(c);});
 if(editing)wg.append(el('div',{class:'wc wadd',onclick:addDialog},el('div',{class:'wplus'},'＋'),el('div',{},'Dodaj kafelek')));
 wedit.textContent=editing?'Gotowe':'Dostosuj kafelki';}
wedit.onclick=e=>{e.preventDefault();editing=!editing;drawW();};
if(!D.ShowWidgets)wedit.style.display='none';
drawW();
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
            glass = Dwm.LastInfo,
            shortcuts = ShortcutData?.Invoke() ?? Array.Empty<object>(),
            tbIcons = new Dictionary<string, string>
            {
                ["back"] = Icons.PathOf("back"), ["forward"] = Icons.PathOf("forward"), ["reload"] = Icons.PathOf("reload"), ["home"] = Icons.PathOf("home"),
                ["download"] = Icons.PathOf("download"), ["menu"] = Icons.PathOf("menu"), ["media"] = Icons.PathOf("music"), ["bookmarks"] = Icons.PathOf("star"),
                ["history"] = Icons.PathOf("history"), ["settings"] = Icons.PathOf("settings"), ["newwindow"] = Icons.PathOf("globe"),
                ["fullscreen"] = Icons.PathOf("max"), ["newtab"] = Icons.PathOf("newtab"), ["profile"] = Icons.PathOf("profile"), ["reader"] = Icons.PathOf("reader"), ["share"] = Icons.PathOf("share"), ["readlist"] = Icons.PathOf("readlist"), ["sidebar"] = Icons.PathOf("sidebar"), ["overview"] = Icons.PathOf("overview"), ["palette"] = Icons.PathOf("find"), ["screenshot"] = Icons.PathOf("camera"), ["pip"] = Icons.PathOf("pip"), ["focus"] = Icons.PathOf("focus"),
            },
            walls = Themes.Wallpapers.Select(kv => new { id = kv.Key, grad = Themes.PageGradient(kv.Value[0], kv.Value[1], kv.Value[2], kv.Value[3]) })
                .Concat(Themes.Scenes.Keys.Select(k => new { id = k, grad = Themes.SceneCss(k)! })),
            themes = Themes.Every.Select(t => new { t.Id, t.Name, t.Sub, Grad = Themes.PageGradient(t.P1, t.P2, t.P3, t.PB) }),
            engines = Engines.All.Select(e => new { id = e.Id, name = e.Name }),
            packs = Icons.Packs.Select(p => new
            {
                id = p.Id, name = p.Name, stroke = Icons.StyleOf(p.Id).Stroke, duo = Icons.StyleOf(p.Id).Duo, accent = Icons.StyleOf(p.Id).Accent,
                paths = new[] { "back", "home", "star", "download", "shield", "reload" }.Select(k => Icons.PathOf(k)).ToArray(),
            }),
            storeWalls = s.StoreInstalled.Where(x => x.Type == "wallpapers").Select(x => new { id = x.Id, name = x.Name, files = x.Files.Where(StoreManager.IsImage).ToList() }),
            summary = b.Summary,
            ver = Updater.Current.ToString(2),
            engine = engineVersion,
        };
        const string css = """
.wrap{display:grid;grid-template-columns:210px 1fr;gap:26px;max-width:1040px;margin:0 auto;padding:34px 22px 80px}
nav{position:sticky;top:24px;align-self:start;display:flex;flex-direction:column;gap:3px;max-height:calc(100vh - 48px);overflow:auto;scrollbar-width:thin;padding-right:4px}nav h1{font-size:20px;margin:0 0 12px}
nav a{padding:9px 14px;border-radius:12px;font-size:14px;transition:background .15s,transform .15s}nav a:hover{background:var(--panel);transform:translateX(3px)}
section{padding:22px 24px;margin-bottom:18px;animation:fade .45s ease both}section h2{margin:0 0 4px;font-size:18px}section .sub{opacity:.65;font-size:13px;margin:0 0 14px}
.row{display:flex;align-items:center;justify-content:space-between;gap:18px;padding:12px 0;border-top:1px solid var(--edge)}.row .t{font-size:14px}.row .d{font-size:12px;opacity:.62;margin-top:2px;max-width:480px}
.cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(138px,1fr));gap:12px;margin:8px 0 14px}
.card{border-radius:16px;padding:8px;border:2px solid transparent;background:var(--panel);cursor:pointer;transition:transform .15s,border-color .15s}.card:hover{transform:translateY(-2px)}.card.sel{border-color:var(--accent)}
.prev{height:70px;border-radius:10px;margin-bottom:7px;position:relative;overflow:hidden}.prev i{position:absolute;left:8px;right:8px;top:8px;height:14px;border-radius:7px;background:rgba(255,255,255,.35)}
.prev u{position:absolute;left:8px;right:8px;bottom:8px;top:28px;border-radius:8px;background:rgba(255,255,255,.18)}
.cn{font-size:13px;font-weight:600}.cs{font-size:11px;opacity:.65}
.eng{grid-template-columns:repeat(auto-fill,minmax(150px,1fr))}.card.en{display:flex;align-items:center;gap:10px;padding:10px 12px}.eic{width:30px;height:30px;border-radius:9px;display:grid;place-items:center;background:var(--field);font-weight:700;flex:none;overflow:hidden}.eic img{width:20px;height:20px}
.sec-sum{display:flex;align-items:center;gap:16px;padding:14px 16px;border-radius:18px;background:var(--field);margin-bottom:12px}.sec-score{font-size:26px;font-weight:700;color:var(--accent);min-width:64px;text-align:center}.sec-sum>div:nth-child(2){flex:1}
.sec-row{display:flex;align-items:center;gap:12px;padding:10px 4px;border-bottom:1px solid var(--edge)}.sec-t{flex:1}.sec-dot{width:24px;height:24px;border-radius:50%;display:grid;place-items:center;font-size:13px;font-weight:700;flex:none}.sec-dot.ok{background:rgba(60,190,120,.22);color:#3cbe78}.sec-dot.bad{background:rgba(240,170,60,.25);color:#e6a23c}
.tbz{border:1px dashed var(--edge);border-radius:16px;padding:10px;margin-bottom:10px}.tbz.over{border-color:var(--accent);background:var(--field)}.tbt{font-size:12px;opacity:.65;margin-bottom:8px}.tbr{display:flex;flex-wrap:wrap;gap:8px;min-height:38px}.tbc{padding:8px 14px;border-radius:12px;background:var(--panel);border:1px solid var(--edge);cursor:grab;font-size:13px}.tbc:hover{background:var(--hover)}
.tbbar{display:grid;grid-template-columns:1fr auto 1fr;gap:10px;align-items:stretch}.tbbar .tbz{margin:0}.tbmock{display:grid;place-items:center;padding:0 26px;border-radius:999px;background:var(--field);border:1px solid var(--edge);font-size:12.5px;opacity:.85}
.tbc{display:inline-flex;align-items:center;gap:8px}.tbc svg{width:16px;height:16px;flex:none}.tba{display:none;gap:5px;margin-left:4px}.tbc:hover .tba{display:inline-flex}.tba a{opacity:.7;cursor:pointer;font-size:11px;padding:0 2px}.tba a:hover{opacity:1}
.tbc.ov{outline:2px solid var(--accent)}.tbc.dr{opacity:.4}.tbe{font-size:12px;opacity:.5;padding:8px 4px}.tbz.hid{margin-top:10px}
@media(max-width:760px){.tbbar{grid-template-columns:1fr}}
.ssearch{width:100%;box-sizing:border-box;padding:10px 14px;border-radius:12px;border:1px solid var(--edge);background:var(--field);color:inherit;font:inherit;font-size:13.5px;outline:none;margin-bottom:10px;transition:border-color .18s,box-shadow .18s}
.ssearch:focus{border-color:var(--accent);box-shadow:0 0 0 3px color-mix(in srgb,var(--accent) 25%,transparent)}
.ng{font-size:11px;font-weight:600;letter-spacing:.7px;text-transform:uppercase;opacity:.5;margin:14px 0 4px 14px}
nav a{position:relative}nav a.on{background:var(--panel);font-weight:600;box-shadow:inset 3px 0 0 var(--accent)}
.sempty{padding:26px;text-align:center;opacity:.7}
.kbd{display:inline-block;min-width:104px;text-align:center;padding:6px 12px;border-radius:10px;background:var(--field);border:1px solid var(--edge);font:12.5px Consolas,monospace;transition:border-color .18s,background .18s}
.kbd.mod{border-color:var(--accent)}.kbd.cap{border-color:var(--accent);background:color-mix(in srgb,var(--accent) 16%,var(--field))}
.krow{display:flex;gap:8px;align-items:center;flex-wrap:wrap;justify-content:flex-end}
.tbz{background:var(--panel);border:1px solid var(--edge);border-radius:18px;padding:14px 16px;box-shadow:inset 0 1px 0 rgba(255,255,255,.07);transition:border-color .18s,background .18s}
.tbz.over{border-color:var(--accent);background:color-mix(in srgb,var(--accent) 10%,var(--panel))}
.tbt{font-size:11.5px;font-weight:600;letter-spacing:.6px;text-transform:uppercase;opacity:.55;margin-bottom:10px}
.tbc{background:var(--field);border:1px solid var(--edge);border-radius:12px;padding:8px 12px;font-size:13px;box-shadow:inset 0 1px 0 rgba(255,255,255,.06);cursor:grab;transition:transform .15s,background .15s,box-shadow .15s}
.tbc:hover{background:var(--hover);transform:translateY(-1px);box-shadow:0 8px 18px -12px rgba(0,0,0,.5)}
.tbmock{border-radius:18px;background:var(--panel);border:1px dashed var(--edge);font-size:12.5px;opacity:.9}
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
        const string body = """<div class="wrap"><nav><h1>Ustawienia</h1><input id="ssearch" class="ssearch" type="search" placeholder="Szukaj w ustawieniach… (/)" autocomplete="off"><div class="ng">Wygląd</div><a href="#wyglad">Wygląd i motyw</a><a href="#motyw">Własne motywy</a><a href="#karty">Karty i panel boczny</a><a href="#pasek">Pasek narzędzi</a><a href="#skroty">Skróty klawiszowe</a><div class="ng">Strona startowa</div><a href="#start">Strona startowa</a><a href="#szukaj">Wyszukiwanie</a><div class="ng">Prywatność</div><a href="#bezp">Bezpieczeństwo</a><a href="#bloker">Bloker i prywatność</a><a href="#skupienie">Tryb skupienia</a><div class="ng">Przeglądanie</div><a href="#tlumacz">Tłumacz i komunikatory</a><a href="#pobieranie">Pobieranie</a><a href="#profile">Profile</a><a href="#rozszerzenia">Rozszerzenia</a><a href="https://gb.internal/store">Sklep rozszerzeń ↗</a><div class="ng">System</div><a href="#kopia">Kopia ustawień</a><a href="#zaawansowane">Zaawansowane</a></nav><main id="main"></main></div><div id="toast"></div>""";
        const string script = """
const S=D.s;
function set(k,v){S[k]=v;post({t:'set',k:k,v:v});}
function toast(x){const t=document.getElementById('toast');t.textContent=x;t.classList.add('on');clearTimeout(window._tt);window._tt=setTimeout(()=>t.classList.remove('on'),2600);}
function row(label,desc,ctrl){return el('div',{class:'row'},el('div',{},el('div',{class:'t'},label),desc?el('div',{class:'d'},desc):null),ctrl);}
function toggle(k){const i=el('input',{type:'checkbox'});i.checked=!!S[k];i.onchange=()=>set(k,i.checked);return el('label',{class:'sw'},i,el('span'));}
function select(k,opts){return ddl(opts,S[k],v=>set(k,v));}
const ENG={duckduckgo:'duckduckgo.com',google:'google.com',bing:'bing.com',brave:'search.brave.com',ecosia:'ecosia.org',startpage:'startpage.com',qwant:'qwant.com',yahoo:'search.yahoo.com'};
function engineCards(){const box=el('div',{class:'cards eng'});D.engines.forEach(e=>{const c=el('div',{class:'card en'+(S.Search===e.id?' sel':'')});const ic=el('div',{class:'eic'},e.name.charAt(0));
 if(ENG[e.id]){const img=new Image();img.onload=()=>{ic.textContent='';ic.append(img);};img.src='https://gb.internal/fav/'+ENG[e.id]+'.png?'+Date.now();}
 c.append(ic,el('div',{class:'cn'},e.name));c.onclick=()=>{set('Search',e.id);pick('.en',c);};box.append(c);});return box;}
function range(k,min,max,unit){const i=el('input',{type:'range',min:min,max:max});i.value=S[k];const o=el('span',{class:'rv'},S[k]+(unit||''));i.oninput=()=>{o.textContent=i.value+(unit||'');};i.onchange=()=>set(k,+i.value);return el('div',{class:'rg'},i,o);}
function text(k,ph,w){const i=el('input',{type:'text',placeholder:ph||''});i.value=S[k]||'';if(w)i.style.width=w;i.onchange=()=>set(k,i.value);return i;}
function area(k,ph){const i=el('textarea',{placeholder:ph||'',rows:5});i.value=S[k]||'';i.onchange=()=>set(k,i.value);return i;}
function btn(l,fn,c){return el('button',{class:'b '+(c||''),onclick:fn},l);}
function sec(id,title,sub,...kids){return el('section',{class:'panel',id:id},el('h2',{},title),sub?el('p',{class:'sub'},sub):null,...kids);}
function pick(containerSel,node){document.querySelectorAll(containerSel).forEach(x=>x.classList.remove('sel'));node.classList.add('sel');}
function allThemes(){return D.themes.filter(t=>!t.Id.startsWith('custom-')).concat(S.CustomThemes.map(c=>({Id:c.Id,Name:c.Name,Sub:'Własny',Grad:grad(c)})));}
function rebuildThemes(){const b=document.getElementById('themeBox');if(b)b.replaceChildren(themeCards());}
function themeCards(){return el('div',{class:'cards'},allThemes().map(t=>{const c=el('div',{class:'card tc'+(S.Theme===t.Id?' sel':'')},el('div',{class:'prev',style:'background:'+t.Grad},el('i'),el('u')),el('div',{class:'cn'},t.Name),el('div',{class:'cs'},t.Sub));c.onclick=()=>{set('Theme',t.Id);pick('.tc',c);};return c;}));}
function styleCards(){const st=[['classic','Klasyczny','Paski u góry, szklane okno','linear-gradient(135deg,#2f4fa0,#5a2f9a)'],['lumen','Lumen','Jasny i czysty: wyśrodkowane pole adresu, lista czytelnicza, czytnik','linear-gradient(135deg,#f5f5f7,#cfd6e6)'],['prisma','Prisma','Kolorowe szkło, pływające paski i animowane tło','linear-gradient(135deg,#6a3df0,#00c6ff 55%,#ff4fd8)'],['float','Float','Pasek adresu u góry, karty pod nim, strona na całe okno','linear-gradient(135deg,#cfe0ff,#eed9ff 55%,#bff0e6)']];
 return el('div',{class:'cards'},st.map(x=>{const c=el('div',{class:'card us'+((S.UiStyle||'classic')===x[0]?' sel':'')},el('div',{class:'prev',style:'background:'+x[3]},el('i'),el('u')),el('div',{class:'cn'},x[1]),el('div',{class:'cs'},x[2]));c.onclick=()=>{set('UiStyle',x[0]);pick('.us',c);};return c;}));}
function tabCards(){const st=[['round','Okrągłe','Zaokrąglone, miękkie','16px'],['pill','Pigułka','W pełni zaokrąglone','999px'],['bubble','Bąbel','Duże i miękkie','20px'],['semi','Półkwadratowe','Lekko zaokrąglone rogi','5px'],['square','Kwadratowe','Ostre rogi','0'],['mini','Mini','Małe i drobne','3px'],['leaf','Liść','Asymetryczne rogi','14px 3px 14px 3px'],['classic','Klasyczne','Jak w przeglądarkach desktop','9px 9px 0 0'],['tall','Wysokie','Wysokie z zaokrągloną górą','14px 14px 0 0']];
 return el('div',{class:'cards'},st.map(x=>{const c=el('div',{class:'card ts'+(S.TabStyle===x[0]?' sel':'')},el('div',{class:'tabprev'},[1,2,3].map(()=>el('i',{style:'border-radius:'+x[3]}))),el('div',{class:'cn'},x[1]),el('div',{class:'cs'},x[2]));c.onclick=()=>{set('TabStyle',x[0]);pick('.ts',c);};return c;}));}
function svgIcon(d){const s=document.createElementNS('http://www.w3.org/2000/svg','svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('width','20');s.setAttribute('height','20');s.setAttribute('fill','none');s.setAttribute('stroke','currentColor');s.setAttribute('stroke-width','1.8');s.setAttribute('stroke-linecap','round');s.setAttribute('stroke-linejoin','round');const p=document.createElementNS('http://www.w3.org/2000/svg','path');p.setAttribute('d',d);s.append(p);return s;}
function svgIco(d,p){const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('width','22');s.setAttribute('height','22');s.setAttribute('fill','none');
 if(p.duo&&/[Zz]/.test(d)){const f=document.createElementNS(ns,'path');f.setAttribute('d',d);f.setAttribute('fill','var(--accent)');f.setAttribute('fill-opacity','.22');f.setAttribute('stroke','none');s.append(f);}
 const q=document.createElementNS(ns,'path');q.setAttribute('d',d);q.setAttribute('stroke',p.accent?'var(--accent)':'currentColor');q.setAttribute('stroke-width',p.stroke||1.8);q.setAttribute('stroke-linecap','round');q.setAttribute('stroke-linejoin','round');s.append(q);return s;}
function iconCards(){return el('div',{class:'cards'},D.packs.map(p=>{const c=el('div',{class:'card ip'+(S.IconPack===p.id?' sel':'')},el('div',{class:'gl'},p.paths.map(d=>svgIco(d,p))),el('div',{class:'cn'},p.name));c.onclick=()=>{set('IconPack',p.id);pick('.ip',c);};return c;}));}
function accents(){const cs=['#4F8CFF','#8A5CFF','#E0479E','#1FA971','#F08A24','#E5484D','#14A3C7','#C0A060'];const w=el('div',{class:'swatches'});
 cs.forEach(c=>{const a=el('div',{class:'sa'+(S.Accent.toLowerCase()===c.toLowerCase()?' sel':''),style:'background:'+c});a.onclick=()=>{set('Accent',c);w.querySelectorAll('.sa').forEach(x=>x.classList.remove('sel'));a.classList.add('sel');custom.value=c;};w.append(a);});
 const custom=el('input',{type:'color'});custom.value=S.Accent;custom.onchange=()=>{set('Accent',custom.value);w.querySelectorAll('.sa').forEach(x=>x.classList.remove('sel'));};w.append(custom);return w;}
function siteChips(){const box=el('div',{class:'chips'});const draw=()=>{box.replaceChildren();if(!S.DisabledSites.length)box.append(el('span',{class:'note'},'Brak wyjątków.'));S.DisabledSites.forEach(h=>{const c=el('span',{class:'chip',title:'Kliknij, aby usunąć'},h+'  ✕');c.onclick=()=>{S.DisabledSites=S.DisabledSites.filter(x=>x!==h);set('DisabledSites',S.DisabledSites);draw();};box.append(c);});};draw();return box;}
function httpChips(){const box=el('div',{class:'chips'});const draw=()=>{box.replaceChildren();if(!S.HttpAllowed.length)box.append(el('span',{class:'note'},'Brak wyjątków.'));S.HttpAllowed.forEach(h=>{const c=el('span',{class:'chip',title:'Kliknij, aby usunąć'},h+'  ✕');c.onclick=()=>{S.HttpAllowed=S.HttpAllowed.filter(x=>x!==h);set('HttpAllowed',S.HttpAllowed);draw();};box.append(c);});};draw();return box;}
const grad=c=>'radial-gradient(700px 500px at 12% 15%,'+c.P1+' 0,transparent 60%),radial-gradient(650px 500px at 90% 18%,'+c.P2+' 0,transparent 60%),radial-gradient(700px 520px at 55% 100%,'+c.P3+' 0,transparent 60%),'+c.PB;
const ctDef=()=>({Id:'',Name:'Mój motyw',Kind:'dark-glass',Win:'#1E1630',P1:'#5A2F9A',P2:'#A03A7A',P3:'#2A3C8A',PB:'#140F24',Accent:'#B48CFF'});
let ct=ctDef();
function customSection(){const box=el('div');
 const prev=el('div',{class:'prev',style:'height:90px;max-width:320px'},el('i'),el('u'));
 const paint=()=>{prev.style.background=grad(ct);};
 const colorRow=(k,label)=>{const i=el('input',{type:'color'});i.value=ct[k];i.oninput=()=>{ct[k]=i.value;paint();};return row(label,'',i);};
 const optRow=(k,label)=>{const i=el('input',{type:'color'});i.value=ct[k]||'#888888';const st=el('span',{class:'note'},ct[k]?'':'auto');i.oninput=()=>{ct[k]=i.value;st.textContent='';paint();};
  const rs=el('a',{style:'cursor:pointer;opacity:.7;font-size:12px',onclick:()=>{ct[k]='';i.value='#888888';st.textContent='auto';}},'auto');return row(label,'',el('div',{style:'display:flex;gap:10px;align-items:center'},st,i,rs));};
 const nameIn=()=>{const i=el('input',{type:'text'});i.value=ct.Name;i.oninput=()=>{ct.Name=i.value;};return i;};
 const kindSel=()=>{const s=el('select');[['dark-glass','Ciemny szklany'],['light-glass','Jasny szklany'],['dark-solid','Ciemny jednolity'],['light-solid','Jasny jednolity']].forEach(o=>{const op=el('option',{value:o[0]},o[1]);if(ct.Kind===o[0])op.selected=true;s.append(op);});s.onchange=()=>{ct.Kind=s.value;};return s;};
 const mine=()=>el('div',{},S.CustomThemes.length?S.CustomThemes.map(c=>el('div',{class:'ext'},el('div',{style:'display:flex;gap:12px;align-items:center'},el('div',{class:'prev',style:'width:54px;height:34px;margin:0;background:'+grad(c)}),el('div',{},el('div',{class:'t'},c.Name+(S.Theme===c.Id?' (używany)':'')),el('div',{class:'note'},c.Kind))),
   el('div',{style:'display:flex;gap:8px'},btn('Użyj',()=>post({t:'ct-use',id:c.Id})),btn('Edytuj',()=>{ct=JSON.parse(JSON.stringify(c));draw();}),btn('Usuń',()=>{if(confirm('Usunąć motyw „'+c.Name+'”?'))post({t:'ct-del',id:c.Id});},'dng')))):[el('p',{class:'note'},'Nie masz jeszcze własnych motywów.')]);
 function draw(){box.replaceChildren(row('Nazwa motywu','',nameIn()),row('Rodzaj','Szklany jest przezroczysty, jednolity – bez efektów.',kindSel()),
  colorRow('Win','Kolor okna'),colorRow('P1','Tło – kolor 1'),colorRow('P2','Tło – kolor 2'),colorRow('P3','Tło – kolor 3'),colorRow('PB','Tło – kolor bazowy'),colorRow('Accent','Kolor akcentu'),
  el('div',{class:'t',style:'margin-top:14px'},'Szczegółowe kolory (opcjonalne)'),el('p',{class:'note'},'Puste (auto) = kolor dobierany automatycznie. Przezroczystość zostaje taka, jak w wybranym rodzaju motywu.'),
  optRow('Fg','Kolor tekstu'),optRow('Bar','Pasek kart'),optRow('Tool','Pasek narzędzi'),optRow('Field','Pole adresu i przyciski'),optRow('FieldBorder','Obramowania'),optRow('Hover','Podświetlenie po najechaniu'),optRow('TabSel','Aktywna karta'),optRow('TabIdle','Nieaktywne karty'),optRow('Panel','Menu i panele'),
  el('div',{style:'margin:12px 0'},prev),
  el('div',{style:'display:flex;gap:8px;flex-wrap:wrap'},btn('Zapisz i użyj',()=>post({t:'ct-save',theme:ct}),'pri'),btn('Nowy motyw',()=>{ct=ctDef();draw();}),btn('Eksportuj',()=>post({t:'ct-export'})),btn('Importuj',()=>post({t:'ct-import'}))),
  el('div',{class:'t',style:'margin-top:16px'},'Moje motywy'),mine());paint();}
 draw();window.__ctDraw=draw;
 return sec('motyw','Własne motywy','Stwórz własny motyw: kolory okna, tła i akcentu z podglądem na żywo.',box);}
function profSection(){const box=el('div');
 function rowOf(p){const n=el('input',{type:'text'});n.value=p.Name;const c=el('input',{type:'color'});c.value=p.Color;const save=()=>post({t:'prof-rename',id:p.Id,name:n.value,color:c.value});n.onchange=save;c.onchange=save;
  return el('div',{class:'ext'},el('div',{style:'display:flex;gap:10px;align-items:center'},c,n),el('div',{style:'display:flex;gap:8px'},btn('Nowa karta w profilu',()=>post({t:'prof-open',id:p.Id})),btn('Usuń',()=>{if(confirm('Usunąć profil „'+p.Name+'”? Jego karty zostaną zamknięte.'))post({t:'prof-del',id:p.Id});},'dng')));}
 function draw(){const n=el('input',{type:'text',placeholder:'Nazwa profilu (np. Praca)'}),c=el('input',{type:'color'});c.value='#4F8CFF';
  box.replaceChildren(el('p',{class:'note'},'Profil ma osobne ciasteczka i dane logowania (np. Praca i Dom). Karta z profilem ma kolorową kropkę. Zakładki i ustawienia są wspólne. Profil „Główny” jest zawsze dostępny.'),
   ...(S.Profiles.length?S.Profiles.map(rowOf):[el('p',{class:'note'},'Brak dodatkowych profili.')]),
   el('div',{style:'display:flex;gap:10px;align-items:center;margin-top:12px'},c,n,btn('Dodaj profil',()=>{if(n.value.trim())post({t:'prof-add',name:n.value.trim(),color:c.value});},'pri')));}
 draw();window.__profDraw=draw;return sec('profile','Profile','Osobne ciasteczka i konta w jednym oknie.',box);}
const wall=[['theme','Z motywu'],['aurora','Zorza'],['ocean','Ocean'],['sunset','Zachód słońca'],['forest','Las'],['graphite','Grafit'],['candy','Cukierek']];
const TB={back:'Wstecz',forward:'Dalej',reload:'Odśwież',home:'Strona startowa',download:'Pobieranie',menu:'Menu',media:'Odtwarzacz',bookmarks:'Zakładki',history:'Historia',settings:'Ustawienia',newwindow:'Nowe okno',fullscreen:'Pełny ekran',newtab:'Nowa karta',profile:'Profile',reader:'Widok czytnika',share:'Udostępnij',readlist:'Lista czytelnicza',sidebar:'Panel boczny',overview:'Przegląd kart',palette:'Paleta poleceń',screenshot:'Zrzut ekranu',pip:'Obraz w obrazie',focus:'Tryb skupienia'};
function tbIco(k){return svgi((D.tbIcons&&D.tbIcons[k])||'M12 12h.01');}
function svgi(d){const ns='http://www.w3.org/2000/svg',s=document.createElementNS(ns,'svg');s.setAttribute('viewBox','0 0 24 24');s.setAttribute('fill','none');s.setAttribute('stroke','currentColor');s.setAttribute('stroke-width','1.9');s.setAttribute('stroke-linecap','round');s.setAttribute('stroke-linejoin','round');const p=document.createElementNS(ns,'path');p.setAttribute('d',d);s.append(p);return s;}
function prettyCombo(c){if(!c)return 'Brak';const N={comma:',',plus:'+',minus:'−',oemperiod:'.',oemtilde:'`',left:'←',right:'→',up:'↑',down:'↓',prior:'PgUp',next:'PgDn',return:'Enter',back:'Backspace',space:'Spacja',tab:'Tab',delete:'Del',insert:'Ins',home:'Home',end:'End'};
 return c.split('+').map(p=>N[p]||(/^f\d+$/.test(p)?p.toUpperCase():p.length===1?p.toUpperCase():p.charAt(0).toUpperCase()+p.slice(1))).join(' + ');}
function codeToKey(e){const c=e.code;if(/^Key[A-Z]$/.test(c))return c[3].toLowerCase();if(/^Digit\d$/.test(c))return c[5];if(/^F([1-9]|1[0-2])$/.test(c))return c.toLowerCase();
 const M={ArrowLeft:'left',ArrowRight:'right',ArrowUp:'up',ArrowDown:'down',Comma:'comma',Period:'oemperiod',Equal:'plus',NumpadAdd:'plus',Minus:'minus',NumpadSubtract:'minus',Tab:'tab',Space:'space',Enter:'return',Backspace:'back',Delete:'delete',Insert:'insert',Home:'home',End:'end',PageUp:'prior',PageDown:'next',Backquote:'oemtilde'};return M[c]||null;}
function shortcutsSection(){const box=el('div');let items=D.shortcuts||[],capturing=null;
 function onKey(e){e.preventDefault();e.stopPropagation();if(e.key==='Escape'){capturing=null;window.removeEventListener('keydown',onKey,true);draw();return;}
  if(['Control','Shift','Alt','Meta'].includes(e.key))return;
  const k=codeToKey(e);if(!k){toast('Ten klawisz nie może być skrótem.');return;}
  if(!(e.ctrlKey||e.altKey)&&!/^f\d+$/.test(k)){toast('Skrót musi zawierać Ctrl lub Alt (albo być klawiszem F).');return;}
  const combo=(e.ctrlKey?'ctrl+':'')+(e.altKey?'alt+':'')+(e.shiftKey?'shift+':'')+k;
  const id=capturing;capturing=null;window.removeEventListener('keydown',onKey,true);post({t:'shortcut-set',id:id,combo:combo});}
 function draw(){box.replaceChildren(el('p',{class:'note'},'Kliknij „Zmień”, a potem naciśnij nowy skrót (Esc anuluje). Skróty działają także wtedy, gdy kursor jest na stronie. Skrót musi zawierać Ctrl lub Alt.'),
  ...items.map(it=>{const chip=el('span',{class:'kbd'+(capturing===it.id?' cap':'')+(it.cur!==it.def?' mod':'')},capturing===it.id?'Naciśnij skrót…':prettyCombo(it.cur));
   const ch=el('button',{class:'b sm',onclick:()=>{window.removeEventListener('keydown',onKey,true);capturing=it.id;window.addEventListener('keydown',onKey,true);draw();}},'Zmień');
   const off=it.cur?el('button',{class:'b sm',onclick:()=>post({t:'shortcut-set',id:it.id,combo:''})},'Wyłącz'):null;
   const rs=it.cur!==it.def?el('button',{class:'b sm',onclick:()=>post({t:'shortcut-reset',id:it.id})},'Domyślny'):null;
   return el('div',{class:'row'},el('div',{},el('div',{class:'t'},it.name),it.def?el('div',{class:'d'},'Domyślnie: '+prettyCombo(it.def)):null),el('div',{class:'krow'},chip,ch,off,rs));}),
  el('div',{style:'margin-top:14px'},btn('Przywróć wszystkie domyślne',()=>post({t:'shortcut-resetall'}))));}
 window.__scSet=a=>{items=a;capturing=null;draw();};
 draw();return sec('skroty','Skróty klawiszowe','Ustaw własne skróty do poleceń przeglądarki. Zmiany działają od razu.',box);}
function focusSection(){const ta=el('textarea',{class:'wi',rows:'6',style:'resize:vertical;font-family:Consolas,monospace;width:100%;box-sizing:border-box'});ta.value=(S.FocusSites||[]).join('\n');
 ta.onchange=()=>{const v=ta.value.split(/[\n,; ]+/).map(x=>x.trim()).filter(Boolean);S.FocusSites=v;set('FocusSites',v);};
 const mins=[15,25,45,60].map(m=>btn(m+' min',()=>post({t:'focus-start',min:m})));
 return sec('skupienie','Tryb skupienia','Na czas skupienia przeglądarka blokuje wybrane strony. Włączysz go przyciskiem na pasku narzędzi, z menu, z palety poleceń albo tutaj.',
  el('div',{},el('p',{class:'note'},'Blokowane strony (po jednej w linii):'),ta,el('div',{style:'display:flex;gap:8px;margin-top:12px;flex-wrap:wrap'},...mins,btn('Zakończ',()=>post({t:'focus-end'})))));}
function backupSection(){return sec('kopia','Kopia ustawień','Zapisz wszystkie ustawienia do pliku albo przywróć je na tym lub innym komputerze.',
 el('div',{style:'display:flex;gap:10px;flex-wrap:wrap'},btn('Eksportuj ustawienia…',()=>post({t:'settings-export'})),btn('Importuj ustawienia…',()=>post({t:'settings-import'}))));}
function securitySection(){const box=el('div');
 const defs=[
  ['Tylko HTTPS','Strony ładują się szyfrowanym połączeniem; przy braku HTTPS dostajesz ostrzeżenie.','HttpsOnly',true],
  ['Blokowanie reklam','Odcina natrętne i złośliwe reklamy.','BlockAds',true],
  ['Blokowanie trackerów','Ogranicza śledzenie między stronami.','BlockTrackers',true],
  ['Czyszczenie linków ze śledzących parametrów','Usuwa z adresów dopiski typu utm_ i fbclid.','StripParams',true],
  ['Sygnał Global Privacy Control','Informuje strony, że nie zgadzasz się na sprzedaż danych.','Gpc',true],
  ['Blokowanie wyskakujących okien bez kliknięcia','Strona nie otworzy okna, jeśli go o to nie poprosisz.','BlockPopups',true],
  ['Ostrzeżenia przed ryzykownymi plikami','Pytamy, zanim pobierzesz program lub skrypt (.exe, .msi, .bat, .ps1…).','WarnRiskyDownloads',true],
  ['Hasła nie są zapisywane w przeglądarce','Lepiej używać osobnego menedżera haseł.','SavePasswords',false],
  ['Autouzupełnianie formularzy wyłączone','Mniej danych osobowych zapisanych w profilu przeglądarki.','Autofill',false]];
 const okOf=d=>S[d[2]]===d[3];
 const fix=d=>{S[d[2]]=d[3];set(d[2],d[3]);draw();};
 function draw(){const good=defs.filter(okOf).length+1,total=defs.length+1;
  const rows=defs.map(d=>{const ok=okOf(d);return el('div',{class:'sec-row'},el('span',{class:'sec-dot '+(ok?'ok':'bad')},ok?'✓':'!'),el('div',{class:'sec-t'},el('b',{},d[0]),el('div',{class:'note'},d[1])),ok?null:el('button',{class:'b',onclick:()=>fix(d)},'Włącz'));});
  rows.push(el('div',{class:'sec-row'},el('span',{class:'sec-dot ok'},'✓'),el('div',{class:'sec-t'},el('b',{},'Aktualizacje sprawdzane sumą kontrolną'),el('div',{class:'note'},'Pobrany plik aktualizacji jest porównywany z sumą SHA-256 z GitHuba, a adresy spoza GitHuba są odrzucane.'))));
  box.replaceChildren(el('div',{class:'sec-sum'},el('div',{class:'sec-score'},good+'/'+total),el('div',{},el('b',{},good===total?'Wszystko w porządku':'Można poprawić kilka rzeczy'),el('div',{class:'note'},'Szybki przegląd ustawień bezpieczeństwa i prywatności.')),good<total?el('button',{class:'b pri',onclick:()=>{defs.filter(d=>!okOf(d)).forEach(d=>{S[d[2]]=d[3];set(d[2],d[3]);});draw();}},'Napraw wszystko'):null),...rows);}
 draw();return sec('bezp','Bezpieczeństwo','Przegląd ustawień chroniących przed złośliwymi stronami, plikami i śledzeniem.',box);}
function toolbarSection(){const box=el('div');let L=S.ToolbarLeft.slice(),R=S.ToolbarRight.slice();
 const hidden=()=>Object.keys(TB).filter(k=>!L.includes(k)&&!R.includes(k));
 const commit=()=>{S.ToolbarLeft=L;S.ToolbarRight=R;set('ToolbarLeft',L);set('ToolbarRight',R);draw();};
 const move=(k,to)=>{L=L.filter(x=>x!==k);R=R.filter(x=>x!==k);if(to==='L')L.push(k);else if(to==='R')R.push(k);commit();};
 const chip=(k,where)=>{const c=el('div',{class:'tbc',draggable:'true','data-k':k},tbIco(k),el('span',{},TB[k]));const acts=el('span',{class:'tba'});
  if(where!=='L')acts.append(el('a',{title:'Przenieś na lewo od paska adresu',onclick:e=>{e.stopPropagation();move(k,'L');}},'◀'));
  if(where!=='R')acts.append(el('a',{title:'Przenieś na prawo od paska adresu',onclick:e=>{e.stopPropagation();move(k,'R');}},'▶'));
  if(where!=='H'&&k!=='menu')acts.append(el('a',{title:'Ukryj przycisk',onclick:e=>{e.stopPropagation();move(k,'H');}},'✕'));
  c.append(acts);c.ondragstart=e=>{e.dataTransfer.setData('text/plain',k);c.classList.add('dr');};c.ondragend=()=>c.classList.remove('dr');
  c.ondragover=e=>{e.preventDefault();c.classList.add('ov');};c.ondragleave=()=>c.classList.remove('ov');return c;};
 const zone=(title,list,id)=>{const z=el('div',{class:'tbz'+(id==='H'?' hid':'')});z.append(el('div',{class:'tbt'},title));const row=el('div',{class:'tbr'});
  list().forEach(k=>row.append(chip(k,id)));if(!list().length)row.append(el('span',{class:'tbe'},id==='H'?'Brak ukrytych przycisków':'Upuść tutaj przycisk'));z.append(row);
  z.ondragover=e=>{e.preventDefault();z.classList.add('over');};z.ondragleave=()=>z.classList.remove('over');
  z.ondrop=e=>{e.preventDefault();z.classList.remove('over');const k=e.dataTransfer.getData('text/plain');if(!k||!TB[k])return;if(id==='H'&&k==='menu')return;
   L=L.filter(x=>x!==k);R=R.filter(x=>x!==k);const t=e.target.closest?e.target.closest('.tbc'):null;const tgt=t?t.dataset.k:null;
   const ins=arr=>{const i=tgt?arr.indexOf(tgt):-1;if(i>=0)arr.splice(i,0,k);else arr.push(k);};
   if(id==='L')ins(L);else if(id==='R')ins(R);commit();};
  return z;};
 function draw(){box.replaceChildren(
  el('p',{class:'note'},'Przeciągaj przyciski myszą albo używaj strzałek ◀ ▶ (pojawiają się po najechaniu). ✕ ukrywa przycisk – Menu zostaje zawsze. Pasek adresu jest pośrodku, a panele (menu, pobieranie, odtwarzacz) otwierają się przy swoim przycisku.'),
  el('div',{class:'tbbar'},zone('Po lewej od paska adresu',()=>L,'L'),el('div',{class:'tbmock'},'Pasek adresu'),zone('Po prawej od paska adresu',()=>R,'R')),
  zone('Dostępne przyciski (ukryte)',hidden,'H'),
  row('Szerokość paska adresu','Domyślnie: pełna w stylu klasycznym, szeroka i wyśrodkowana w stylu Lumen.',select('AddressWidth',[['auto','Domyślna'],['full','Pełna'],['medium','Średnia'],['narrow','Wąska']])),
  row('Kształt paska wyszukiwania','Dotyczy paska adresu, listy podpowiedzi i pola wyszukiwania na stronie startowej.',select('SearchShape',[['auto','Automatyczny (zależny od stylu)'],['pill','Kapsuła'],['round','Zaokrąglony'],['soft','Łagodny'],['square','Prosty']])),
  btn('Przywróć układ domyślny',()=>{L=['back','forward','reload','home'];R=['media','download','menu'];commit();}));}
 draw();return sec('pasek','Pasek narzędzi','Ułóż przyciski po swojemu, np. pobieranie po lewej albo odśwież po prawej.',box);}
const WNAME={hills:'Zielone wzgórza',dusk:'Fioletowy zmierzch',sea:'Spokojne morze',aurora:'Zorza',ocean:'Ocean',sunset:'Zachód słońca',forest:'Las',graphite:'Grafit',candy:'Cukierek'};
function storeWallBlock(){const w=D.storeWalls||[];if(!w.length)return null;
 return el('div',{style:'margin-top:16px'},el('div',{class:'t'},'Tapety ze sklepu'),...w.map(p=>el('div',{},el('div',{class:'note'},p.name),el('div',{class:'cards'},p.files.map(f=>{const c=el('div',{class:'card'},el('div',{class:'prev',style:"background:url('https://gb.internal/store-file?id="+p.id+"&f="+encodeURIComponent(f)+"') center/cover"}));c.onclick=()=>post({t:'store-wall',id:p.id,f:f});return c;})))));}
function wallCards(){const box=el('div',{class:'cards'});
 const mk=(id,name,bg,fn)=>{const c=el('div',{class:'card wl'+(S.Wallpaper===id?' sel':'')},el('div',{class:'prev',style:'background:'+bg}),el('div',{class:'cn'},name));c.onclick=fn||(()=>{set('Wallpaper',id);pick('.wl',c);});return c;};
 box.append(mk('theme','Z motywu','linear-gradient(135deg,var(--accent),var(--field))'));
 D.walls.forEach(w=>box.append(mk(w.id,WNAME[w.id]||w.id,w.grad)));
 box.append(mk('custom','Własny obraz…',S.WallpaperFile?'url(https://gb.internal/wallpaper?v='+S.WallpaperVer+') center/cover no-repeat':'var(--field)',()=>post({t:'act',a:'pickWallpaper'})));
 return box;}
const main=document.getElementById('main');
main.append(
 sec('wyglad','Wygląd','Styl interfejsu, motyw, kolory, szkło i animacje.',
  el('div',{class:'t'},'Styl interfejsu'),styleCards(),el('div',{class:'t'},'Motyw'),el('div',{id:'themeBox'},themeCards()),
  el('div',{class:'t'},'Kształt kart'),tabCards(),
  el('div',{class:'t'},'Ikony w aplikacji'),iconCards(),
  el('div',{class:'t'},'Kolory i układ'),
  row('Kolor akcentu','Wybierz gotowy kolor albo własny.',accents()),
  row('Motyw stron internetowych','Strony, które to obsługują, pokażą się w jasnym lub ciemnym wyglądzie niezależnie od systemu.',select('PageTheme',[['auto','Zgodny z systemem'],['light','Jasny'],['dark','Ciemny']])),
  row('Gęstość paska','Wysokość paska z adresem.',select('Density',[['compact','Kompaktowy'],['normal','Normalny'],['comfy','Przestronny']])),
  row('Animacje','Płynne animacje kart i pasków.',toggle('Animations')),
  el('div',{class:'t'},'Szkło'),
  row('Przezroczyste okno','Włącza efekt szkła w każdym motywie (także jednolitych). Wyłącz, jeśli wolisz zwykłe, nieprzezroczyste okno.',toggle('Transparency')),
  row('Szkło wszędzie','Także panele i okna. Rozmycie w okienkach tylko na Windows 11.',toggle('GlassAll')),
  row('Krycie pasków','Mniej = bardziej przezroczyste paski i karty (działa w każdym motywie).',range('Glass',0,100,'%')),
  row('Rodzaj szkła','Jeśli na twoim komputerze szkło nie działa, wybierz „Szkło rozmyte” – ta metoda działa w Windows 10 i 11. Akryl i Mika to efekty systemowe tylko dla Windows 11 (w Windows 10 zamieniają się w rozmycie).',select('Backdrop',[['auto','Automatycznie (Mika w Windows 11, rozmycie w Windows 10)'],['blur','Szkło rozmyte (Windows 10 i 11)'],['acrylic','Akryl (Windows 11, mocniejsze rozmycie)'],['mica','Mika (Windows 11, subtelna)'],['clear','Szkło przezroczyste (bez rozmycia)'],['none','Jednolite (bez przezroczystości)']])),
  row('Przyciemnienie szkła','Im więcej, tym mniej widać tło za oknem (łatwiej czytać).',range('GlassDim',0,100,'%')),
  el('p',{class:'note',id:'glassinfo'},'Stan szkła: '+D.glass),
  btn('Zastosuj szkło ponownie',()=>post({t:'glass-reapply'}))),
 customSection(),
 sec('karty','Karty i panel boczny','Wygląd kart, panel boczny i oszczędzanie zasobów.',
  row('Szerokość kart','',select('TabWidth',[['narrow','Wąskie'],['normal','Normalne'],['wide','Szerokie']])),
  row('Układ kart','Góra – klasyczny pasek. Bok – pionowy panel kart jak w przeglądarkach Zen i Arc.',select('TabLayout',[['top','Na górze'],['side','Po lewej (panel boczny)']])),
  row('Zwinięty panel boczny','Tylko ikony stron (dla układu bocznego).',toggle('SideCompact')),
  row('Zakładki na panelu bocznym','Ulubione zakładki i foldery nad listą kart (jak w Zen). Dodasz je gwiazdką lub przyciskiem „+”.',toggle('SideBookmarks')),
  row('Szerokość panelu bocznego','Możesz też przeciągnąć krawędź panelu myszą; dwuklik zwija i rozwija.',range('SideWidth',170,420,' px')),
  row('Usypianie kart w tle','Po ilu minutach uśpić nieużywaną kartę (oszczędza RAM, nie dotyczy kart z dźwiękiem).',range('SleepMinutes',1,60,' min')),
  row('Nie usypiaj kart komunikatorów','Żeby nie tracić wiadomości i połączeń w tle.',toggle('NoSleepMessengers')),
  row('Dźwięk w tle bez ograniczeń','Muzyka i dźwięk z innych kart nie są spowalniane ani wyciszane po przełączeniu karty (zmiana wymaga restartu przeglądarki).',toggle('BackgroundAudio')),),
 toolbarSection(),
 shortcutsSection(),
 sec('start','Strona startowa','Co widać po otwarciu nowej karty.',
  row('Przy uruchomieniu','',select('Startup',[['newtab','Nowa karta'],['restore','Przywróć poprzednie karty'],['home','Strona domowa']])),
  row('Strona domowa','',text('HomePage','https://','280px')),
  row('Pasek zakładek','Kiedy pokazywać pasek z zakładkami pod paskiem adresu (Ctrl+Shift+B).',select('BookmarksBar',[['always','Zawsze'],['newtab','Tylko na stronie startowej'],['never','Nigdy']])),
  row('Import zakładek','Z Chrome, Edge, Brave, Vivaldi, Opery lub z pliku HTML (np. z Firefoksa).',btn('Importuj…',()=>post({t:'bm-import'}))),
  row('Zegar','',toggle('ShowClock')),row('Zegar 12-godzinny','',toggle('Hour12')),row('Sekundy w zegarze','',toggle('ClockSeconds')),
  row('Nazwa przeglądarki na stronie startowej','Napis „Glass Browser Ultimate” nad zegarem.',toggle('ShowTitle')),
  row('Pole wyszukiwania','',toggle('ShowSearch')),
  row('Położenie wyszukiwarki','Gdzie ma być pole wyszukiwania na stronie startowej.',select('SearchPos',[['center','Środek'],['top','Góra'],['bottom','Dół'],['left','Lewo'],['right','Prawo']])),
  row('Położenie zegara','',select('ClockPos',[['center','Środek'],['left','Lewo'],['right','Prawo']])),
  row('Animowane tło','Delikatna animacja za zawartością strony startowej.',select('AnimBg',[['none','Brak'],['aurora','Zorza (płynne kolory)'],['bubbles','Bąbelki'],['stars','Gwiazdy'],['snow','Śnieg'],['rain','Deszcz'],['waves','Fale'],['fireflies','Świetliki']])),row('Kafelki z ulubionymi stronami','',toggle('ShowTiles')),
  row('Kafelki informacyjne (pogoda, notatki, zadania…)','Dodawanie i usuwanie: przycisk „Dostosuj kafelki” na stronie startowej. Pogoda korzysta z open-meteo.com.',toggle('ShowWidgets')),
  el('div',{class:'t',style:'margin:6px 0'},'Tapeta strony startowej'),el('div',{id:'wallBox'},wallCards(),storeWallBlock()),row('Przyciemnienie tapety','Dotyczy własnego obrazu – dzięki temu napisy są czytelne.',range('WallpaperDim',0,80,'%'))),
 sec('szukaj','Wyszukiwanie','Wyszukiwarka używana w pasku adresu i na stronie startowej.',
  el('div',{class:'t',style:'margin:4px 0 8px'},'Domyślna wyszukiwarka'),engineCards(),
  row('Adres własnej wyszukiwarki','Użyj %s w miejscu zapytania.',text('CustomSearch','https://example.com/?q=%s','280px'))),
 securitySection(),
 sec('bloker','Bloker i prywatność','Blokuje reklamy i trackery na poziomie sieci, z listami filtrów.',
  el('p',{class:'note',id:'bsum'},D.summary||'Używane są wbudowane listy. Kliknij „Aktualizuj listy”, aby pobrać pełne listy.'),
  row('Blokuj reklamy','',toggle('BlockAds')),row('Blokuj trackery','',toggle('BlockTrackers')),
  row('Ukrywaj puste miejsca po reklamach','Filtr kosmetyczny.',toggle('CosmeticFilter')),
  row('Reklamy YouTube','Pomijanie i ukrywanie reklam w odtwarzaczu.',toggle('YoutubeAds')),
  row('Usuwaj parametry śledzące z adresów','utm_*, fbclid, gclid itd.',toggle('StripParams')),
  row('Sygnał „Nie śledź” (GPC/DNT)','',toggle('Gpc')),
  row('Tryb tylko HTTPS','Strony http są otwierane przez https. Gdy to się nie uda lub certyfikat jest zły, pokażemy ostrzeżenie i zapytamy, czy wejść.',toggle('HttpsOnly')),
  row('Ochrona przed śledzeniem','Wbudowana ochrona silnika (poza naszym blokerem).',select('TrackingLevel',[['none','Wyłączona'],['basic','Podstawowa'],['balanced','Zrównoważona'],['strict','Ścisła']])),
  el('div',{class:'t',style:'margin-top:10px'},'Strony dozwolone bez HTTPS'),httpChips(),
  row('Autouzupełnianie formularzy','',toggle('Autofill')),
  row('Proponuj zapisywanie haseł','',toggle('SavePasswords')),
  row('Zapamiętane uprawnienia stron','Zapisane odpowiedzi „Zezwól” i „Zablokuj”.',btn('Wyczyść',()=>post({t:'act',a:'resetPerms'}))),
  row('Menedżer ciasteczek','Przeglądaj i usuwaj ciasteczka według stron.',btn('Otwórz',()=>location.href='https://gb.internal/cookies','pri')),
  row('Menedżer uprawnień stron','Kamera, mikrofon, lokalizacja, powiadomienia.',btn('Otwórz',()=>location.href='https://gb.internal/permissions','pri')),
  row('Listy filtrów','EasyList, EasyPrivacy, uBlock, Peter Lowe, polskie reklamy.',btn('Aktualizuj listy',()=>{post({t:'act',a:'updateLists'});toast('Pobieranie list…');},'pri')),
  el('div',{class:'t',style:'margin-top:10px'},'Wyjątki (strony z wyłączonym blokowaniem)'),siteChips(),
  el('div',{class:'t',style:'margin-top:14px'},'Własne reguły'),el('div',{class:'note'},'Jedna domena w linii, np. reklamy.example.com'),area('CustomRules','reklamy.example.com'),
  row('Dane przeglądania','Czyści ciasteczka, dane stron i pamięć podręczną.',btn('Wyczyść dane',()=>{if(confirm('Wyczyścić ciasteczka i dane stron? Zostaniesz wylogowany z serwisów.')){post({t:'act',a:'clearData'});}},'dng'))),
 focusSection(),
 sec('tlumacz','Tłumacz i komunikatory','Tłumaczenie stron, czytnik PDF i rozmowy przez komunikatory.',
  row('Język tłumaczenia','Na ten język tłumaczone są strony (przycisk w pasku adresu, Ctrl+Shift+L).',select('TranslateTo',D.langs)),
  row('Tłumacz automatycznie','Gdy język strony jest inny niż docelowy.',toggle('AutoTranslate')),
  row('Komunikatory: zezwalaj na kamerę, mikrofon i powiadomienia','Messenger, WhatsApp, Discord, Teams, Meet, Zoom i inne – bez pytania.',toggle('AutoAllowCalls')),
  row('Linki z komunikatorów w nowej karcie','Linki klikane w Messengerze, WhatsAppie, Discordzie itp. otwierają się w nowej karcie, a rozmowa zostaje na miejscu.',toggle('MessengerLinksNewTab')),
  el('p',{class:'note'},'Pliki PDF otwierają się we wbudowanym czytniku (drukowanie, zapis, powiększanie). Plik z dysku otworzysz skrótem Ctrl+O.')),
 sec('pobieranie','Pobieranie','',
  row('Folder pobierania','Puste = systemowy folder Pobrane.',text('DownloadDir','C:\\Users\\...\\Downloads','300px')),
  row('Pytaj, gdzie zapisać każdy plik','',toggle('AskDownload')),
  row('Menedżer pobierania','Ctrl+J',btn('Otwórz folder pobierania',()=>post({t:'act',a:'openDlFolder'})))),
 profSection(),
 sec('rozszerzenia','Rozszerzenia','Obsługa rozpakowanych rozszerzeń Chromium (Manifest V3 i część V2).',
  el('p',{class:'note'},'Sklep Chrome nie jest podłączony. Pobierz rozszerzenie jako plik CRX/ZIP, rozpakuj do folderu i wskaż ten folder. Nie wszystkie rozszerzenia będą działać.'),
  el('div',{id:'extlist'}),btn('Dodaj rozszerzenie (folder)…',()=>post({t:'act',a:'addExt'}),'pri')),
 backupSection(),
 sec('zaawansowane','Zaawansowane','',
  row('Strony wewnętrzne','',el('div',{style:'display:flex;gap:8px'},btn('Zakładki',()=>location.href='https://gb.internal/bookmarks'),btn('Historia',()=>location.href='https://gb.internal/history'))),
  row('Zgodność z logowaniem Google','Przeglądarka przedstawia się jak zwykły Edge (bez oznaczenia WebView2). Włącz, jeśli logowanie przez Google zgłasza błąd.',toggle('GoogleCompat')),
  row('Automatyczne aktualizacje','Powiadomimy Cię o nowej wersji i zapytamy, czy ją pobrać.',toggle('AutoUpdateCheck')),
  row('Sprawdź aktualizacje teraz','Repozytorium: '+S.UpdateRepo,btn('Sprawdź',()=>{post({t:'upd-check'});toast('Sprawdzanie…');})),
  row('Przywróć ustawienia domyślne','',btn('Resetuj',()=>{if(confirm('Przywrócić wszystkie ustawienia domyślne?'))post({t:'act',a:'reset'});},'dng')),
  row('O programie','Glass Browser Ultimate '+D.ver+' · autor Hubert3231 · stworzone z pomocą Claude AI · silnik WebView2 '+D.engine,el('span',{})))
);
function drawExt(items){const box=document.getElementById('extlist');box.replaceChildren();if(!items.length){box.append(el('p',{class:'note'},'Brak zainstalowanych rozszerzeń.'));return;}
 items.forEach(x=>{const t=el('input',{type:'checkbox'});t.checked=x.enabled;t.onchange=()=>post({t:'ext-toggle',id:x.id,on:t.checked});
  box.append(el('div',{class:'ext'},el('div',{},el('div',{class:'t'},x.name),el('div',{class:'note'},x.id)),el('div',{style:'display:flex;gap:12px;align-items:center'},el('label',{class:'sw'},t,el('span')),btn('Usuń',()=>post({t:'ext-remove',id:x.id}),'dng'))));});}
(function(){
 const links=[...document.querySelectorAll('nav a[href^="#"]')];
 const setOn=id=>links.forEach(a=>a.classList.toggle('on',a.getAttribute('href')==='#'+id));
 const secs=[...document.querySelectorAll('main section.panel')];
 const spy=()=>{let cur=null;const y=window.scrollY+140;for(const sc of secs){if(sc.style.display==='none')continue;if(sc.offsetTop<=y)cur=sc.id;}if(!cur){const f=secs.find(x=>x.style.display!=='none');cur=f&&f.id;}if(cur)setOn(cur);};
 window.addEventListener('scroll',spy,{passive:true});window.addEventListener('resize',spy);
 links.forEach(a=>a.addEventListener('click',()=>setOn(a.getAttribute('href').slice(1))));
 const inp=document.getElementById('ssearch');
 const empty=el('div',{class:'panel sempty',style:'display:none'},'Nic nie znaleziono. Spróbuj innego słowa.');
 document.getElementById('main').append(empty);
 const norm=t=>(t||'').toLowerCase();
 const filter=()=>{const v=norm(inp.value.trim());let any=false;
  secs.forEach(sc=>{const kids=[...sc.children];
   if(!v){sc.style.display='';kids.forEach(k=>k.style.display='');return;}
   const head=kids.filter(k=>k.tagName==='H2'||k.classList.contains('sub'));
   const titleHit=norm(head.map(h=>h.textContent).join(' ')).includes(v);
   let vis=0,prev=false;
   kids.forEach(k=>{if(head.includes(k))return;const own=norm(k.textContent).includes(v);const hit=titleHit||own||prev;k.style.display=hit?'':'none';prev=k.classList.contains('t')&&own;if(hit)vis++;});
   const show=titleHit||vis>0;sc.style.display=show?'':'none';if(show)any=true;});
  empty.style.display=(!v||any)?'none':'';spy();};
 inp.addEventListener('input',filter);
 inp.addEventListener('keydown',e=>{if(e.key==='Escape'){inp.value='';filter();inp.blur();}});
 window.addEventListener('keydown',e=>{if(e.key==='/'&&!e.ctrlKey&&!e.altKey&&!/INPUT|TEXTAREA|SELECT/.test((document.activeElement||{}).tagName||'')){e.preventDefault();inp.focus();}});
 spy();
})();
window.onMsg=m=>{if(m.t==='shortcuts'){D.shortcuts=m.items;if(window.__scSet)window.__scSet(m.items);}if(m.t==='toast')toast(m.text);if(m.t==='bsum')document.getElementById('bsum').textContent=m.text;if(m.t==='ext')drawExt(m.items);
 if(m.t==='profiles'){S.Profiles=m.items;window.__profDraw();}
 if(m.t==='customs'){S.CustomThemes=m.items;S.Theme=m.theme;window.__ctDraw();rebuildThemes();}
 if(m.t==='reload')location.reload();
 if(m.t==='glass'){const g=document.getElementById('glassinfo');if(g)g.textContent='Stan szkła: '+m.text;}
 if(m.t==='wall'){S.Wallpaper=m.wallpaper;S.WallpaperFile=m.file;S.WallpaperVer=m.ver;const wb=document.getElementById('wallBox');if(wb)wb.replaceChildren(wallCards());}};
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
.fh{display:flex;align-items:center;gap:10px;margin:24px 0 8px;font-weight:600;font-size:15px}.fh .sp{flex:1}.fh.over,.it.over{outline:2px dashed var(--accent);border-radius:14px}.it[draggable=true]{cursor:grab}.fh input{max-width:260px}
.it{display:flex;align-items:center;gap:12px;padding:10px 14px;margin-bottom:7px;border-radius:16px;background:var(--panel);border:1px solid var(--edge);animation:fade .35s ease both;transition:transform .15s}.it:hover{transform:translateX(3px)}
.ic{width:34px;height:34px;border-radius:11px;display:grid;place-items:center;color:#fff;font-weight:700;background:var(--accent);flex:none;overflow:hidden}.ic img{width:22px;height:22px;object-fit:contain}
.tx{flex:1;min-width:0}.tx b{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.tx small{opacity:.6;display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.tx input{width:100%;margin-bottom:4px}.empty{opacity:.6;padding:16px;text-align:center}.it .dd{min-width:150px}
""";
        const string body = """<div class="wrap"><h1>Zakładki</h1><p style="opacity:.65;margin:0">Przeciągnij zakładkę na nagłówek folderu, aby ją tam przenieść.</p><div class="bar"><input type="text" id="s" placeholder="Szukaj w zakładkach"><button class="b" id="imp">Importuj…</button><button class="b" id="exp">Eksportuj (HTML)</button></div><div class="bar panel"><input type="text" id="nt" placeholder="Nazwa"><input type="text" id="nu" placeholder="https://adres"><div id="nf"></div><button class="b pri" id="add">Dodaj zakładkę</button></div><div class="bar panel"><input type="text" id="fn" placeholder="Nazwa nowego folderu"><button class="b pri" id="fadd">Utwórz folder</button></div><div id="list"></div></div>""";
        const string script = """
let items=D.items.slice(),folders=D.folders.slice();
const hostOf=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return '';}};
function ico(x){const d=el('div',{class:'ic'},(x.Title||x.Url).charAt(0).toUpperCase());const h=hostOf(x.Url);if(h){const img=new Image();img.onload=()=>{d.style.background='rgba(255,255,255,.92)';d.textContent='';d.append(img);};img.src='https://gb.internal/fav/'+h+'.png?'+Date.now();}return d;}
function fsel(cur,fn){return ddl([['','Pasek zakładek']].concat(folders.map(f=>[f,f])),cur,fn);}
let nfVal='';
function fillNf(){nf.replaceChildren(ddl([['','Pasek zakładek']].concat(folders.map(f=>[f,f])),nfVal,v=>{nfVal=v;}));}
function rowOf(x,i){const row=el('div',{class:'it',style:'animation-delay:'+Math.min(i,10)*25+'ms'});row.draggable=true;row.ondragstart=e=>{e.dataTransfer.setData('text/plain',x.Id);e.dataTransfer.effectAllowed='move';};
 row.ondragover=e=>{e.preventDefault();row.classList.add('over');};row.ondragleave=()=>row.classList.remove('over');
 row.ondrop=e=>{e.preventDefault();e.stopPropagation();row.classList.remove('over');const id=e.dataTransfer.getData('text/plain');if(id&&id!==x.Id){post({t:'bm-order',id:id,before:x.Id});const a=items.findIndex(z=>z.Id===id);if(a>=0){const it=items.splice(a,1)[0];it.Folder=x.Folder;items.splice(items.findIndex(z=>z.Id===x.Id),0,it);draw();}}};
 const view=()=>{row.replaceChildren(ico(x),el('div',{class:'tx'},el('b',{},x.Title||x.Url),el('small',{},x.Url)),fsel(x.Folder||'',v=>{x.Folder=v;post({t:'bm-move',id:x.Id,folder:v});draw();}),
  el('a',{class:'b',href:x.Url},'Otwórz'),el('button',{class:'b',onclick:edit},'Zmień nazwę'),el('button',{class:'b dng',onclick:()=>{post({t:'bm-del',id:x.Id});items=items.filter(y=>y.Id!==x.Id);draw();}},'Usuń'));};
 const edit=()=>{const a=el('input',{type:'text'}),u=el('input',{type:'text'});a.value=x.Title;u.value=x.Url;
  const save=()=>{x.Title=a.value.trim()||x.Title;x.Url=u.value.trim()||x.Url;post({t:'bm-edit',id:x.Id,title:x.Title,url:x.Url,folder:x.Folder||''});view();};
  a.onkeydown=u.onkeydown=e=>{if(e.key==='Enter')save();if(e.key==='Escape')view();};
  row.replaceChildren(el('div',{class:'ic'},'✎'),el('div',{class:'tx'},a,u),el('button',{class:'b pri',onclick:save},'Zapisz'),el('button',{class:'b',onclick:view},'Anuluj'));a.focus();a.select();};
 view();return row;}
function dropOn(head,name){head.ondragover=e=>{e.preventDefault();head.classList.add('over');};head.ondragleave=()=>head.classList.remove('over');head.ondrop=e=>{e.preventDefault();head.classList.remove('over');const id=e.dataTransfer.getData('text/plain');const it=items.find(z=>z.Id===id);if(it&&(it.Folder||'')!==name){it.Folder=name;post({t:'bm-move',id:id,folder:name});draw();}};}
function draw(){const f=s.value.toLowerCase();list.replaceChildren();fillNf();
 const match=x=>(x.Title+' '+x.Url).toLowerCase().includes(f);let n=0;
 const sect=(name,head)=>{dropOn(head,name);const its=items.filter(x=>(x.Folder||'')===name&&match(x));if(f&&!its.length)return;list.append(head);if(!its.length)list.append(el('div',{class:'empty'},'Pusto.'));its.forEach((x,i)=>list.append(rowOf(x,n++)));};
 sect('',el('div',{class:'fh'},'Pasek zakładek'));
 folders.forEach(name=>{const head=el('div',{class:'fh'},'📁 '+name,el('span',{class:'sp'}),
  el('button',{class:'b',onclick:()=>{const inp=el('input',{type:'text'});inp.value=name;const ok=()=>{const v=inp.value.trim();if(v&&v!==name&&!folders.includes(v)){post({t:'fld-rename',old:name,name:v});folders=folders.map(z=>z===name?v:z);items.forEach(z=>{if(z.Folder===name)z.Folder=v;});}draw();};inp.onkeydown=e=>{if(e.key==='Enter')ok();if(e.key==='Escape')draw();};head.replaceChildren(inp,el('button',{class:'b pri',onclick:ok},'Zapisz'));inp.focus();inp.select();}},'Zmień nazwę'),
  el('button',{class:'b dng',onclick:()=>{if(confirm('Usunąć folder „'+name+'”? Zakładki zostaną na pasku.')){post({t:'fld-del',name:name});folders=folders.filter(z=>z!==name);items.forEach(z=>{if(z.Folder===name)z.Folder='';});draw();}}},'Usuń folder'));
  sect(name,head);});
 if(!list.children.length)list.append(el('div',{class:'empty'},'Brak zakładek.'));}
s.oninput=draw;draw();
add.onclick=()=>{const t=nt.value.trim(),u=nu.value.trim();if(!u)return;post({t:'bm-add',title:t||u,url:u,folder:nfVal});nt.value='';nu.value='';};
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
            themes = Themes.Every.Select(t => new { t.Id, t.Name, t.Sub, Grad = Themes.PageGradient(t.P1, t.P2, t.P3, t.PB) }),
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
 ()=>{const sel=ddl(D.engines.map(e=>[e.id,e.name]),S.Search,v=>set('Search',v));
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

    // ================= CIASTECZKA =================
    public static string Cookies(Settings s, string profile)
    {
        var data = new { profile };
        const string css = """
.wrap{max-width:900px;margin:0 auto;padding:34px 22px 80px}h1{margin:0 0 4px}.sub{opacity:.65;margin:0 0 14px}.bar{display:flex;gap:10px;margin:14px 0}.bar input{flex:1}
.dc{background:var(--panel);border:1px solid var(--edge);border-radius:16px;margin-bottom:8px;overflow:hidden;animation:fade .3s ease both}
.dh{display:flex;align-items:center;gap:10px;padding:11px 14px;cursor:pointer}.dh:hover{background:var(--hover)}.dn{font-weight:600}.cnt{font-size:12px;opacity:.6;background:var(--field);border-radius:999px;padding:1px 9px}.sp{flex:1}
.ck{display:flex;align-items:center;gap:12px;padding:9px 14px;border-top:1px solid var(--edge)}.ct{flex:1;min-width:0}.ct small{display:block;opacity:.6;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.cm{font-size:11px;opacity:.6;max-width:260px}
.empty{opacity:.6;padding:30px;text-align:center}
""";
        const string body = """<div class="wrap"><h1>Ciasteczka</h1><p class="sub" id="sum"></p><div class="bar"><input type="text" id="q" placeholder="Szukaj po domenie lub nazwie"><button class="b dng" id="clr">Usuń wszystkie</button></div><div id="list"></div></div>""";
        const string script = """
let items=[];const open=new Set();
post({t:'ck-list'});
function draw(){const f=q.value.toLowerCase();const by={};
 items.filter(x=>(x.domain+' '+x.name).toLowerCase().includes(f)).forEach(x=>{(by[x.domain]=by[x.domain]||[]).push(x);});
 const doms=Object.keys(by).sort();
 sum.textContent='Profil: '+D.profile+' · '+items.length+' ciasteczek · '+new Set(items.map(x=>x.domain)).size+' domen';
 list.replaceChildren();
 if(!doms.length){list.append(el('div',{class:'empty'},items.length?'Brak wyników.':'Brak ciasteczek.'));return;}
 doms.forEach(d=>{const rows=by[d];const isOpen=open.has(d)||!!f;
  const head=el('div',{class:'dh'},el('span',{class:'dn'},d),el('span',{class:'cnt'},rows.length+''),el('span',{class:'sp'}),
   el('button',{class:'b dng',onclick:e=>{e.stopPropagation();post({t:'ck-del-domain',domain:d});}},'Usuń wszystkie'));
  head.onclick=()=>{if(open.has(d))open.delete(d);else open.add(d);draw();};
  const card=el('div',{class:'dc'},head);
  if(isOpen)rows.forEach(c=>card.append(el('div',{class:'ck'},el('div',{class:'ct'},el('b',{},c.name),el('small',{},c.value||'(pusta)')),
   el('div',{class:'cm'},c.path+' · '+(c.session?'sesyjne':'do '+c.exp)+(c.secure?' · Secure':'')+(c.http?' · HttpOnly':'')+' · '+c.same),
   el('button',{class:'b',onclick:()=>post({t:'ck-del',name:c.name,domain:c.domain,path:c.path})},'Usuń'))));
  list.append(card);});}
q.oninput=draw;
clr.onclick=()=>{if(confirm('Usunąć wszystkie ciasteczka? Zostaniesz wylogowany ze stron.'))post({t:'ck-clear'});};
window.onMsg=m=>{if(m.t==='cookies'){items=m.items;draw();}};
""";
        return Render("Ciasteczka", s, css, body, script, data);
    }

    // ================= UPRAWNIENIA STRON =================
    public static string Permissions(Settings s)
    {
        var data = new
        {
            items = s.Permissions.Select(kv =>
            {
                var i = kv.Key.IndexOf('|');
                return new { key = kv.Key, host = i > 0 ? kv.Key[..i] : kv.Key, kind = i > 0 ? kv.Key[(i + 1)..] : "", value = kv.Value };
            }),
            auto = s.AutoAllowCalls,
        };
        const string css = """
.wrap{max-width:820px;margin:0 auto;padding:34px 22px 80px}h1{margin:0 0 4px}.sub{opacity:.65;margin:0 0 14px;line-height:1.5}.bar{display:flex;gap:10px;margin:14px 0}.bar input{flex:1}
.dc{background:var(--panel);border:1px solid var(--edge);border-radius:16px;margin-bottom:10px;animation:fade .3s ease both}
.dh{display:flex;align-items:center;gap:10px;padding:11px 14px}.dn{font-weight:600}.sp{flex:1}
.ck{display:flex;align-items:center;gap:12px;padding:9px 14px;border-top:1px solid var(--edge)}.ct{flex:1}
.empty{opacity:.6;padding:30px;text-align:center;line-height:1.6}
""";
        const string body = """<div class="wrap"><h1>Uprawnienia stron</h1><p class="sub" id="sub"></p><div class="bar"><input type="text" id="q" placeholder="Szukaj strony"><button class="b dng" id="clr">Zresetuj wszystkie</button></div><div id="list"></div></div>""";
        const string script = """
const KN={Camera:'Kamera',Microphone:'Mikrofon',Geolocation:'Lokalizacja',Notifications:'Powiadomienia',ClipboardRead:'Odczyt schowka'};
let perms=D.items.slice();
sub.textContent='Tu zmienisz zapamiętane zgody stron na kamerę, mikrofon, lokalizację i powiadomienia.'+(D.auto?' Komunikatory (Messenger, WhatsApp, Discord, Teams, Meet, Zoom…) mają zgodę automatycznie – możesz to wyłączyć w Ustawieniach.':'');
function draw(){const f=q.value.toLowerCase();list.replaceChildren();const by={};
 perms.filter(p=>p.host.toLowerCase().includes(f)).forEach(p=>{(by[p.host]=by[p.host]||[]).push(p);});
 const hosts=Object.keys(by).sort();
 if(!hosts.length){list.append(el('div',{class:'empty'},'Brak zapamiętanych uprawnień.\nStrony zapytają o zgodę, gdy będą jej potrzebować.'));return;}
 hosts.forEach(h=>{const card=el('div',{class:'dc'},el('div',{class:'dh'},el('span',{class:'dn'},h),el('span',{class:'sp'}),
   el('button',{class:'b dng',onclick:()=>{post({t:'perm-site',host:h});perms=perms.filter(p=>p.host!==h);draw();}},'Zresetuj stronę')));
  by[h].forEach(p=>{const s=ddl([['allow','Zezwól'],['deny','Zablokuj'],['ask','Pytaj']],p.value,v=>{p.value=v;post({t:'perm-set',key:p.key,value:v});if(v==='ask'){perms=perms.filter(x=>x!==p);draw();}});
   card.append(el('div',{class:'ck'},el('div',{class:'ct'},el('b',{},KN[p.kind]||p.kind)),s));});
  list.append(card);});}
q.oninput=draw;draw();
clr.onclick=()=>{if(confirm('Zresetować wszystkie zapamiętane uprawnienia?')){post({t:'perm-clear'});perms=[];draw();}};
""";
        return Render("Uprawnienia stron", s, css, body, script, data);
    }

    // ================= OSTRZEŻENIE (HTTPS / certyfikat) =================
    public static string Warning(Settings s, string kind, string url, string detail)
    {
        var data = new { kind, url, detail };
        const string css = """
body{background:radial-gradient(900px 600px at 50% -10%,#7a1f2b 0,transparent 65%),#1a0d11!important;color:#fbeaec!important}
.wz{min-height:100vh;display:flex;align-items:center;justify-content:center;padding:24px}
.card{max-width:640px;width:100%;background:rgba(255,255,255,.06);border:1px solid rgba(255,140,150,.3);border-radius:26px;padding:38px 40px;animation:fade .5s ease both;backdrop-filter:blur(14px)}
.ico{width:76px;height:76px;margin-bottom:12px;filter:drop-shadow(0 8px 22px rgba(255,60,80,.45))}
h1{margin:0 0 10px;font-size:28px}p{line-height:1.6;opacity:.85;margin:0 0 12px}.code{font-family:Consolas,monospace;font-size:12px;opacity:.65;margin:6px 0 20px}
.row{display:flex;gap:12px;flex-wrap:wrap;margin-top:16px}.b{color:#fff;background:rgba(255,255,255,.12);border-color:rgba(255,255,255,.25)}.b.pri{background:#2f7cf6;border-color:transparent}
.adv{display:none;margin-top:22px;padding-top:18px;border-top:1px solid rgba(255,255,255,.18)}.adv.on{display:block;animation:fade .3s ease both}.b.danger{background:#d9334a;border-color:transparent}
.lnk{cursor:pointer;opacity:.75;font-size:14px;text-decoration:underline;background:none;border:none}
""";
        const string body = """<div class="wz"><div class="card"><svg class="ico" viewBox="0 0 24 24" fill="none" stroke="#ff6b7a" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3 L20 6 V12 C20 16.5 16.5 19.8 12 21 C7.5 19.8 4 16.5 4 12 V6 Z"/><path d="M12 8 V13 M12 16.5 V16.6"/></svg><h1 id="t"></h1><p id="d"></p><div class="code" id="c"></div><div class="row"><button class="b pri" id="back">Wróć do bezpiecznej strony</button><button class="lnk" id="adv">Zaawansowane</button></div><div class="adv" id="a"><p id="ap"></p><button class="b danger" id="go"></button></div></div></div>""";
        const string script = """
const MSG={CertificateCommonNameIsIncorrect:'Nazwa w certyfikacie nie pasuje do adresu strony.',CertificateExpired:'Certyfikat strony wygasł.',CertificateRevoked:'Certyfikat został unieważniony.',CertificateIsInvalid:'Certyfikat jest nieprawidłowy lub niezaufany.',ClientCertificateContainsErrors:'Certyfikat zawiera błędy.',ConnectionAborted:'Nie udało się nawiązać bezpiecznego połączenia.',ServerUnreachable:'Serwer jest nieosiągalny.',Timeout:'Serwer nie odpowiada.',CannotConnect:'Nie można połączyć się ze stroną.',HostNameNotResolved:'Nie znaleziono takiej strony.',ConnectionReset:'Połączenie zostało zerwane.'};
let host=D.url;try{host=new URL(D.url).hostname;}catch(e){}
const cert=D.kind==='cert';
t.textContent=cert?'Połączenie nie jest prywatne':'Ta strona nie obsługuje bezpiecznego połączenia';
d.textContent=cert?'Osoby postronne mogą próbować wykraść Twoje dane ze strony '+host+' (np. hasła, wiadomości lub numery kart).':'Strona '+host+' nie odpowiada przez HTTPS, a w ustawieniach włączony jest tryb tylko HTTPS. Dane wysyłane do niej bez szyfrowania mogą zostać przechwycone.';
c.textContent=(MSG[D.detail]||'')+(D.detail?'  ['+D.detail+']':'');
ap.textContent=cert?'Możesz wejść na stronę mimo ostrzeżenia, ale nie zalecamy podawania tam żadnych danych.':'Możesz otworzyć wersję bez szyfrowania. Zapamiętamy wyjątek dla tej strony (usuniesz go w Ustawieniach).';
go.textContent='Przejdź do '+host+' (niebezpieczne)';
back.onclick=()=>post({t:'warn-back'});
adv.onclick=()=>a.classList.toggle('on');
go.onclick=()=>post({t:'warn-go',k:D.kind,u:D.url});
""";
        return Render(D_Title(kindTitle: kind), s, css, body, script, data);
    }

    // ================= TRYB SKUPIENIA =================
    public static string Focus(Settings s, string url)
    {
        long until = s.FocusUntil > 0 ? new DateTimeOffset(new DateTime(s.FocusUntil, DateTimeKind.Utc)).ToUnixTimeMilliseconds() : 0;
        var data = new { url, until };
        const string css = """
.wz{min-height:100vh;display:flex;align-items:center;justify-content:center;padding:24px}
.card{max-width:560px;width:100%;background:var(--panel);border:1px solid var(--edge);border-radius:28px;padding:40px;text-align:center;animation:fade .5s ease both;backdrop-filter:blur(16px)}
.ico{width:76px;height:76px;margin:0 auto 12px;color:var(--accent);display:block;animation:pulse 3s ease-in-out infinite}
@keyframes pulse{0%,100%{transform:scale(1);opacity:.85}50%{transform:scale(1.06);opacity:1}}
h1{margin:0 0 10px;font-size:28px}p{line-height:1.6;opacity:.82;margin:0 0 8px}.tm{font-size:54px;font-weight:300;letter-spacing:-1px;margin:14px 0;font-variant-numeric:tabular-nums}
.row{display:flex;gap:12px;flex-wrap:wrap;justify-content:center;margin-top:20px}a.l{display:block;margin-top:16px;font-size:13px;opacity:.65;color:inherit}
""";
        const string body = """<div class="wz"><div class="card"><svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/><circle cx="12" cy="12" r="1"/></svg><h1>Tryb skupienia</h1><p id="d"></p><div class="tm" id="tm">00:00</div><div class="row"><button class="b pri" id="back">Wróć</button><button class="b" id="end">Zakończ i otwórz stronę</button></div><a class="l" href="https://gb.internal/settings#skupienie">Edytuj listę blokowanych stron</a></div></div>""";
        const string script = """
let host=D.url;try{host=new URL(D.url).hostname.replace(/^www\./,'');}catch(e){}
d.textContent='Strona '+host+' jest zablokowana, bo trwa tryb skupienia.';
const tick=()=>{const left=Math.max(0,Math.round((D.until-Date.now())/1000));tm.textContent=String(Math.floor(left/60)).padStart(2,'0')+':'+String(left%60).padStart(2,'0');if(!D.until||left<=0){location.href=D.url;}};
tick();setInterval(tick,500);
back.onclick=()=>{if(history.length>1)history.back();else location.href='https://gb.internal/newtab';};
end.onclick=()=>{post({t:'focus-end'});setTimeout(()=>{location.href=D.url;},250);};
""";
        return Render("Tryb skupienia", s, css, body, script, data);
    }

    // ================= KOLEKCJE KART =================
    public static string Collections(Settings s)
    {
        var data = new { items = s.Collections.Select(c => new { c.Name, c.Created, c.Urls }).ToList() };
        const string css = """
.st{max-width:860px;margin:0 auto;padding:34px 24px 90px}.st h1{margin:0 0 4px;font-size:30px}.sub{opacity:.7;margin:0 0 22px}
.rr{display:flex;align-items:center;gap:10px;padding:14px 16px;background:var(--panel);border:1px solid var(--edge);border-radius:18px;margin-bottom:10px;animation:fade .4s ease backwards;transition:transform .18s,box-shadow .18s}
.rr:hover{transform:translateY(-2px);box-shadow:0 16px 34px -24px rgba(0,0,0,.6)}.rt{flex:1;min-width:0}.rt input{width:100%;box-sizing:border-box;margin-bottom:4px}
.sm{font-size:12px;opacity:.55}.b.sm{padding:5px 11px;font-size:12px;margin:0}.msg{padding:18px;border-radius:16px;background:var(--field)}
.wi{background:var(--field);border:1px solid var(--edge);border-radius:10px;padding:7px 10px;color:inherit;outline:none;font:inherit}.wi:focus{border-color:var(--accent)}
""";
        const string script = """
let items=D.items.slice();const root=el('div',{class:'st'});document.body.append(root);
const host=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return u;}};
function draw(){root.replaceChildren(el('h1',{},'Kolekcje kart'),el('p',{class:'sub'},'Zapisane zestawy kart. Zapiszesz je z menu albo z palety poleceń (Ctrl+Shift+P → „Zapisz karty jako kolekcję”).'));
 if(!items.length){root.append(el('div',{class:'msg'},'Nie masz jeszcze kolekcji.'));return;}
 items.forEach((c,i)=>{const nm=el('input',{type:'text',class:'wi',value:c.Name});nm.onchange=()=>{c.Name=nm.value;post({t:'col-rename',i:i,name:nm.value});};
  const hs=[...new Set(c.Urls.map(host))].slice(0,5).join(', ');
  root.append(el('div',{class:'rr'},el('div',{class:'rt'},nm,el('div',{class:'sm'},c.Urls.length+' kart · '+hs)),
   el('button',{class:'b pri sm',onclick:()=>post({t:'col-open',i:i})},'Otwórz wszystkie'),
   el('button',{class:'b sm',onclick:()=>{items.splice(i,1);post({t:'col-del',i:i});draw();}},'Usuń')));});}
draw();
""";
        return Render("Kolekcje kart", s, css, "", script, data);
    }

    // ================= LISTA CZYTELNICZA =================
    public static string Reading(Settings s)
    {
        var data = new { items = s.ReadingList.Select(x => new { x.Url, x.Title, x.Added, x.Read }).ToList() };
        const string css = """
.st{max-width:860px;margin:0 auto;padding:34px 24px 90px}.st h1{margin:0 0 4px;font-size:30px}.st h3{margin:26px 0 10px;opacity:.75;font-size:14px;text-transform:uppercase;letter-spacing:.8px}.sub{opacity:.7;margin:0 0 22px}
.rr{display:flex;align-items:center;gap:10px;padding:14px 16px;background:var(--panel);border:1px solid var(--edge);border-radius:18px;margin-bottom:10px;animation:fade .4s ease backwards;transition:transform .18s,box-shadow .18s}
.rr:hover{transform:translateY(-2px);box-shadow:0 16px 34px -24px rgba(0,0,0,.6)}.rt{flex:1;color:inherit;text-decoration:none;min-width:0}.rt b{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.rt:hover b{color:var(--accent)}
.sm{font-size:12px;opacity:.55;margin-top:3px}.b.sm{padding:5px 11px;font-size:12px;margin:0}.msg{padding:18px;border-radius:16px;background:var(--field)}
""";
        const string script = """
let items=D.items.slice();const root=el('div',{class:'st'});document.body.append(root);
const host=u=>{try{return new URL(u).hostname.replace(/^www\./,'');}catch(e){return u;}};
const ago=s=>{const d=new Date(s);if(isNaN(d))return '';const m=Math.floor((Date.now()-d)/60000);if(m<60)return Math.max(m,1)+' min temu';if(m<1440)return Math.floor(m/60)+' godz. temu';return Math.floor(m/1440)+' dni temu';};
function row(x){return el('div',{class:'rr'},el('a',{class:'rt',href:x.Url},el('b',{},x.Title||x.Url),el('div',{class:'sm'},host(x.Url)+' · '+ago(x.Added))),
 el('button',{class:'b sm',onclick:()=>{x.Read=!x.Read;post({t:'rl-read',url:x.Url,read:x.Read});draw();}},x.Read?'Nieprzeczytane':'Przeczytane'),
 el('button',{class:'b sm',onclick:()=>{items=items.filter(i=>i!==x);post({t:'rl-del',url:x.Url});draw();}},'Usuń'));}
function draw(){root.replaceChildren(el('h1',{},'Lista czytelnicza'),el('p',{class:'sub'},'Strony zapisane „na później”. Dodasz je ikoną listy na pasku narzędzi albo z menu.'));
 if(!items.length){root.append(el('div',{class:'msg'},'Lista jest pusta.'));return;}
 const un=items.filter(x=>!x.Read),rd=items.filter(x=>x.Read);
 if(un.length)root.append(el('h3',{},'Do przeczytania'),...un.map(row));
 if(rd.length)root.append(el('h3',{},'Przeczytane'),...rd.map(row),el('button',{class:'b',onclick:()=>{items=items.filter(x=>!x.Read);post({t:'rl-clear'});draw();}},'Usuń przeczytane'));}
draw();
""";
        return Render("Lista czytelnicza", s, css, "", script, data);
    }

    // ================= RAPORT PRYWATNOŚCI =================
    public static string Privacy(Settings s)
    {
        var data = new
        {
            total = s.TotalBlocked,
            top = s.BlockedTop.OrderByDescending(v => v.Value).Take(15).Select(kv => new { host = kv.Key, n = kv.Value }).ToList(),
            flags = new { ads = s.BlockAds, trackers = s.BlockTrackers, https = s.HttpsOnly, gpc = s.Gpc, strip = s.StripParams },
        };
        const string css = """
.st{max-width:820px;margin:0 auto;padding:34px 24px 90px}.st h1{margin:0 0 4px;font-size:30px}.sub{opacity:.7;margin:0 0 22px}
.hero{display:flex;align-items:center;gap:22px;background:var(--panel);border:1px solid var(--edge);border-radius:26px;padding:26px 28px;margin-bottom:18px;box-shadow:inset 0 1px 0 rgba(255,255,255,.08);animation:fade .45s ease backwards}
.hero svg{width:64px;height:64px;color:var(--accent);flex:none}.big{font-size:54px;font-weight:300;letter-spacing:-1px;line-height:1}
.card2{background:var(--panel);border:1px solid var(--edge);border-radius:22px;padding:20px 22px;margin-bottom:18px;animation:fade .5s ease backwards}
.card2 h3{margin:0 0 14px;font-size:15px}.tr{display:flex;align-items:center;gap:12px;margin:9px 0;font-size:14px}.tr .nm{width:190px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.tr .bar{flex:1;height:8px;border-radius:5px;background:var(--field);overflow:hidden}.tr .bar i{display:block;height:100%;background:var(--accent);border-radius:5px;transition:width .6s cubic-bezier(.2,.8,.2,1)}.tr .n{width:60px;text-align:right;opacity:.7}
.fl{display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:10px}.fi{display:flex;align-items:center;gap:10px;padding:10px 12px;border-radius:14px;background:var(--field);font-size:13.5px}
.dot{width:22px;height:22px;border-radius:50%;display:grid;place-items:center;font-size:12px;font-weight:700;flex:none}.dot.ok{background:rgba(60,190,120,.22);color:#3cbe78}.dot.no{background:rgba(240,170,60,.25);color:#e6a23c}
.acts{display:flex;gap:10px;flex-wrap:wrap}
""";
        const string script = """
const root=el('div',{class:'st'});document.body.append(root);
const shield='<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3L20 6V12C20 16.5 16.5 19.8 12 21C7.5 19.8 4 16.5 4 12V6Z"/><path d="M9 12l2 2 4-4"/></svg>';
function draw(){root.replaceChildren(el('h1',{},'Raport prywatności'),el('p',{class:'sub'},'Co przeglądarka zablokowała, żeby cię chronić.'));
 const hero=el('div',{class:'hero'});hero.innerHTML=shield;
 hero.append(el('div',{},el('div',{class:'big'},(D.total||0).toLocaleString('pl-PL')),el('div',{class:'sub',style:'margin:6px 0 0'},'zablokowanych reklam i elementów śledzących od początku używania')));
 root.append(hero);
 const mx=Math.max(1,...D.top.map(t=>t.n));
 root.append(el('div',{class:'card2'},el('h3',{},'Najczęściej blokowane domeny'),...(D.top.length?D.top.map(t=>el('div',{class:'tr'},el('span',{class:'nm'},t.host),el('span',{class:'bar'},el('i',{style:'width:'+Math.round(100*t.n/mx)+'%'})),el('span',{class:'n'},t.n.toLocaleString('pl-PL')))):[el('div',{class:'sub'},'Na razie brak danych – przeglądaj strony, a lista pojawi się tutaj.')])));
 const f=D.flags,items=[['Blokowanie reklam',f.ads],['Blokowanie trackerów',f.trackers],['Tylko HTTPS',f.https],['Global Privacy Control',f.gpc],['Czyszczenie śledzących parametrów',f.strip]];
 root.append(el('div',{class:'card2'},el('h3',{},'Ochrona'),el('div',{class:'fl'},items.map(x=>el('div',{class:'fi'},el('span',{class:'dot '+(x[1]?'ok':'no')},x[1]?'✓':'!'),x[0])))));
 root.append(el('div',{class:'acts'},el('button',{class:'b pri',onclick:()=>{location.href='https://gb.internal/settings#bezp';}},'Ustawienia bezpieczeństwa'),el('button',{class:'b',onclick:()=>{post({t:'privacy-reset'});D.total=0;D.top=[];draw();}},'Wyzeruj statystyki')));}
draw();
""";
        return Render("Raport prywatności", s, css, "", script, data);
    }

    // ================= SKLEP ROZSZERZEŃ =================
    public static string Store(Settings s)
    {
        var data = new { baseUrl = StoreManager.BaseUrl, installed = StoreManager.State(s) };
        const string css = """
.st{max-width:1120px;margin:0 auto;padding:34px 24px 90px}
.st h1{margin:0 0 4px;font-size:30px}.st .sub{opacity:.7;margin:0 0 22px}
.stbar{display:flex;gap:12px;flex-wrap:wrap;align-items:center;margin-bottom:18px}
.stbar input{flex:1;min-width:220px;background:var(--field);border:1px solid var(--edge);border-radius:14px;padding:11px 16px;color:inherit;outline:none;font:inherit}
.stbar input:focus{border-color:var(--accent)}
.chips{display:flex;gap:8px;flex-wrap:wrap;margin-bottom:22px}
.chp{padding:8px 16px;border-radius:999px;background:var(--field);border:1px solid var(--edge);cursor:pointer;font-size:13.5px;transition:all .18s}
.chp:hover{background:var(--hover)}.chp.on{background:var(--accent);color:#fff;border-color:transparent}
.sg{display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:18px}
.sc{background:var(--panel);border:1px solid var(--edge);border-radius:22px;overflow:hidden;display:flex;flex-direction:column;animation:fade .45s ease backwards;transition:transform .2s,box-shadow .2s;box-shadow:inset 0 1px 0 rgba(255,255,255,.08)}
.sc:hover{transform:translateY(-4px);box-shadow:0 22px 44px -26px rgba(0,0,0,.6),inset 0 1px 0 rgba(255,255,255,.12)}
.spv{width:100%;aspect-ratio:16/9;object-fit:cover;background:var(--field);display:block}
.sb{padding:14px 16px 16px;display:flex;flex-direction:column;gap:9px;flex:1}
.sh{display:flex;align-items:center;gap:10px}.sh b{font-size:16px;flex:1}
.tg{font-size:11px;padding:3px 9px;border-radius:999px;background:var(--field);opacity:.85}
.sd{font-size:13.5px;line-height:1.5;opacity:.85}.sm{font-size:12px;opacity:.55}
.sa{margin-top:auto;display:flex;gap:8px;flex-wrap:wrap;padding-top:6px}
.sx{display:flex;gap:6px;flex-wrap:wrap}.sx .th{width:62px;height:38px;object-fit:cover;border-radius:8px;cursor:pointer;transition:transform .15s}.sx .th:hover{transform:scale(1.08)}
.b.sm{padding:5px 11px;font-size:12px}
.ok{color:#3cbe78;font-size:13px}.on{color:#3cbe78;font-size:12px;font-weight:600}.off{opacity:.55;font-size:12px}.sx .th.on{outline:2px solid var(--accent);outline-offset:2px}
.actbar{display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-bottom:16px}.actbar .lbl{opacity:.65;font-size:13px}.chipa{padding:5px 12px;border-radius:999px;background:rgba(60,190,120,.16);color:#3cbe78;font-size:12.5px;font-weight:600}.msg{padding:14px 16px;border-radius:14px;background:var(--field);margin-bottom:16px}.msg.bad{border:1px solid #e6a23c}
.toast{position:fixed;left:50%;bottom:28px;transform:translateX(-50%);background:var(--panel);border:1px solid var(--edge);padding:11px 20px;border-radius:14px;box-shadow:0 16px 40px -16px rgba(0,0,0,.6);z-index:99;animation:fade .25s ease}
""";
        const string script = """
const BASE=D.baseUrl;let index=null,inst=D.installed||[],filter='all',query='',busy={},err='';
const TYPES=[['all','Wszystko'],['wallpapers','Tapety'],['themes','Motywy'],['presets','Układy'],['quicklinks','Ulubione'],['userscript','Funkcje'],['installed','Zainstalowane']];
const TNAME={wallpapers:'Tapety',themes:'Motywy',presets:'Układy',quicklinks:'Ulubione',userscript:'Funkcja'};
const root=el('div',{class:'st'});document.body.append(root);
const instOf=id=>inst.find(x=>x.id===id);
const kb=e=>Math.round((e.files||[]).reduce((a,f)=>a+f.size,0)/1024);
function toast(t){const n=el('div',{class:'toast'},t);document.body.append(n);setTimeout(()=>n.remove(),2600);}
const install=id=>{busy[id]=true;draw();post({t:'store-install',id:id});};
const remove=id=>post({t:'store-remove',id:id});
function extras(i){
 if(i.type==='wallpapers')return el('div',{class:'sx'},(i.files||[]).map(f=>el('img',{class:'th'+(f===i.activeFile?' on':''),title:'Ustaw jako tapetę',src:'https://gb.internal/store-file?id='+i.id+'&f='+encodeURIComponent(f),onclick:()=>post({t:'store-wall',id:i.id,f:f})})));
 if(i.type==='themes')return el('div',{class:'sx'},(i.themes||[]).map(t=>el('button',{class:'b sm'+(t.id===i.activeTheme?' pri':''),onclick:()=>post({t:'store-theme',id:t.id})},(t.id===i.activeTheme?'✓ W użyciu: ':'Użyj: ')+t.name)));
 if(i.type==='presets')return el('div',{class:'sx'},(i.presets||[]).map((n,k)=>el('button',{class:'b sm',onclick:()=>post({t:'store-apply',id:i.id,index:k})},'Zastosuj: '+n)));
 if(i.type==='quicklinks')return el('div',{class:'sx'},el('button',{class:'b sm',onclick:()=>post({t:'store-links',id:i.id})},'Dodaj '+(i.links||0)+' stron do ulubionych'));
 if(i.type==='userscript'){const c=el('input',{type:'checkbox'});c.checked=!!i.enabled;c.onchange=()=>post({t:'store-toggle',id:i.id,enabled:c.checked});return el('label',{class:'sx',style:'align-items:center;gap:8px;cursor:pointer'},c,el('span',{},i.enabled?'Włączone – działa na nowo otwieranych stronach':'Wyłączone'));}
 return null;}
function status(i,e){if(!i)return null;
 if(e.type==='userscript')return el('span',{class:i.enabled?'on':'off'},i.enabled?'● Włączone':'○ Wyłączone');
 if(e.type==='quicklinks')return el('span',{class:i.linksAdded?'on':'off'},i.linksAdded?'● Dodane ('+i.linksAdded+')':'○ Nie dodano');
 if(e.type==='presets')return el('span',{class:'off'},'Zainstalowane');
 return el('span',{class:i.active?'on':'off'},i.active?'● W użyciu':'○ Nieużywane');}
function actbar(){const act=inst.filter(x=>x.active);
 return el('div',{class:'actbar'},el('span',{class:'lbl'},'Aktywne teraz:'),...(act.length?act.map(x=>el('span',{class:'chipa'},'● '+x.name)):[el('span',{class:'lbl'},'brak')]));}
function card(e){const i=instOf(e.id),upd=i&&e.version&&i.version!==e.version;
 const pv=e.preview?el('img',{class:'spv',src:BASE+e.preview,loading:'lazy'}):el('div',{class:'spv'});
 const act=[];
 if(busy[e.id])act.push(el('button',{class:'b',disabled:'true'},'Instalowanie…'));
 else if(!i)act.push(el('button',{class:'b pri',onclick:()=>install(e.id)},'Zainstaluj'));
 else{if(upd)act.push(el('button',{class:'b pri',onclick:()=>install(e.id)},'Aktualizuj do '+e.version));act.push(el('span',{class:'ok'},'✓ Zainstalowano'));act.push(el('button',{class:'b',onclick:()=>remove(e.id)},'Usuń'));}
 const perm=e.type==='userscript'&&(e.permissions||[]).length?' · strony: '+e.permissions.map(p=>p==='*'?'wszystkie':p).join(', '):'';
 return el('div',{class:'sc'},pv,el('div',{class:'sb'},el('div',{class:'sh'},el('b',{},e.name),status(i,e),el('span',{class:'tg'},TNAME[e.type]||e.type)),
  el('div',{class:'sd'},e.description||''),el('div',{class:'sm'},'v'+(e.version||'?')+(e.author?' · '+e.author:'')+(kb(e)?' · '+kb(e)+' KB':'')+perm),
  i?extras(i):null,el('div',{class:'sa'},act)));}
function draw(){root.replaceChildren();
 root.append(el('h1',{},'Sklep rozszerzeń'),el('p',{class:'sub'},'Tapety, motywy, układy panelu i dodatkowe funkcje. Pliki są sprawdzane sumą kontrolną SHA-256.'));
 const q=el('input',{type:'text',placeholder:'Szukaj rozszerzeń…'});q.value=query;q.oninput=()=>{query=q.value;drawGrid();};
 root.append(el('div',{class:'stbar'},q,el('button',{class:'b',onclick:()=>{err='';index=null;draw();post({t:'store-load'});}},'Odśwież')));
 root.append(actbar());
 root.append(el('div',{class:'chips'},TYPES.map(t=>el('span',{class:'chp'+(filter===t[0]?' on':''),onclick:()=>{filter=t[0];draw();}},t[1]))));
 if(err)root.append(el('div',{class:'msg bad'},err));
 const g=el('div',{id:'grid'});root.append(g);drawGrid();}
function drawGrid(){const g=document.getElementById('grid');if(!g)return;g.replaceChildren();
 let list;
 if(filter==='installed')list=inst.map(i=>(index&&index.extensions.find(e=>e.id===i.id))||{id:i.id,name:i.name,type:i.type,version:i.version,description:'',author:'',files:[],permissions:[],preview:''});
 else if(!index){g.append(el('div',{class:'msg'},err?'':'Ładowanie sklepu…'));return;}
 else list=index.extensions.filter(e=>filter==='all'||e.type===filter);
 const w=query.trim().toLowerCase();
 if(w)list=list.filter(e=>((e.name||'')+' '+(e.description||'')+' '+((e.tags||[]).join(' '))).toLowerCase().includes(w));
 if(!list.length){g.append(el('div',{class:'msg'},filter==='installed'?'Nie masz jeszcze zainstalowanych rozszerzeń.':'Brak wyników.'));return;}
 g.append(el('div',{class:'sg'},list.map(card)));}
window.onMsg=m=>{
 if(m.t==='store-index'){index=m.index;inst=m.installed;err='';draw();}
 else if(m.t==='store-error'){err=m.msg;draw();}
 else if(m.t==='store-done'){delete busy[m.id];inst=m.installed;toast(m.msg);draw();}
 else if(m.t==='store-state'){inst=m.installed;draw();}
 else if(m.t==='toast')toast(m.text);};
draw();post({t:'store-load'});
""";
        return Render("Sklep rozszerzeń", s, css, "", script, data);
    }

    // ================= BRAK POŁĄCZENIA =================
    public static string Offline(Settings s, string kind, string url, string detail)
    {
        var data = new { kind, url, detail };
        const string css = """
.wz{min-height:100vh;display:flex;align-items:center;justify-content:center;padding:24px}
.card{max-width:600px;width:100%;background:var(--panel);border:1px solid var(--edge);border-radius:28px;padding:40px;text-align:center;animation:fade .5s ease both;backdrop-filter:blur(16px)}
.ico{width:84px;height:84px;margin:0 auto 14px;color:var(--accent);display:block;animation:pulse 2.4s ease-in-out infinite}
@keyframes pulse{0%,100%{transform:scale(1);opacity:.85}50%{transform:scale(1.07);opacity:1}}
h1{margin:0 0 10px;font-size:28px}p{line-height:1.6;opacity:.82;margin:0 0 10px}.code{font-family:Consolas,monospace;font-size:12px;opacity:.5;margin:16px 0 0;word-break:break-all}
.row{display:flex;gap:12px;flex-wrap:wrap;justify-content:center;margin-top:22px}.tips{text-align:left;margin:14px auto 0;max-width:430px;font-size:14px;opacity:.85;line-height:1.75;padding-left:20px}.st{margin-top:18px;font-size:13px;opacity:.7}
""";
        const string body = """<div class="wz"><div class="card"><svg class="ico" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12.55a11 11 0 0 1 5.17-2.39"/><path d="M1.42 9a16 16 0 0 1 4.7-2.88"/><path d="M8.53 16.11a6 6 0 0 1 6.95 0"/><path d="M12 20h.01"/><path d="M10.71 5.05A16 16 0 0 1 22.58 9"/><path d="M16.85 11.25A10.94 10.94 0 0 1 19 12.55"/><path d="M2 2l20 20"/></svg><h1 id="t"></h1><p id="d"></p><ul class="tips" id="tips"></ul><div class="row"><button class="b pri" id="retry">Spróbuj ponownie</button><button class="b" id="net">Ustawienia sieci</button></div><div class="st" id="st"></div><div class="code" id="c"></div></div></div>""";
        const string script = """
const M={offline:['Brak połączenia z internetem','Nie udało się połączyć z siecią, więc ta strona nie może zostać otwarta.',['Sprawdź, czy Wi‑Fi lub kabel sieciowy jest podłączony.','Wyłącz tryb samolotowy.','Zrestartuj router, jeśli inne urządzenia też nie mają internetu.']],
dns:['Nie znaleziono serwera','Nie można znaleźć adresu tej strony.',['Sprawdź, czy adres jest wpisany poprawnie.','Jeśli inne strony działają, problem dotyczy tylko tej witryny albo ustawień DNS.']],
timeout:['Strona nie odpowiada','Serwer zbyt długo nie odpowiadał.',['Spróbuj ponownie za chwilę.','Strona może być przeciążona lub chwilowo niedostępna.']],
refused:['Nie można połączyć się ze stroną','Serwer odrzucił połączenie lub jest nieosiągalny.',['Spróbuj ponownie za chwilę.','Sprawdź, czy zapora lub program antywirusowy nie blokuje połączenia.']]};
const m=M[D.kind]||M.refused;let host=D.url;try{host=new URL(D.url).hostname;}catch(e){}
t.textContent=m[0];d.textContent=m[1]+' ('+host+')';tips.replaceChildren(...m[2].map(x=>{const li=document.createElement('li');li.textContent=x;return li;}));c.textContent=D.detail||'';
const go=()=>{location.href=D.url;};retry.onclick=go;net.onclick=()=>post({t:'open-network'});
if(D.kind!=='offline')net.style.display='none';
addEventListener('online',()=>{st.textContent='Połączenie wróciło – otwieram stronę…';setTimeout(go,600);});
if(D.kind==='offline'&&!navigator.onLine){st.textContent='Gdy tylko internet wróci, otworzymy stronę automatycznie.';const iv=setInterval(()=>{if(navigator.onLine){clearInterval(iv);go();}},3000);}
""";
        return Render("Brak połączenia", s, css, body, script, data);
    }

    private static string D_Title(string kindTitle) => kindTitle == "cert" ? "Połączenie nie jest prywatne" : "Brak HTTPS";
}
