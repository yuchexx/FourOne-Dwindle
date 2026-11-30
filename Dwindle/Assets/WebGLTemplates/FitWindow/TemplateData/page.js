// page around the game: colors from the game (PageTheme.cs) and the loading window; index.html calls Page.init()
var Page = (function () {
  // blend two #rrggbb colors
  function mix(c1, c2, t) {
    var a = parseInt(c1.slice(1), 16), b = parseInt(c2.slice(1), 16);
    var r = Math.round((a >> 16) + ((b >> 16) - (a >> 16)) * t), g = Math.round((a >> 8 & 255) + ((b >> 8 & 255) - (a >> 8 & 255)) * t), bl = Math.round((a & 255) + ((b & 255) - (a & 255)) * t);
    return "#" + ((1 << 24) | (r << 16) | (g << 8) | bl).toString(16).slice(1);
  }

  // Dark Purple until the game sends its colors; the last ones are remembered for the next visit
  var theme = { light: false, background: "#1C1E3B", accent: "#7C83F7", title: "#A9AEFF", start: "#F0C35A", startText: "#1C1E3B", button: "#DCDEF5", buttonText: "#1C1E3B", panel: "#2A2B52" };
  try { var saved = JSON.parse(localStorage.getItem("dwindle-page-theme")); if (saved && saved.background) theme = saved; } catch (e) {}

  // page colors from the game's: a deep theme color in Light mode, darker than the game in Dark
  function derive(t) {
    var L = !!t.light;
    return {
      css: {
        "--page": L ? mix(t.accent, "#000000", 0.3) : mix(t.background, "#000000", 0.38),
        "--title": t.title, "--footer-title": L ? "#FFFFFF" : t.title, "--game": t.background, "--frame": t.panel, "--diamond": t.start,
        "--button": t.start, "--button-text": t.startText,
        "--load-text": L ? mix(t.accent, "#000000", 0.2) : mix(t.title, t.panel, 0.25),
        "--shadow": L ? mix(t.background, t.accent, 0.5) : "#0E0F24",
        "--drop": L ? "0 8px 28px " + t.accent + "33" : "0 18px 60px #0008",
        "--win-drop": L ? "0 10px 30px " + t.accent + "40" : "0 14px 40px #0006"
      },
      load: { slot: L ? mix(t.panel, t.accent, 0.22) : mix(t.panel, "#000000", 0.28), acc: t.accent, second: t.start, tile: L ? "#FFFFFF" : t.button }
    };
  }
  var M = derive(theme);
  var dpr = window.devicePixelRatio || 1;

  // loading: 16 squares drift in and pack into a 4x4 tile as the game loads
  var loadP = 0, items = null, loadAnim = false, onDone = null;
  function square(c, x, y, s, color) {
    c.fillStyle = color; c.fillRect(x, y, s, s);
    if (theme.light && color === M.load.tile) { var e = Math.max(1, s * 0.07); c.strokeStyle = mix(theme.accent, "#FFFFFF", 0.35); c.lineWidth = e; c.strokeRect(x + e / 2, y + e / 2, s - e, s - e); } // white square: thin edge
  }
  function buildItems() {
    var s = 7, r = function () { s = s * 16807 % 2147483647; return s / 2147483647; };
    items = [];
    for (var i = 0; i < 16; i++) items.push({ x: i % 4, y: Math.floor(i / 4), a: r() * 6.283, d: 0.75 + r() * 0.35, shade: r(), v: 0 });
  }
  function drawLoad() {
    var cv = document.getElementById("load-board");
    if (!cv) return;
    var cw = cv.clientWidth, ch = cv.clientHeight;
    if (!cw || !ch) return;
    if (cv.width !== Math.round(cw * dpr)) { cv.width = Math.round(cw * dpr); cv.height = Math.round(ch * dpr); }
    if (!items) buildItems();
    var c = cv.getContext("2d"), L = M.load, n = items.length, busy = false;
    c.setTransform(dpr, 0, 0, dpr, 0, 0); c.clearRect(0, 0, cw, ch);
    for (var i = 0; i < n; i++) { // ease each square in once the load reaches it
      var q = items[i], target = i < loadP * n - 0.001 ? 1 : 0;
      q.v += (target - q.v) * 0.14; if (Math.abs(target - q.v) < 0.003) q.v = target; else busy = true;
    }
    if (onDone && !busy) { var then = onDone; onDone = null; setTimeout(then, 200); }
    var cs = ch * 0.21, ox = cw / 2 - cs * 2, oy = ch / 2 - cs * 2;
    c.fillStyle = L.slot;
    for (var g = 0; g < n; g++) c.fillRect(ox + items[g].x * cs + cs * 0.08, oy + items[g].y * cs + cs * 0.08, cs * 0.84, cs * 0.84);
    for (var j = 0; j < n; j++) {
      var it = items[j]; if (it.v <= 0) continue;
      var e = it.v * it.v * (3 - 2 * it.v), tx = ox + it.x * cs, ty = oy + it.y * cs;
      var sx = cw / 2 + Math.cos(it.a) * cw * 0.5 * it.d - cs / 2, sy = ch / 2 + Math.sin(it.a) * ch * 0.6 * it.d - cs / 2;
      c.globalAlpha = Math.min(1, it.v * 2.5);
      square(c, sx + (tx - sx) * e + cs * 0.08, sy + (ty - sy) * e + cs * 0.08, cs * 0.84, it.shade < 0.12 ? L.tile : it.shade < 0.3 ? L.second : L.acc);
    }
    c.globalAlpha = 1;
    if (busy) requestAnimationFrame(drawLoad); else loadAnim = false;
  }
  function wakeLoad() { if (!loadAnim) { loadAnim = true; requestAnimationFrame(drawLoad); } }
  window.showLoad = function (p) {
    var label = document.getElementById("load-label");
    if (label) label.textContent = "Loading " + Math.round(p * 100) + "%";
    if (p < loadP && items) { items.forEach(function (q) { q.v = 0; }); onDone = null; } // restarted
    loadP = p; drawLoad(); wakeLoad();
  };
  // close the window once the last square is in (at most 1.5 s)
  window.finishLoad = function (close) {
    var done = false, once = function () { if (!done) { done = true; close(); } };
    onDone = once; setTimeout(once, 1500); wakeLoad();
  };

  // loading title as wide as the tile
  function fitLogo() {
    var logo = document.getElementById("unity-logo"), cv = document.getElementById("load-board");
    if (!logo || !cv || !cv.clientHeight) return;
    var target = cv.clientHeight * 0.21 * 3.84;
    logo.style.fontSize = "30px"; var r = document.createRange(); r.selectNodeContents(logo); var w = r.getBoundingClientRect().width;
    if (w > 0) logo.style.fontSize = (30 * target / w) + "px";
  }

  function applyTheme() {
    M = derive(theme);
    for (var k in M.css) document.documentElement.style.setProperty(k, M.css[k]);
    setIcon(theme.start);
    drawLoad();
  }

  // tab icon: the title's diamond in the Start color (a new link, so every browser picks up the change)
  function setIcon(color) {
    var old = document.querySelector('link[rel="icon"]'), link = document.createElement("link");
    link.rel = "icon"; link.type = "image/svg+xml";
    link.href = "data:image/svg+xml," + encodeURIComponent("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 32 32'><path d='M16 1 31 16 16 31 1 16z' fill='" + color + "'/></svg>");
    if (old) old.parentNode.replaceChild(link, old); else document.head.appendChild(link);
  }

  return {
    init: function () {
      applyTheme();
      fitLogo(); if (document.fonts) document.fonts.ready.then(fitLogo);
      window.addEventListener("resize", function () { dpr = window.devicePixelRatio || 1; drawLoad(); });
    },
    // called by the game (PageTheme.jslib) whenever its palette changes
    setTheme: function (t) { if (!t || !t.background) return; theme = t; try { localStorage.setItem("dwindle-page-theme", JSON.stringify(t)); } catch (e) {} applyTheme(); }
  };
})();
