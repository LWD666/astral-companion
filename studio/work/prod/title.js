// 以绝对秒数取样。飘带使用 SVG 的 1600×900 坐标，字标装饰使用 PNG 的 1672×941 坐标。
(() => {
  'use strict';
  const W = 1672, H = 941;
  const mix = (a, b, t) => a + (b - a) * t;
  const unit = x => Math.min(1, Math.max(0, x));
  const smooth = (a, b, t) => {
    const u = unit((t - a) / (b - a));
    return u * u * (3 - 2 * u);
  };
  const pulse = (t, start, peak, end) => smooth(start, peak, t) * (1 - smooth(peak, end, t));

  // 按原图四条彩线在横向每隔 1/16 处的中心高度插值，让高光贴着印刷线走。
  const tracks = [
    ['#20acff', [601,612,623,631,638,641,642,638,629,616,597,571,555,536,523,513,508]],
    ['#12daba', [625,632,639,646,650,652,650,646,637,623,602,572,558,546,539,536,537]],
    ['#ff70ae', [650,654,658,661,663,662,660,654,645,630,607,572,563,556,554,558,566]],
    ['#a578ff', [676,677,678,679,678,676,672,665,655,639,614,572,566,566,571,581,597]]
  ];
  function height(row, x) {
    const u = 16 * x / W;
    if (u <= 0) return mix(row[0], row[1], u);
    if (u >= 16) return mix(row[15], row[16], u - 15);
    const i = Math.floor(u), f = u - i;
    const l = row[i], r = row[i+1];
    const a = (r - (row[i-1] ?? (2*l-r))) * .5;
    const b = ((row[i+2] ?? (2*r-l)) - l) * .5;
    return mix(l, r, f*f*(3-2*f)) + f*(1-f)*(a*(1-f) - b*f);
  }

  function create(canvas, wordImg, ribbonImg) {
    const c = canvas.getContext('2d');
    let disposed = false;
    function clear() {
      c.setTransform(1,0,0,1,0,0);
      c.clearRect(0, 0, canvas.width, canvas.height);
    }

    // 四芒星为实心尖角，周围仅渲染局部、带颜色的光晕，避免整幅提白。
    function star(x, y, size, alpha, color, angle = 0, aspect = 1) {
      if (alpha < .002 || size < .1) return;
      c.save();
      c.translate(x,y);
      c.rotate(angle);
      c.scale(size, size * aspect);
      c.globalAlpha *= alpha;
      const glow = c.createRadialGradient(0,0,0,0,0,1.85);
      glow.addColorStop(0, color + 'aa');
      glow.addColorStop(.35, color + '42');
      glow.addColorStop(1, color + '00');
      c.fillStyle = glow;
      c.fillRect(-1.86,-1.86,3.72,3.72);
      c.beginPath();
      c.moveTo(-1,0);
      c.quadraticCurveTo(-.08,-.055,0,-1.08);
      c.quadraticCurveTo(.055,-.075,1,0);
      c.quadraticCurveTo(.08,.055,0,1.08);
      c.quadraticCurveTo(-.055,.075,-1,0);
      c.fillStyle = '#ffffff';
      c.fill();
      c.lineWidth = .018;
      c.strokeStyle = color;
      c.stroke();
      c.restore();
    }

    // 曲线短尾，透明度与长度由调用方控制。仍可越过画边，防止走光在边框上停顿。
    function streak(x, length, yAt, ink, alpha, width) {
      if (alpha < .002 || x < -8 || x-length > W+8) return;
      c.save();
      c.globalAlpha *= alpha;
      const g = c.createLinearGradient(x-length,0,x,0);
      g.addColorStop(0,ink+'00');
      g.addColorStop(.58,ink+'a4');
      g.addColorStop(.87,'#ffffff');
      g.addColorStop(1,ink+'00');
      c.strokeStyle = g;
      c.lineWidth = width;
      c.lineCap = 'round';
      c.beginPath();
      c.moveTo(x-length,yAt(x-length));
      for (let j=1; j<=24; j++) {
        const px = x-length*(1-j/24);
        c.lineTo(px,yAt(px));
      }
      c.stroke();
      c.restore();
    }

    // 斜向柔边遮罩，在 x - slope*y 上取样。进出使用互补方向，从左下掠至右上。
    function veil(w, h, phase, slope, feather, leaving) {
      if (phase >= 1 && !leaving || phase <= 0 && leaving) return;
      const start = mix(-slope*h-feather, w, phase);
      const run = feather / (1 + slope*slope);
      const m = c.createLinearGradient(start,0,start+run,-slope*run);
      for (let i=0; i<=8; i++) {
        const a = smooth(0,1,i/8);
        m.addColorStop(i/8, 'rgba(0,0,0,'+(leaving ? a : 1-a)+')');
      }
      c.save();
      c.globalCompositeOperation = 'destination-in';
      c.fillStyle = m;
      c.fillRect(0,0,w,h);
      c.restore();
    }

    function ribbon(t) {
      // 1.96s 正好回到第 4 帧的 SVG 原始比例与星点坐标。
      const u = unit((t-1.6)/.36);
      const lead = 1-(1-u)*(1-u);
      const after = smooth(1.96,2.34,t);
      const scale = 1 + .21*(1-lead) + .36*after;
      c.save();
      c.scale(canvas.width/1600,canvas.height/900);
      c.save();
      c.translate(1074+154*after,572+61*(1-lead)-103*after);
      c.scale(scale,scale);
      c.globalAlpha = smooth(1.60,1.75,t) * (1-smooth(2.05,2.35,t));
      c.drawImage(ribbonImg,-1074,-572,1600,900);
      c.restore();
      if (u<1) {
        veil(1600,900, .58*u+.42*lead,.30,535,false);
        const x = mix(-150,1074, .56*u+.44*lead);
        const yAt = a => 701 - .037*a - .0000775*a*a;
        const strength = pulse(t,1.60,1.80,1.96);
        streak(x+28,370,yAt,'#ffb2dd',.82*strength,4.5);
        star(x,yAt(x),29+8*lead,strength,'#ffd280',-.21,.82);
      }
      c.restore();
    }

    // 只跟随原图上的羽尖弧线、持麦天环、字面切光和落笔星，不重绘文字与人物。
    function accents(t) {
      const sweep = smooth(2.16,2.56,t);
      if (sweep>0 && sweep<1) {
        const x = 495 + 255*sweep*sweep;
        const y = 501 - 412*sweep + 237*sweep*sweep;
        star(x,y,13,pulse(t,2.16,2.33,2.56),'#ffc865',.28-.65*sweep);
      }
      for (const [x,y,r,at,color] of [
        [461,561,13,2.247,'#43ceff'], [551,305,23,2.31,'#ffbc43'],
        [619,482,15,2.331,'#fff0c0'], [710,377,18,2.365,'#31d6ef'],
        [848,445,13,2.393,'#ffbe5e'], [968,489,22,2.44,'#ffc543'],
        [1148,455,14,2.49,'#ffbf50'], [1057,245,13,2.565,'#ffbd44'],
        [1102,275,8,2.613,'#69ddff'], [1204,318,16,2.68,'#29dce3'],
        [1216,490,19,2.795,'#27d4f7'], [1168,550,49,2.728,'#ffb53d']
      ]) {
        const a = pulse(t,at-.105,at,at+.15);
        star(x,y,r*(.45+.7*a),a*.92,color,(t-at)*1.5);
      }
      const shine = pulse(t,2.205,2.40,2.585);
      if (shine > 0) {
        // 在蓝色字形的切面上滚过一道窄的珠光，浅色底的对比度基本不变。
        c.save();
        const x = mix(336,1310,unit((t-2.205)/.38));
        const band = c.createLinearGradient(x-79,457,x+79,505);
        band.addColorStop(0,'#ffffff00');
        band.addColorStop(.42,'#ffffff4d');
        band.addColorStop(.53,'#ffffff83');
        band.addColorStop(1,'#ffffff00');
        c.globalAlpha = shine*.83;
        c.fillStyle = band;
        c.fillRect(382,286,874,338);
        c.restore();
      }
    }

    function music(t, exit) {
      const k = exit ? (t-2.88)/.32 : (t-2.155)/.795;
      const alpha = exit ? pulse(t,2.88,3.05,3.20) : pulse(t,2.155,2.47,2.95);
      if (alpha <= 0) return;
      for (let i=0; i<tracks.length; i++) {
        const [ink, row] = tracks[i];
        const x = mix(-150,W+345,k) - i*(exit ? 28 : 71);
        const yAt = px => height(row,px) - (exit ? 168*k*k : 0);
        const len = (exit ? 410 : 246) - i*16;
        streak(x,len,yAt,ink,alpha*.26,exit ? 12 : 7);
        streak(x,len,yAt,ink,alpha,exit ? 3.5 : 2.7);
        const head = x-len*.13;
        star(head,yAt(head),i===0 ? 17 : 10,alpha,ink,-.18,.75);
      }
    }

    function draw(t) {
      if (disposed) return;
      c.save();
      clear();
      if (!(t > 1.60 && t < 3.20)) {
        c.restore();
        return;
      }
      c.globalAlpha = 1;
      c.globalCompositeOperation = 'source-over';
      c.imageSmoothingEnabled = true;
      if (t <= 1.96) {
        ribbon(t);
        c.restore();
        return;
      }

      const entering = unit((t-1.96)/.40);
      const leaving = unit((t-2.88)/.32);
      c.scale(canvas.width/W,canvas.height/H);
      c.save();
      const scale = 1+.054*(1-smooth(1.96,2.45,t))+.034*leaving*leaving;
      c.translate(W*.5,H*.5);
      c.scale(scale,scale);
      c.translate(-W*.5,-H*.5);
      c.drawImage(wordImg,0,0,W,H);
      accents(t);
      music(t,false);
      c.restore();
      if (t < 2.36) {
        // 用 destination-over 把原飘带衬在扩开的新图下，避免两个完整场景反复叠亮。
        veil(W,H,entering,.56,800,false);
        c.setTransform(1,0,0,1,0,0);
        c.globalCompositeOperation = 'destination-over';
        ribbon(t);
      } else if (leaving > 0) {
        veil(W,H,leaving,.54,730,true);
        music(t,true);
      }
      c.restore();
    }

    function destroy() {
      if (disposed) return;
      disposed = true;
      c.save();
      clear();
      c.restore();
      wordImg = ribbonImg = null;
    }
    return {draw,destroy};
  }
  globalThis.SummerTitle = {create};
})();
