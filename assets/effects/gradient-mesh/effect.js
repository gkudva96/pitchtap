import{shader as V,color as t}from"../fx.js";const J={speed:{default:.06,min:0,max:.4,step:.01},lines:{default:0,min:0,max:16,step:1},warp:{default:.65,min:0,max:1,step:.01},relief:{default:.5,min:0,max:1,step:.01},softness:{default:.55,min:0,max:1,step:.01},joins:{default:1,min:0,max:1,step:1},angle:{default:-12,min:-90,max:90,step:1},tint:{default:.6,min:0,max:1,step:.01},calm:{default:.4,min:0,max:1,step:.01},calmX:{default:.25,min:0,max:1,step:.01},calmY:{default:.7,min:0,max:1,step:.01}},E=12,H=Array.from({length:E},(h,s)=>`  MESH_ADD(u_q${s}, u_k${s}, ${s}.0)`).join(`
`),I=`
// the warp in two octaves; its slopes are taken from the broad octave only (half the cost)
vec2 warpLo(vec2 q, float t) {
  return vec2(fx_noise(q * 0.85 + vec2(0.0, t * 0.13)), fx_noise(q * 0.85 + vec2(5.2, 1.3) - vec2(t * 0.11, 0.0)));
}
vec2 warpHi(vec2 q, float t) {
  return 0.45 * vec2(fx_noise(q * 1.9 + vec2(3.7, -t * 0.17)), fx_noise(q * 1.9 + vec2(-2.1 + t * 0.15, 6.4)));
}
#define MESH_ADD(Q, K, I) { vec2 c_ = Q.xy + Q.w * vec2(sin(t * (0.83 + 0.07 * I) + Q.z), sin(t * (0.61 + 0.09 * I) + Q.z * 1.7 + 1.3)); vec2 e_ = pw - c_; float w_ = exp(-dot(e_, e_) * is2); acc += w_ * K; ws += w_; }

void main() {
  vec2 uv = fx_uv();
  vec2 p = fx_p();
  float t = u_time * u_speed * 3.4 + u_seed * 0.0731;
  vec2 so = vec2(u_seed * 0.0131, u_seed * 0.0217);
  float px = 1.0 / u_res.y;                      // one canvas pixel in height units

  // the fold: a slow warp of the plane, and its slopes (for the light and for even line widths)
  float e = 0.02;
  float k = u_warp * 0.42;
  vec2 wl = warpLo(p + so, t);
  vec2 w = wl + warpHi(p + so, t);
  vec2 wx = (warpLo(p + so + vec2(e, 0.0), t) - wl) / e;
  vec2 wy = (warpLo(p + so + vec2(0.0, e), t) - wl) / e;
  vec2 pw = p + w * k;

  // Gaussian weights: smooth islands, no plateaus or seams
  float sg = u_sigma * (0.6 + 0.8 * u_softness);
  float is2 = 1.0 / (2.0 * sg * sg);
  vec3 acc = vec3(0.0);
  float ws = 1e-6;
${H}
  vec3 col = acc / ws;

  // light on the folds: the warp's slope along a light direction
  float slope = dot(wx * 0.6 + wy * 0.8, vec2(-0.8, 0.6));
  float rl = clamp(slope * u_relief * 1.4, -1.0, 1.0);
  col = mix(col, u_hi, max(rl, 0.0) * 0.4);
  col = mix(col, u_lo, max(-rl, 0.0) * 0.3);

  // the calm area for text: toward the ground colour, keeping a trace of the mesh
  // (wide, since text runs sideways)
  vec2 cd = (uv - vec2(u_calmX, u_calmY)) * vec2(u_res.x / u_res.y * 0.55, 1.0);
  float cr = 0.24 + 0.36 * u_calm;
  float m = (1.0 - smoothstep(cr * 0.4, cr, length(cd))) * min(1.0, u_calm * 2.2);
  col = mix(col, u_ground, m * 0.9);

  // the mesh: lines of the warped, turned grid, a constant width in pixels wherever the grid stretches
  if (u_lines > 0.5) {
    vec2 g = vec2(dot(pw, u_rot), dot(pw, vec2(-u_rot.y, u_rot.x))) * u_lines + so * 3.0;
    // gradients of the two grid coordinates (per height unit)
    mat2 J = mat2(1.0 + k * wx.x, k * wx.y, k * wy.x, 1.0 + k * wy.y);   // columns: d(pw)/dx, d(pw)/dy
    vec2 gu = vec2(dot(J[0], u_rot), dot(J[1], u_rot)) * u_lines;
    vec2 gv = vec2(dot(J[0], vec2(-u_rot.y, u_rot.x)), dot(J[1], vec2(-u_rot.y, u_rot.x))) * u_lines;
    vec2 f = abs(fract(g + 0.5) - 0.5);
    vec2 dpx = f / vec2(length(gu), length(gv)) / px;               // distance to the nearest line, px
    float lw = 0.55 * u_dpr;
    float line = max(1.0 - smoothstep(lw - 0.5, lw + 0.7, dpx.x), 1.0 - smoothstep(lw - 0.5, lw + 0.7, dpx.y));
    float rj = 1.9 * u_dpr;
    float join = u_joins * (1.0 - smoothstep(rj - 0.7, rj + 0.7, length(dpx)));
    float show = 1.0 - m;
    col = mix(col, u_line, line * u_lineA * show);
    col = mix(col, u_line, join * min(1.0, u_lineA * 3.2) * show);
  }
  fxColor = vec4(fx_dither(fx_rgb(col)), 1.0);
}
`,A=h=>t.lab(h)[0],d=(h,s)=>t.withLightness(h,Math.min(.98,Math.max(.04,s))),n=(h,s)=>t.saturate(h,s);function Q(h,s,v){const{bg:e,surface:$,ink:i,muted:p,accent:l}=h,c=s.tint,a=A(e),f=!(t.chroma(e)<.035)&&t.chroma(l)>.035&&t.hueDistance(e,l)>55;if(v==="dark"){const o=f?d(n(e,1.8),.6):l,w=Math.max(.55,A(o)),M=[t.mix(e,$,.4),n(t.mix(o,i,.55),.8),n(d(o,w-.04*(1-c)),1.05),n(d(t.mix(o,p,.3),a+.3),.9),n(d(o,a+.07),1.2),n(d(t.mix(e,o,.5),a+.18),1)];return{k:M,hi:t.mix(o,i,.75),lo:d(e,Math.max(.02,a-.03)),ground:M[0],line:t.mix(i,o,.25),lineA:.2}}if(v==="colour"){const o=A(i)>a?i:n(t.lighten(e,Math.min(.2,.98-a)),.5),w=f?t.mix(e,o,.3):l;return{k:[e,t.mix(e,o,.72),n(t.mix(e,w,.45+.35*c),1.05),n(t.lighten(e,.07),1.1),n(t.lighten(e,-.16),1),t.mix(e,o,.35)],hi:t.mix(e,o,.85),lo:t.lighten(e,-.22),ground:e,line:o,lineA:.24}}const r=f?d(n(e,1.4),a-.25):l,g=Math.min(a-.25,Math.max(.42,A(r))),_=[n(t.lighten(e,.02),1.05),n(d(e,Math.min(.985,a+.085)),.6),n(d(r,g+.05*(1-c)),1.05),n(t.mix(e,r,.42),1.25),n(d(r,g-.12),1),n(t.lighten(e,-.075),1.7)];return{k:_,hi:d(e,Math.min(.99,a+.1)),lo:n(d(r,g-.16),.9),ground:_[0],line:t.mix(i,r,.3),lineA:.16}}const D=[1,2,5,3,4,2,1,5,3,2,4,1];function X({palette:h,params:s,rng:v,kind:e,width:$,height:i}){const p=v,l=Q(h,s,e),c=$&&i?$/i:4/3,a=s.angle*Math.PI/180,x=4,f=3,r=c*1.2/x,g=1.2/f,_=[];for(let u=0;u<f;u++)for(let m=0;m<x;m++){let y=((m+.5)/x-.5)*c*1.2+(p()-.5)*r*.5,k=((u+.5)/f-.5)*1.2+(p()-.5)*g*.5;[y,k]=[y*Math.cos(a)-k*Math.sin(a),y*Math.sin(a)+k*Math.cos(a)],_.push([y,k])}const o=[(s.calmX-.5)*c,.5-s.calmY],w=u=>Math.hypot(u[0]-o[0],u[1]-o[1]),M=Math.floor(p()*D.length),b=_.map((u,m)=>D[(m+M)%D.length]),L=_.map((u,m)=>m).sort((u,m)=>w(_[u])-w(_[m]));b[L[0]]=0,w(_[L[1]])<.35&&(b[L[1]]=0);const q=a*.5+(p()-.5)*.3,j={u_sigma:Math.min(r,g)*.4,u_rot:[Math.cos(q),Math.sin(q)],u_hi:t.labVec(l.hi),u_lo:t.labVec(l.lo),u_ground:t.labVec(l.ground),u_line:t.labVec(l.line),u_lineA:l.lineA};return _.forEach((u,m)=>{j["u_q"+m]=[u[0],u[1],p()*6.283,.05+.05*p()],j["u_k"+m]=t.labVec(l.k[b[m]])}),j}export default{id:"gradient-mesh",name:"Gradient mesh",family:"mesh",params:J,mount(h,{palette:s,params:v,seed:e}){return V(h,{frag:I,schema:J,params:v,palette:s,seed:e,uniforms:X,maxDpr:1.25,still:6,fallback:({palette:$,params:i,kind:p})=>{const l=Q($,i,p),c=l.k,a=Math.round(i.calmX*100),x=Math.round(i.calmY*100),f=t.mix(c[0],l.line,l.lineA),r=i.lines>0?Math.round(400/i.lines):0;return`${r?`repeating-linear-gradient(0deg, ${f} 0 1px, transparent 1px ${r}px), repeating-linear-gradient(90deg, ${f} 0 1px, transparent 1px ${r}px), `:""}radial-gradient(38% 50% at ${a}% ${x}%, ${c[0]}, transparent 75%), radial-gradient(40% 55% at ${100-a}% ${100-x}%, ${c[2]}, transparent 72%), radial-gradient(36% 48% at ${(a+50)%100}% ${x}%, ${c[1]}, transparent 72%), radial-gradient(42% 50% at ${100-a}% ${x}%, ${c[4]}, transparent 72%), radial-gradient(40% 52% at ${a}% ${100-x}%, ${c[3]}, transparent 72%), ${c[5]}`}})}};
