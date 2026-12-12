import{shader as w,color as t,grainCSS as k}from"../fx.js";const b={horizon:{default:.45,min:.3,max:.7,step:.01},slope:{default:14,min:0,max:30,step:1},side:{default:0,min:-1,max:1,step:1},hillY:{default:.12,min:-.1,max:.35,step:.01},blur:{default:.6,min:0,max:1,step:.01},brush:{default:.6,min:0,max:1,step:.01},grain:{default:.03,min:0,max:.1,step:.005},drift:{default:.02,min:0,max:.2,step:.005},calm:{default:.4,min:0,max:1,step:.01},calmX:{default:.5,min:0,max:1,step:.01},calmY:{default:.55,min:0,max:1,step:.01}},M=`
// soft steps: plateaus joined by soft edges, so noise reads as separate dabs of paint
float dabs(float n, float k, float soft) {
  float q = n * k;
  return (floor(q) + smoothstep(0.5 - soft, 0.5 + soft, fract(q))) / k;
}
// brush dabs along direction d: long in d, narrow across it; about -1..1. off moves them in their own
// frame (off.x along the stroke), so a drift never shears them
float strokes(vec2 p, vec2 d, float len, float wid, vec2 off, float soft) {
  vec2 r = vec2(dot(p, d), dot(p, vec2(-d.y, d.x))) + off;
  float n = fx_noise(vec2(r.x * len, r.y * wid)) + 0.5 * fx_noise(vec2(r.x * len * 2.3, r.y * wid * 2.2) + 5.3);
  return dabs(n, 2.5, soft);
}

void main() {
  vec2 uv = fx_uv();
  float asp = u_res.x / u_res.y;
  vec2 p = vec2((uv.x - 0.5) * asp, uv.y);              // x centred, both in height units, y down
  float t = u_time * u_drift + u_seed * 0.0137;
  vec2 so = vec2(u_seed * 0.0213, u_seed * 0.0119);
  float bl = 0.25 + 0.75 * u_blur;
  float soft = 0.1 + 0.32 * u_blur;
  float hz = u_horizon;

  // the calm patch where text sits: wide, with a ragged edge like a cloud shadow or a bank of mist
  vec2 cd = (uv - vec2(u_calmX, u_calmY)) * vec2(asp * 0.45, 1.0);
  float cr = (0.2 + 0.32 * u_calm) * (1.0 + 0.4 * fx_fbm(p * vec2(1.4, 4.5) + so + vec2(t, 0.0)));
  float calm = (1.0 - smoothstep(cr * 0.45, cr, length(cd))) * min(1.0, u_calm * 2.5);
  float bk = u_brush * (1.0 - 0.85 * calm);

  // sky: deep at the top, lighter toward the horizon, a broad glow on the open side
  float sy = clamp(uv.y / hz, 0.0, 1.0);
  vec3 col = mix(u_skyTop, u_skyMid, smoothstep(0.0, 0.75, sy));
  col = mix(col, u_skyLow, pow(smoothstep(0.3, 1.0, sy), 1.5));
  vec2 sun = u_sun + vec2(0.16 * sin(t * 2.1), 0.0);
  vec2 ds = (p - sun) * vec2(0.45, 1.0);
  float glow = exp(-dot(ds, ds) * 5.0);
  col = mix(col, u_glow, glow * 0.65);
  // sky dabs: long and nearly level, a touch lighter and warmer where they catch the glow
  float sk = strokes(p, normalize(vec2(1.0, 0.1 * sin(p.x * 1.3 + so.x))), 1.2, 7.5, so + vec2(t * 0.5, 0.0), soft);
  col = mix(col, u_glow, clamp(sk, 0.0, 1.0) * 0.22 * bk * (0.3 + 0.7 * sy));
  col.x -= clamp(-sk, 0.0, 1.0) * 0.035 * bk;

  // far hills: a hazy band at the horizon, almost in focus
  float farY = hz + 0.035 * fx_fbm(vec2(p.x * 1.8 + 3.1, 1.7) + so) + 0.01 * fx_noise(vec2(p.x * 7.0, 4.0) + so);
  float wf = 0.003 + 0.01 * bl;
  vec3 farCol = mix(u_far, u_skyLow, 0.3 * glow);
  col = mix(col, farCol, smoothstep(farY - wf, farY + wf, uv.y));

  // a middle ridge, rising gently on the other side, a step deeper
  float hm = hz + 0.07 + u_dir * 0.1 * p.x + 0.035 * fx_fbm(vec2(p.x * 1.4 + 9.1, 2.3) + so);
  float wm = 0.005 + 0.025 * bl;
  vec3 midCol = mix(u_mid, u_near, smoothstep(hm, hm + 0.35, uv.y) * 0.5);
  float ms = strokes(p, normalize(vec2(1.0, u_dir * 0.1)), 2.2, 15.0, so + 3.0 + vec2(t * 0.1, 0.0), soft);
  midCol = mix(midCol, u_far, clamp(ms, 0.0, 1.0) * 0.35 * bk);
  col = mix(col, midCol, smoothstep(hm - wm, hm + wm, uv.y));

  // the near hill: one long diagonal, the most defocused plane, its crest lit
  float ta = tan(radians(u_slope));
  float hy = hz + u_hillY - u_dir * ta * p.x + 0.065 * fx_fbm(vec2(p.x * 1.1 + 7.3, 4.2) + so);
  float wn = 0.008 + 0.05 * bl;
  float near = smoothstep(hy - wn, hy + wn * 0.6, uv.y);
  float into = clamp((uv.y - hy) / 0.45, 0.0, 1.0);
  float sx = (p.x - sun.x) * 0.6;
  float lit = 0.6 + 0.4 * exp(-sx * sx);
  vec3 nearCol = mix(u_nearLit, u_near, smoothstep(0.0, 0.5, into / lit));
  nearCol = mix(nearCol, u_deep, smoothstep(0.4, 1.0, into));
  // brush: dabs along the slope that trade lit and shade tones, so the grass reads as paint
  vec2 dv = normalize(vec2(1.0, -u_dir * ta));
  float b = 0.7 * strokes(p, dv, 2.4, 15.0, so + 7.0 + vec2(t * 0.12, 0.0), soft)
          + 0.45 * strokes(p, normalize(dv + vec2(0.0, 0.3 * u_dir)), 5.0, 28.0, so + 11.0, soft);
  nearCol = mix(nearCol, u_nearLit, clamp(b, 0.0, 1.0) * 0.6 * bk * (1.0 - 0.6 * into));
  nearCol = mix(nearCol, u_deep, clamp(-b, 0.0, 1.0) * 0.5 * bk);
  col = mix(col, nearCol, near);

  // soft fall-off toward the lower corners, like a lens
  vec2 v = (uv - vec2(0.5, 0.42)) * vec2(1.0, 1.2);
  col.x -= 0.05 * smoothstep(0.4, 1.0, length(v));

  // the calm patch: lightness held on the page ground's side of the text colour (darker under light
  // text, lighter under dark text), colour drawn toward the ground
  float held = u_capDir > 0.0 ? max(col.x, u_cap) : min(col.x, u_cap);
  float lift = abs(held - col.x);
  col.x = mix(col.x, held, calm);
  col.yz = mix(col.yz, u_ground.yz, calm * min(0.85, 0.45 + 2.5 * lift));
  fxColor = vec4(fx_dither(fx_rgb(col)), 1.0);
}
`,v=s=>t.lab(s)[0],l=(s,m)=>t.withLightness(s,Math.min(.98,Math.max(.04,m))),n=(s,m)=>t.saturate(s,m);function y(s,m){const{bg:e,ink:r,muted:i,accent:d}=s,o=t.chroma(d)>.03?d:t.mix(r,i,.4),a=v(e);if(m==="dark")return{skyTop:t.mix(e,o,.05),skyMid:n(t.mix(e,o,.18),.9),skyLow:n(l(t.mix(o,r,.3),Math.max(.72,a+.5)),.85),glow:l(t.mix(r,o,.35),Math.max(.84,a+.6)),far:n(l(t.mix(o,i,.55),a+.3),.5),mid:n(l(t.mix(i,o,.3),a+.14),.45),nearLit:n(l(t.mix(o,i,.35),a+.26),.6),near:n(l(t.mix(e,i,.4),a+.07),.6),deep:l(e,a+.01),ground:e};if(m==="colour"){const h=t.chroma(o)>.04&&t.hueDistance(e,o)>55,f=v(r)>a?r:n(t.lighten(e,Math.min(.16,.98-a)),.5),p=h?o:t.lighten(e,-.2),g=Math.min(.8,Math.max(v(p),a+.12));return{skyTop:t.lighten(e,-.06),skyMid:e,skyLow:t.mix(e,f,.45),glow:t.mix(e,f,.72),far:n(t.mix(e,f,.22),.8),mid:n(t.lighten(e,-.1),.85),nearLit:n(l(p,g),.82),near:n(l(p,g-.24),.85),deep:t.mix(l(p,g-.38),t.lighten(e,-.2),.35),ground:e}}const u=n(t.mix(e,r,.12),.25),c=Math.min(.97,a+.05),x=Math.min(c-.28,Math.max(.52,v(o)+.12));return{skyTop:l(u,a-.07),skyMid:n(t.lighten(e,.02),.35),skyLow:n(l(e,c),.5),glow:l(e,Math.min(.99,a+.09)),far:n(l(t.mix(e,o,.3),c-.12),.5),mid:n(l(t.mix(e,o,.6),c-.22),.75),nearLit:n(l(t.mix(o,e,.3),x),1.3),near:n(l(o,x-.14),1.05),deep:n(l(o,x-.25),.95),ground:e}}function C({palette:s,params:m,rng:e,kind:r,width:i,height:d}){const o=y(s,r),a=i&&d?i/d:1.6,u=e,c=u()<.5?-1:1,x=m.side!==0?Math.sign(m.side):Math.abs(m.calmX-.5)>.12?m.calmX<.5?1:-1:c,h=t.lab(s.ink)[0]>t.lab(s.bg)[0],f=t.lab(s.bg)[0],p={u_dir:x,u_sun:[-x*a*(.16+.14*u()),m.horizon-.06-.06*u()],u_cap:h?f+(r==="dark"?.08:.03):f-.02,u_capDir:h?-1:1};for(const[g,_]of Object.entries(o))p["u_"+g]=t.labVec(_);return p}function L(s){const e=`url("data:image/svg+xml,${"<svg xmlns='http://www.w3.org/2000/svg' width='220' height='220'><filter id='g'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2' stitchTiles='stitch'/><feColorMatrix type='saturate' values='0'/><feComponentTransfer><feFuncA type='table' tableValues='1 1'/></feComponentTransfer></filter><rect width='100%' height='100%' filter='url(%23g)'/></svg>".replace(/</g,"%3C").replace(/>/g,"%3E").replace(/ /g,"%20")}")`,r=document.createElement("div");return r.className="fx-grain",r.setAttribute("aria-hidden","true"),Object.assign(r.style,{position:"absolute",inset:"0",zIndex:"-1",pointerEvents:"none",borderRadius:"inherit",backgroundImage:e,mixBlendMode:"soft-light",opacity:String(Math.min(1,s*9))}),r}export default{id:"painterly-landscape",name:"Painterly landscape",family:"mesh",params:b,mount(s,{palette:m,params:e,seed:r}){const i=w(s,{frag:M,schema:b,params:e,palette:m,seed:r,uniforms:C,maxDpr:.6,still:4,fallback:({palette:a,kind:u,params:c,rng:x})=>{const h=y(a,u),f=c.horizon*100,g=180+(c.side!==0?Math.sign(c.side):Math.abs(c.calmX-.5)>.12?c.calmX<.5?1:-1:x()<.5?-1:1)*(8+c.slope*.8);return`${k(.05)}, linear-gradient(${g}deg, transparent ${f+c.hillY*100-2}%, ${h.nearLit} ${f+c.hillY*100+4}%, ${h.near} ${f+c.hillY*100+22}%, ${h.deep}), linear-gradient(${h.skyTop}, ${h.skyMid} ${f*.6}%, ${h.skyLow} ${f-1}%, ${h.far} ${f+1}%, ${h.mid} ${f+9}%)`}});let d=null;const o=a=>{if(s.dataset.fxFallback||a.grain<=0){d?.remove(),d=null;return}if(!d){d=L(a.grain);const u=s.querySelector(":scope > canvas.fx-canvas");s.insertBefore(d,u?u.nextSibling:s.firstChild)}d.style.opacity=String(Math.min(1,a.grain*9))};return o({grain:e&&e.grain!=null?+e.grain:b.grain.default}),{pause:()=>i.pause(),resume:()=>i.resume(),redraw:()=>i.redraw(),set(a){const u=i.set(a);return o(u),u},setPalette:a=>i.setPalette(a),destroy(){i.destroy(),d?.remove(),d=null},get canvas(){return i.canvas},get info(){return i.info}}}};
