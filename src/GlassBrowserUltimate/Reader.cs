namespace GlassBrowserUltimate;

/// <summary>Widok czytnika: czysty, wygodny do czytania tekst artykułu nałożony na stronę.</summary>
internal static class Reader
{
    public static string Script(bool dark) => Js.Replace("/*DARK*/false", dark ? "true" : "false");

    private const string Js = """
(function(){
var ID='__gb_reader__',old=document.getElementById(ID);
if(old){old.remove();document.documentElement.style.overflow=old.getAttribute('data-ov')||'';return;}
var dark=/*DARK*/false;
function score(el){var ps=el.querySelectorAll('p'),n=0;for(var i=0;i<ps.length;i++){var t=(ps[i].innerText||'').trim();if(t.length>60)n+=t.length;}return n;}
var list=[].slice.call(document.querySelectorAll('article,[role=main],main,#content,.post,.entry-content,.article,.post-content,.content'));
var best=null,bs=-1;
list.forEach(function(c){var s=score(c);if(s>bs){bs=s;best=c;}});
if(bs<300){[].slice.call(document.querySelectorAll('div,section')).forEach(function(c){var s=score(c);if(s>bs){bs=s;best=c;}});}
var ALLOW={P:1,H1:1,H2:1,H3:1,H4:1,UL:1,OL:1,LI:1,BLOCKQUOTE:1,IMG:1,FIGURE:1,FIGCAPTION:1,A:1,B:1,STRONG:1,I:1,EM:1,CODE:1,PRE:1,BR:1,SPAN:1,SUP:1,SUB:1,HR:1};
var SKIP=/^(SCRIPT|STYLE|NOSCRIPT|IFRAME|FORM|BUTTON|INPUT|SELECT|TEXTAREA|NAV|ASIDE|FOOTER|HEADER|SVG|CANVAS|VIDEO|AUDIO|OBJECT|EMBED|DIALOG)$/;
function clean(src,dst){for(var n=src.firstChild;n;n=n.nextSibling){
 if(n.nodeType===3){dst.appendChild(document.createTextNode(n.nodeValue));continue;}
 if(n.nodeType!==1)continue;var t=n.tagName;if(SKIP.test(t))continue;
 var cs=getComputedStyle(n);if(cs.display==='none'||cs.visibility==='hidden')continue;
 if(ALLOW[t]){var c=document.createElement(t.toLowerCase());
  if(t==='IMG'){var u=n.currentSrc||n.src;if(!/^https?:/i.test(u))continue;c.src=u;c.alt=n.alt||'';}
  if(t==='A'&&/^https?:/i.test(n.href))c.href=n.href;
  clean(n,c);dst.appendChild(c);}else clean(n,dst);}}
var ov=document.createElement('div');ov.id=ID;ov.setAttribute('data-ov',document.documentElement.style.overflow||'');
var themes=[{bg:'#fbfbfd',fg:'#1d1d1f',bar:'rgba(255,255,255,.85)'},{bg:'#f4ecd8',fg:'#3b3226',bar:'rgba(244,236,216,.88)'},{bg:'#1c1c1e',fg:'#e8e8ea',bar:'rgba(28,28,30,.88)'}];
var ti=dark?2:0,fs=20,serif=true;
var st=document.createElement('style');
var bar=document.createElement('div');
bar.style.cssText='position:sticky;top:0;display:flex;gap:8px;justify-content:center;flex-wrap:wrap;padding:12px;backdrop-filter:blur(14px);border-bottom:1px solid rgba(128,128,128,.25);font:14px system-ui,sans-serif';
var art=document.createElement('div');
art.style.cssText='max-width:720px;margin:0 auto;padding:36px 24px 120px;line-height:1.7';
function paint(){var t=themes[ti];ov.style.cssText='position:fixed;inset:0;z-index:2147483647;overflow:auto;background:'+t.bg+';color:'+t.fg+';font-family:'+(serif?'Georgia,Cambria,serif':'system-ui,Segoe UI,sans-serif')+';';art.style.fontSize=fs+'px';bar.style.background=t.bar;bar.style.color=t.fg;}
function btn(txt,fn){var b=document.createElement('button');b.textContent=txt;b.style.cssText='border:1px solid rgba(128,128,128,.4);background:transparent;color:inherit;border-radius:10px;padding:6px 13px;cursor:pointer;font:inherit';b.onclick=fn;bar.appendChild(b);}
function key(e){if(e.key==='Escape'){e.stopPropagation();close();}}
function close(){ov.remove();st.remove();document.documentElement.style.overflow=ov.getAttribute('data-ov')||'';window.removeEventListener('keydown',key,true);}
btn('A\u2212',function(){fs=Math.max(14,fs-2);paint();});
btn('A+',function(){fs=Math.min(34,fs+2);paint();});
btn('Szeryfowa / bezszeryfowa',function(){serif=!serif;paint();});
btn('Motyw',function(){ti=(ti+1)%3;paint();});
btn('Zamknij (Esc)',close);
if(!best||bs<120){var m=document.createElement('p');m.textContent='Nie znaleziono artykułu na tej stronie.';art.appendChild(m);}
else{
 var h=document.createElement('h1');h.textContent=document.title;h.style.cssText='font-size:1.7em;line-height:1.25;margin:0 0 6px';art.appendChild(h);
 var by=document.createElement('div');by.textContent=location.hostname.replace(/^www\./,'');by.style.cssText='font:14px system-ui,sans-serif;opacity:.6;margin-bottom:26px';art.appendChild(by);
 clean(best,art);}
st.textContent='#'+ID+' img{max-width:100%;height:auto;border-radius:8px;margin:14px 0}#'+ID+' a{color:inherit;text-decoration:underline}#'+ID+' pre{overflow:auto;background:rgba(128,128,128,.15);padding:12px;border-radius:8px}#'+ID+' blockquote{border-left:3px solid rgba(128,128,128,.5);margin-left:0;padding-left:16px;opacity:.85}';
document.head.appendChild(st);ov.appendChild(bar);ov.appendChild(art);document.body.appendChild(ov);
document.documentElement.style.overflow='hidden';paint();window.addEventListener('keydown',key,true);
})();
""";
}
