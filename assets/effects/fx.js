export const VERSION="1.0.0";const T=typeof window<"u"&&typeof document<"u";export const config={maxDpr:1.75,maxLive:14,forceFallback:!1,forceWebGL1:!1,clock:null,adaptive:!0,base:null};const O=(e,t,n)=>Math.min(n,Math.max(t,e)),pe=e=>e<=.04045?e/12.92:Math.pow((e+.055)/1.055,2.4),Me=e=>e<=.0031308?e*12.92:1.055*Math.pow(e,1/2.4)-.055;function Le(e){let t=String(e).trim().replace(/^#/,"");(t.length===3||t.length===4)&&(t=t.split("").map(r=>r+r).join(""));const n=parseInt(t.slice(0,6),16);if(!Number.isFinite(n))throw new Error(`fx: not a hex colour: ${e}`);return[(n>>16&255)/255,(n>>8&255)/255,(n&255)/255]}function Q(e){return"#"+e.slice(0,3).map(t=>Math.round(O(t,0,1)*255).toString(16).padStart(2,"0")).join("")}function j(e){return Array.isArray(e)||ArrayBuffer.isView(e)?[e[0],e[1],e[2]]:Le(e)}function Se(e){const[t,n,r]=e.map(pe),a=Math.cbrt(.4122214708*t+.5363325363*n+.0514459929*r),i=Math.cbrt(.2119034982*t+.6806995451*n+.1073969566*r),l=Math.cbrt(.0883024619*t+.2817188376*n+.6299787005*r);return[.2104542553*a+.793617785*i-.0040720468*l,1.9779984951*a-2.428592205*i+.4505937099*l,.0259040371*a+.7827717662*i-.808675766*l]}function Z([e,t,n]){const r=(e+.3963377774*t+.2158037573*n)**3,a=(e-.1055613458*t-.0638541728*n)**3,i=(e-.0894841775*t-1.291485548*n)**3;return[4.0767416621*r-3.3077115913*a+.2309699292*i,-1.2684380046*r+2.6097574011*a-.3413193965*i,-.0041960863*r-.7034186147*a+1.707614701*i]}const ge=e=>e.every(t=>t>=-1e-4&&t<=1+1e-4);function Ee(e){let t=Z(e);if(!ge(t)){const[n,r,a]=[O(e[0],0,1),e[1],e[2]];let i=0,l=1;for(let h=0;h<18;h++){const u=(i+l)/2;ge(Z([n,r*u,a*u]))?i=u:l=u}t=Z([n,r*i,a*i])}return t.map(n=>Me(O(n,0,1)))}const $=e=>Se(j(e)),X=e=>Q(Ee(e));function I(e){const[t,n,r]=$(e);return[t,Math.hypot(n,r),(Math.atan2(r,n)*180/Math.PI+360)%360]}function K([e,t,n]){const r=n*Math.PI/180;return X([e,t*Math.cos(r),t*Math.sin(r)])}function ee(e){const[t,n,r]=j(e).map(pe);return .2126*t+.7152*n+.0722*r}export const color={rgb:j,hex:e=>Q(j(e)),lab:$,fromLab:X,lch:I,fromLch:K,mix(e,t,n=.5){const r=$(e),a=$(t);return X(r.map((i,l)=>i+(a[l]-i)*n))},lighten(e,t=.08){const[n,r,a]=$(e);return X([O(n+t,0,1),r,a])},darken(e,t=.08){return color.lighten(e,-t)},saturate(e,t=1.2){const[n,r,a]=I(e);return K([n,r*t,a])},adjust(e,{l:t=0,c:n=1,h:r=0}={}){const[a,i,l]=I(e);return K([O(a+t,0,1),i*n,(l+r+360)%360])},withLightness(e,t){const[,n,r]=I(e);return K([O(t,0,1),n,r])},luminance:ee,contrast(e,t){const n=ee(e),r=ee(t);return(Math.max(n,r)+.05)/(Math.min(n,r)+.05)},isDark:e=>$(e)[0]<.6,chroma:e=>I(e)[1],hueDistance(e,t){const n=I(e),r=I(t);if(n[1]<.03||r[1]<.03)return 0;const a=Math.abs(n[2]-r[2])%360;return a>180?360-a:a},readable(e,...t){return t.reduce((n,r)=>color.contrast(e,r)>color.contrast(e,n)?r:n)},vec3:e=>j(e),labVec:e=>$(e)};const Ae={bg:"#ffffff",surface:"#f4f4f4",ink:"#111111",muted:"#6b6b6b",accent:"#1a4be0",accentInk:"#ffffff"};export function normalizePalette(e){e=e||{};const t=color.hex(e.bg||e.paper||Ae.bg),n=color.hex(e.ink||e.text||(color.isDark(t)?"#f2f2f2":"#111111"));return{bg:t,surface:color.hex(e.surface||color.mix(t,n,.05)),ink:n,muted:color.hex(e.muted||color.mix(n,t,.45)),accent:color.hex(e.accent||n),accentInk:color.hex(e.accentInk||e["accent-ink"]||t)}}export function paletteKind(e){const[t,n]=I(normalizePalette(e).bg);return n>.07?"colour":t<.55?"dark":"light"}let E=null;function Ce(e){if(e=(e||"").trim(),!e)return null;if(/^#[0-9a-f]{3,8}$/i.test(e))return color.hex(e);if(!T)return null;E=E||document.createElement("canvas").getContext("2d",{willReadFrequently:!0}),E.canvas.width=E.canvas.height=1,E.clearRect(0,0,1,1),E.fillStyle="#000",E.fillStyle=e,E.fillRect(0,0,1,1);const t=E.getImageData(0,0,1,1).data;return Q([t[0]/255,t[1]/255,t[2]/255])}export function readPalette(e){if(!T)return normalizePalette();const t=getComputedStyle(e||document.documentElement),n=(...r)=>{for(const a of r){const i=Ce(t.getPropertyValue(a));if(i)return i}};return normalizePalette({bg:n("--fx-bg","--bg","--paper"),surface:n("--fx-surface","--surface"),ink:n("--fx-ink","--ink","--text"),muted:n("--fx-muted","--muted"),accent:n("--fx-accent","--accent"),accentInk:n("--fx-accent-ink","--accent-ink")})}export function hashSeed(e){if(typeof e=="number"&&Number.isFinite(e))return Math.abs(Math.floor(e))%1e4;let t=2166136261;for(const n of String(e??""))t^=n.charCodeAt(0),t=Math.imul(t,16777619);return(t>>>0)%1e4}export function rng(e){let t=hashSeed(e)*2654435761>>>0||1;return()=>{t=t+1831565813>>>0;let n=t;return n=Math.imul(n^n>>>15,n|1),n^=n+Math.imul(n^n>>>7,n|61),((n^n>>>14)>>>0)/4294967296}}export function resolveParams(e,t){const n={};for(const[r,a]of Object.entries(e||{})){let i=t&&t[r]!=null&&t[r]!==""?Number(t[r]):a.default;Number.isFinite(i)||(i=a.default),a.min!=null&&(i=Math.max(a.min,i)),a.max!=null&&(i=Math.min(a.max,i)),a.step&&(i=Math.round((i-(a.min||0))/a.step)*a.step+(a.min||0)),n[r]=+i.toFixed(6)}return n}const be=[[.18,.78],[.82,.78],[.18,.22],[.82,.22],[.5,.85],[.5,.15],[.12,.5],[.88,.5],[.5,.5]],Fe={orbX:[.3,.7],orbY:[.35,.65],originX:[.05,.95],x:[.25,.75],splitX:[.25,.75],splitY:[.3,.7]},Pe={ridgeline:{focus:[.4,.6]},"gradient-mesh":{angle:[-60,60]},"silk-folds":{angle:[-60,60]},"line-engraving":{angle:[0,180]},"halftone-screen":{angle:[15,75]},"painterly-landscape":{horizon:[.4,.5],hillY:[.04,.22]}};export function compose(e,t,n){const r=e.params||{},a={...t||{}},i=u=>a[u]!=null&&a[u]!=="",l=rng(`compose:${e.id}:${n}`);if(r.calmX&&r.calmY&&!i("calmX")&&!i("calmY")){const[u,s]=be[Math.floor(l()*be.length)];a.calmX=Math.min(1,Math.max(0,u+(l()-.5)*.08)),a.calmY=Math.min(1,Math.max(0,s+(l()-.5)*.08))}const h={...Fe,...Pe[e.id]||{}};for(const[u,[s,o]]of Object.entries(h))r[u]&&!i(u)&&(a[u]=s+l()*(o-s));return a}export function grainCSS(e=.08,t=.85){return`url("data:image/svg+xml,${`<svg xmlns='http://www.w3.org/2000/svg' width='180' height='180'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='${t}' numOctaves='2' stitchTiles='stitch'/><feColorMatrix values='0 0 0 0 0.5  0 0 0 0 0.5  0 0 0 0 0.5  0 0 0 ${e*2.2} 0'/></filter><rect width='100%' height='100%' filter='url(%23n)'/></svg>`.replace(/"/g,"'").replace(/</g,"%3C").replace(/>/g,"%3E").replace(/ /g,"%20")}")`}export function fallbackCSS(e,{at:t="78% 18%",tint:n=.32}={}){const r=normalizePalette(e),a=color.mix(r.bg,r.accent,n),i=color.mix(r.bg,r.ink,color.isDark(r.bg)?.1:.06);return`${grainCSS(color.isDark(r.bg)?.05:.07)}, radial-gradient(70% 90% at ${t}, ${a}, transparent 72%), radial-gradient(80% 100% at 12% 96%, ${i}, transparent 70%), ${r.bg}`}const te=new Set,H=T&&window.matchMedia?window.matchMedia("(prefers-reduced-motion: reduce)"):null;export function lifecycle(e,{draw:t,still:n=3,fps:r=60,rootMargin:a="12% 0px",onShow:i,onHide:l,idle:h}={}){if(!T)throw new Error("fx.lifecycle needs a browser");let u=!1,s=!1,o=!1,x=0,d=0,w=1e9,B=0;const D=()=>!!(H&&H.matches),k=()=>config.clock!=null?+config.clock:D()?n:B,C=()=>!o&&!u&&s&&!document.hidden&&config.clock==null&&!D()&&!(h&&h()),q=1/Math.max(1,r)-.004;function L(y){if(x=0,!C())return;const b=d?Math.min((y-d)/1e3,.1):0;d=y,B+=b,w+=b,(b===0||r>=60||w>=q)&&(t(B,w>1e8?0:w),w=0),x=requestAnimationFrame(L)}function _(){o||(C()?x||(d=0,x=requestAnimationFrame(L)):(x&&(cancelAnimationFrame(x),x=0),s&&!document.hidden&&t(k(),0)))}const F=new IntersectionObserver(y=>{const b=y[y.length-1],M=s;s=b.isIntersecting,s&&!M&&i&&i(),!s&&M&&l&&l(),_()},{rootMargin:a});F.observe(e);const P=()=>_();document.addEventListener("visibilitychange",P),H&&H.addEventListener?.("change",P);const g={sync:_,pause(){u=!0,_()},resume(){u=!1,_()},redraw(){s&&!o&&t(k(),0)},destroy(){o=!0,x&&cancelAnimationFrame(x),F.disconnect(),document.removeEventListener("visibilitychange",P),H&&H.removeEventListener?.("change",P),te.delete(g)},get time(){return k()},get visible(){return s},get running(){return C()}};return te.add(g),g}export function setClock(e){config.clock=e==null||e===""?null:+e;for(const t of te)t.sync()}export const GLSL_LIB=`
#if __VERSION__ >= 300
out vec4 fxColor;
uint fx_u32(uint x) { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16; return x; }
// integer hash of a lattice point (p is floored), 0..1
float fx_hash(vec2 p) {
  uvec2 q = uvec2(ivec2(floor(p)) + ivec2(8192));
  return float(fx_u32(q.x + fx_u32(q.y + fx_u32(uint(u_seed) + 1u)))) * (1.0 / 4294967295.0);
}
#else
#define fxColor gl_FragColor
#define texture texture2D
// float-only scramble (no sine, so no streaks on GPUs with coarse sin); repeats every 1024 cells
float fx_hash(vec2 p) {
  p = mod(floor(p), 1024.0);
  vec3 q = fract(vec3(p.x, p.y, p.x + p.y) * vec3(0.1031, 0.11369, 0.13787) + fract(u_seed * 0.00731));
  q += dot(q, q.yzx + 31.32);
  return fract((q.x + q.y) * q.z);
}
#endif
const float FX_TAU = 6.28318530718;
vec2 fx_hash2(vec2 p) { return vec2(fx_hash(p), fx_hash(p + vec2(37.0, 91.0))); }
// value noise, 0..1
float fx_vnoise(vec2 p) {
  vec2 i = floor(p), f = fract(p);
  vec2 u = f * f * (3.0 - 2.0 * f);
  float a = fx_hash(i), b = fx_hash(i + vec2(1.0, 0.0)), c = fx_hash(i + vec2(0.0, 1.0)), d = fx_hash(i + vec2(1.0, 1.0));
  return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}
// gradient noise, about -0.7..0.7, smooth (quintic)
vec2 fx_grad(vec2 i) { float a = fx_hash(i) * FX_TAU; return vec2(cos(a), sin(a)); }
float fx_noise(vec2 p) {
  vec2 i = floor(p), f = fract(p);
  vec2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
  float a = dot(fx_grad(i), f);
  float b = dot(fx_grad(i + vec2(1.0, 0.0)), f - vec2(1.0, 0.0));
  float c = dot(fx_grad(i + vec2(0.0, 1.0)), f - vec2(0.0, 1.0));
  float d = dot(fx_grad(i + vec2(1.0, 1.0)), f - vec2(1.0, 1.0));
  return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}
// three octaves of gradient noise, about -0.8..0.8
float fx_fbm(vec2 p) {
  float s = fx_noise(p);
  p = mat2(1.6, 1.2, -1.2, 1.6) * p + 11.3;
  s += 0.5 * fx_noise(p);
  p = mat2(1.6, 1.2, -1.2, 1.6) * p + 7.7;
  s += 0.25 * fx_noise(p);
  return s / 1.2;
}
// interleaved gradient noise of a pixel, 0..1 (cheap, blue-ish)
float fx_ign(vec2 px) { return fract(52.9829189 * fract(dot(px, vec2(0.06711056, 0.00583715)))); }
// film grain for this pixel, triangular -1..1; frame changes the pattern
float fx_grain(vec2 px, float frame) {
  vec2 o = vec2(frame * 41.0, frame * 73.0);
  return fx_hash(px + o) + fx_hash(px + o + vec2(1913.0, 2741.0)) - 1.0;
}
// ordered dither threshold of an 8x8 Bayer matrix, 0..1 (px in cells)
float fx_bayer2(vec2 a) { a = floor(a); return fract(a.x * 0.5 + a.y * a.y * 0.75); }
float fx_bayer4(vec2 a) { return fx_bayer2(0.5 * a) * 0.25 + fx_bayer2(a); }
float fx_bayer(vec2 a) { return fx_bayer4(0.5 * a) * 0.25 + fx_bayer2(a); }
// colour spaces: sRGB <-> linear <-> OKLab
vec3 fx_lin(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }
vec3 fx_srgb(vec3 c) { c = clamp(c, 0.0, 1.0); return mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c)); }
vec3 fx_oklab(vec3 srgb) {
  vec3 c = fx_lin(srgb);
  vec3 lms = vec3(dot(c, vec3(0.4122214708, 0.5363325363, 0.0514459929)),
                  dot(c, vec3(0.2119034982, 0.6806995451, 0.1073969566)),
                  dot(c, vec3(0.0883024619, 0.2817188376, 0.6299787005)));
  lms = pow(max(lms, vec3(0.0)), vec3(1.0 / 3.0));
  return vec3(dot(lms, vec3(0.2104542553, 0.7936177850, -0.0040720468)),
              dot(lms, vec3(1.9779984951, -2.4285922050, 0.4505937099)),
              dot(lms, vec3(0.0259040371, 0.7827717662, -0.8086757660)));
}
vec3 fx_rgb(vec3 lab) {
  vec3 lms = vec3(lab.x + 0.3963377774 * lab.y + 0.2158037573 * lab.z,
                  lab.x - 0.1055613458 * lab.y - 0.0638541728 * lab.z,
                  lab.x - 0.0894841775 * lab.y - 1.2914855480 * lab.z);
  lms = lms * lms * lms;
  vec3 c = vec3(dot(lms, vec3(4.0767416621, -3.3077115913, 0.2309699292)),
                dot(lms, vec3(-1.2684380046, 2.6097574011, -0.3413193965)),
                dot(lms, vec3(-0.0041960863, -0.7034186147, 1.7076147010)));
  return fx_srgb(c);
}
// perceptual mix of two sRGB colours
vec3 fx_mix(vec3 a, vec3 b, float t) { return fx_rgb(mix(fx_oklab(a), fx_oklab(b), t)); }
// add triangular dither of one 8-bit step: removes banding from smooth gradients
vec3 fx_dither(vec3 c) {
  float n = fx_hash(gl_FragCoord.xy + vec2(3.0, 7.0)) + fx_ign(gl_FragCoord.xy) - 1.0;
  return c + n / 255.0;
}
// 0..1 coordinates, y down (CSS-like), and centred coordinates scaled by height
vec2 fx_uv() { return vec2(gl_FragCoord.x / u_res.x, 1.0 - gl_FragCoord.y / u_res.y); }
vec2 fx_p() { return (gl_FragCoord.xy - 0.5 * u_res) / u_res.y; }
// soft calm area: 1 at 'at' (uv, y down), 0 beyond radius r (in height units)
float fx_calm(vec2 uv, vec2 at, float r) {
  vec2 d = (uv - at) * vec2(u_res.x / u_res.y, 1.0);
  return 1.0 - smoothstep(r * 0.35, r, length(d));
}
`;function Re(e){if(typeof e=="number"||typeof e=="boolean")return"float";const t=e&&e.length;if(t>=1&&t<=4)return["float","vec2","vec3","vec4"][t-1];throw new Error("fx: uniform values must be numbers or arrays of 2 to 4 numbers")}const Te=`#version 300 es
in vec2 a_pos;
void main() { gl_Position = vec4(a_pos, 0.0, 1.0); }`,Oe=`attribute vec2 a_pos;
void main() { gl_Position = vec4(a_pos, 0.0, 1.0); }`,Ie=["u_time","u_res","u_seed","u_dpr","u_mouse","u_c0","u_c1","u_c2","u_c3","u_c4","u_c5"],Be=["bg","surface","ink","muted","accent","accentInk"];function De(e,t,n){let r=e?`#version 300 es
`:"";r+=`#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif
`,r+=`uniform float u_time;
uniform vec2 u_res;
uniform float u_seed;
uniform float u_dpr;
uniform vec3 u_mouse;
`,r+=`uniform vec3 u_c0, u_c1, u_c2, u_c3, u_c4, u_c5;
`;for(const a of t)r+=`uniform float u_${a};
`;for(const[a,i]of Object.entries(n))r+=`uniform ${Re(i)} ${a};
`;return r}function _e(e,t,n,r){const a=e.createShader(t);if(e.shaderSource(a,n),e.compileShader(a),!e.getShaderParameter(a,e.COMPILE_STATUS)&&!e.isContextLost()){const i=e.getShaderInfoLog(a);throw e.deleteShader(a),new Error(`fx: ${r} shader did not compile
${i}`)}return a}let J=null;function Ge(){if(J==null){J=!1;try{const e=window.WebGLRenderingContext&&(document.createElement("canvas").getContext("webgl2")||document.createElement("canvas").getContext("webgl"));e&&(J=!0,e.getExtension("WEBGL_lose_context")?.loseContext())}catch{}}return J}const ve=()=>typeof window<"u"&&window.__tpGl||0,$e=()=>typeof window<"u"&&window.__tpGlMax||4,ne=e=>{typeof window<"u"&&(window.__tpGl=Math.max(0,ve()+e))};class qe extends Set{add(t){return this.has(t)||ne(1),super.add(t)}delete(t){const n=super.delete(t);return n&&ne(-1),n}clear(){ne(-this.size),super.clear()}}const A=new qe,re=()=>Math.min(config.maxLive,$e()-Math.max(0,ve()-A.size));function ae(e,t=0){if(A.size+t<=re())return;const n=[...A].filter(r=>r!==e&&!r.visible).sort((r,a)=>r.seen-a.seen);for(const r of n){if(A.size+t<=re())break;r.release()}}export function glBudget(e){return ae(e,1),A.add(e),()=>A.delete(e)}function ze(e,t){const n=getComputedStyle(e);n.position==="static"&&(e.style.position="relative"),n.isolation!=="isolate"&&(e.style.isolation="isolate");const r=n.backgroundColor;return e.dataset.fxOwnBg||!r||r==="transparent"||/rgba\(.*,\s*0\)$/.test(r)?(e.style.backgroundColor=t.bg,e.dataset.fxOwnBg="1",!0):!1}export function shader(e,t){if(!T)throw new Error("fx.shader needs a browser");const n=t.schema||{},r=Object.keys(n);let a=resolveParams(n,t.params),i=normalizePalette(t.palette);const l=hashSeed(t.seed??1),h=!!t.crisp,u=t.maxDpr??config.maxDpr;let s=null,o=null,x=!1,d=null,w=null,B={},D=!1,k=!0,C=0,q=0,L=1,_=1,F=!0,P=!1,g=!1,y={};const b=[0,0,0],M=[0,0,0],S={n:0,sum:0,warm:0},se=ze(e,i),ce=()=>({params:a,palette:i,seed:l,rng:rng(l),dpr:L*(h?1:_),width:C,height:q,kind:paletteKind(i),color}),V=()=>{y=t.uniforms?t.uniforms(ce())||{}:{},F=!0};V();const fe=Object.keys(y);function G(m){g=!0;const c=t.fallback?t.fallback(ce()):fallbackCSS(i);e.style.background=c,e.dataset.fxFallback=m,v.sync()}function Y(){if(A.delete(N),o&&!o.isContextLost())try{d&&o.deleteProgram(d),w&&o.deleteBuffer(w),o.getExtension("WEBGL_lose_context")?.loseContext()}catch{}s&&s.remove(),s=o=d=w=null,B={},P=!1}function W(){if(g)return;if(config.forceFallback)return G("forced");if(ae(N,1),A.size+1>re())return G("gl-budget");s=document.createElement("canvas"),s.className="fx-canvas",s.setAttribute("aria-hidden","true"),Object.assign(s.style,{position:"absolute",inset:"0",width:"100%",height:"100%",display:"block",zIndex:"-1",pointerEvents:"none",opacity:"0",transition:"opacity .5s ease",borderRadius:"inherit",imageRendering:h?"pixelated":"auto"});const m={alpha:!!t.alpha,antialias:!1,depth:!1,stencil:!1,premultipliedAlpha:!0,preserveDrawingBuffer:!1,powerPreference:"default"};if(o=config.forceWebGL1?null:s.getContext("webgl2",m),x=!!o,o||(o=s.getContext("webgl",m)||s.getContext("experimental-webgl",m)),!o)return s=null,G("no-webgl");try{const f=De(x,r,y)+GLSL_LIB+`
#line 1
`+t.frag,p=_e(o,o.VERTEX_SHADER,x?Te:Oe,"vertex"),U=_e(o,o.FRAGMENT_SHADER,f,"fragment");if(d=o.createProgram(),o.attachShader(d,p),o.attachShader(d,U),o.bindAttribLocation(d,0,"a_pos"),o.linkProgram(d),o.deleteShader(p),o.deleteShader(U),!o.getProgramParameter(d,o.LINK_STATUS)&&!o.isContextLost())throw new Error(`fx: link failed
`+o.getProgramInfoLog(d))}catch(f){return console.error(f.message),Y(),G("shader-error")}w=o.createBuffer(),o.bindBuffer(o.ARRAY_BUFFER,w),o.bufferData(o.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),o.STATIC_DRAW),o.enableVertexAttribArray(0),o.vertexAttribPointer(0,2,o.FLOAT,!1,0,0);for(const f of[...Ie,...r.map(p=>"u_"+p),...fe])B[f]=o.getUniformLocation(d,f);const c=s;s.addEventListener("webglcontextlost",f=>{f.preventDefault(),s===c&&(D=!0,setTimeout(()=>{s===c&&(Y(),k=!0,D=!1,v.visible&&(W(),z(!0)))},60))}),e.insertBefore(s,e.firstChild),D=!1,k=!1,F=!0,A.add(N),ae(N)}function R(m,c){const f=B[m];f&&(typeof c=="number"||typeof c=="boolean"?o.uniform1f(f,+c):c.length===2?o.uniform2f(f,c[0],c[1]):c.length===3?o.uniform3f(f,c[0],c[1],c[2]):c.length===4&&o.uniform4f(f,c[0],c[1],c[2],c[3]))}function ye(m,c){if(!g){if(k){if(!v.visible)return;W(),z(!1)}if(!(!o||D||!d)){if(N.seen=performance.now(),t.pointer&&c>0){const f=1-Math.exp(-c*7);for(let p=0;p<3;p++)b[p]+=(M[p]-b[p])*f}if(o.viewport(0,0,s.width,s.height),o.useProgram(d),F){Be.forEach((f,p)=>R("u_c"+p,color.vec3(i[f])));for(const f of r)R("u_"+f,a[f]);for(const f of fe)y[f]!=null&&R(f,y[f]);R("u_seed",l),F=!1}R("u_time",m),R("u_res",[s.width,s.height]),R("u_dpr",L*(h?1:_)),R("u_mouse",[b[0]*s.width,(1-b[1])*s.height,b[2]]),o.drawArrays(o.TRIANGLES,0,3),P||(P=!0,s.style.opacity="1"),config.adaptive&&!h&&c>0&&v.running&&ke(c)}}}function ke(m){if(S.warm<60){S.warm++;return}if(S.n++,S.sum+=m,S.n<90)return;const c=S.sum/S.n;S.n=S.sum=0;const f=Math.max(1/42,1.4/Math.min(60,Math.max(1,t.fps??60)));c>f&&_>.55&&(_=Math.max(.5,_*.82),z(!1))}function z(m){if(g){const xe=e.clientWidth,he=e.clientHeight;(xe!==C||he!==q)&&(C=xe,q=he,G(e.dataset.fxFallback||"fallback"));return}if(!s)return;const c=e.clientWidth,f=e.clientHeight;C=c,q=f,L=Math.min(window.devicePixelRatio||1,u);const p=h?1:_,U=Math.max(1,Math.round(c*L*p)),me=Math.max(1,Math.round(f*L*p));(s.width!==U||s.height!==me)&&(s.width=U,s.height=me,t.uniforms&&V(),F=!0),m!==!1&&v.redraw()}const le=m=>{const c=e.getBoundingClientRect();M[0]=O((m.clientX-c.left)/c.width,0,1),M[1]=O((m.clientY-c.top)/c.height,0,1),M[2]=1,b[2]===0&&(b[0]=M[0],b[1]=M[1])},ue=()=>{M[2]=0},N={seen:0,get visible(){return v.visible},release(){s&&!k&&(Y(),k=!0)}},v=lifecycle(e,{draw:ye,still:t.still??3,fps:t.fps??60,idle:()=>g,onShow(){N.seen=performance.now(),k&&!g&&(W(),z(!1))}});(config.forceFallback||!Ge())&&W();const de=new ResizeObserver(()=>z(!0));return de.observe(e),z(!1),t.pointer&&(e.addEventListener("pointermove",le,{passive:!0}),e.addEventListener("pointerleave",ue,{passive:!0})),{pause:()=>v.pause(),resume:()=>v.resume(),redraw:()=>v.redraw(),set(m){return a=resolveParams(n,{...a,...m}),V(),g&&G(e.dataset.fxFallback||"fallback"),v.redraw(),a},setPalette(m){i=normalizePalette(m),se&&(e.style.backgroundColor=i.bg),V(),g&&G(e.dataset.fxFallback||"fallback"),v.redraw()},destroy(){v.destroy(),de.disconnect(),e.removeEventListener("pointermove",le),e.removeEventListener("pointerleave",ue),Y(),g&&(e.style.background="",delete e.dataset.fxFallback),se&&(e.style.backgroundColor=i.bg)},get canvas(){return s},get info(){return{webgl:o?x?2:1:0,fallback:g?e.dataset.fxFallback:null,scale:_,dpr:L,size:s?[s.width,s.height]:null,running:v.running}}}}const oe=new Map,ie=new Map;export function register(e){if(!e||!e.id||typeof e.mount!="function")throw new Error("fx: an effect needs id and mount()");return oe.set(e.id,e),e}export function load(e){if(oe.has(e))return Promise.resolve(oe.get(e));if(!/^[a-z0-9][a-z0-9-]*$/.test(e))return Promise.reject(new Error(`fx: bad effect id "${e}"`));if(!ie.has(e)){const t=config.base||new URL("./",import.meta.url).href;ie.set(e,import(new URL(`${e}/effect.js`,t).href).then(n=>register(n.default)))}return ie.get(e)}export async function mount(e,t,{palette:n,params:r,seed:a}={}){const i=typeof t=="string"?await load(t):t;e.__fx&&e.__fx.destroy();const l=normalizePalette(n||readPalette(e)),h=a==null||a===""?Math.floor(Math.random()*1e4):a,u=resolveParams(i.params,compose(i,r,h)),s=i.mount(e,{palette:l,params:u,seed:h}),o={id:i.id,effect:i,el:e,seed:h,params:u,palette:l,pause:()=>s.pause(),resume:()=>s.resume(),destroy(){s.destroy(),e.__fx===o&&delete e.__fx,e.removeAttribute("data-fx-mounted")},set(x){return s.set?(o.params=s.set(resolveParams(i.params,{...o.params,...x}))||resolveParams(i.params,{...o.params,...x}),o):mount(e,i,{palette:o.palette,params:{...o.params,...x},seed:h})},setPalette(x){const d=normalizePalette({...o.palette,...x});return s.setPalette?(s.setPalette(d),o.palette=d,o):mount(e,i,{palette:d,params:o.params,seed:h})},get info(){return s.info||null}};return e.__fx=o,e.setAttribute("data-fx-mounted",i.id),o}function we(e){if(!e)return null;try{return JSON.parse(e)}catch{return console.warn("fx: bad JSON in data attribute",e),null}}export async function mountAll(e,t){if(!T)return[];e=e||document;const n=[...e.querySelectorAll("[data-fx]")];return e.matches&&e.matches("[data-fx]")&&n.unshift(e),Promise.all(n.filter(r=>!r.__fx).map(r=>{let a=t?normalizePalette(t):readPalette(r);const i=we(r.dataset.fxPalette);return i&&(a=normalizePalette({...a,...i})),mount(r,r.dataset.fx,{palette:a,params:we(r.dataset.fxParams),seed:r.dataset.fxSeed}).catch(l=>(console.warn(`fx: ${r.dataset.fx}:`,l),null))}))}export function unmountAll(e){if(T)for(const t of(e||document).querySelectorAll("[data-fx-mounted]"))t.__fx?.destroy()}export const get=e=>e.__fx||null;if(T&&document.querySelector("script[data-fx-auto]")){const e=()=>mountAll(document);document.readyState==="loading"?document.addEventListener("DOMContentLoaded",e,{once:!0}):e()}const Ne={VERSION,config,color,normalizePalette,paletteKind,readPalette,hashSeed,rng,resolveParams,compose,grainCSS,fallbackCSS,lifecycle,setClock,GLSL_LIB,shader,glBudget,register,load,mount,mountAll,unmountAll,get};export default Ne;
