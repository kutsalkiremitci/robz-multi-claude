// Uygulama simgesini, README başlık görsellerini ve sosyal medya önizlemelerini üretir:
//   npm install && node scripts/render-banners.mjs
//   assets/icon.png        512×512, assets/logo.svg'den (şeffaf zemin)
//   docs/banner-<dil>.png  1280×640 (2x çizilir: 2560×1280), README'nin en üstünde
//   docs/og-<dil>.png      1200×630, bağlantı paylaşılınca görünen önizleme
// Diller: tr, en. Microsoft Edge'in başsız kipiyle çizer (Windows'ta zaten kurulu). Sağdaki terminal,
// `multi-claude add` komutunun gerçek çıktısıdır (renk seçici dahil).
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const EDGE = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!EDGE) throw new Error('Microsoft Edge bulunamadı');

const file = (p) => pathToFileURL(join(root, p)).href;
const font = (subset) => file(`node_modules/@fontsource-variable/mona-sans/files/mona-sans-${subset}-standard-normal.woff2`);
if (!existsSync(join(root, 'node_modules/@fontsource-variable/mona-sans'))) throw new Error('Önce: npm install');

// The logo's two colors: orange M, blue C (two Claude profiles side by side).
const ACCENT = '#fb8f44';
const ACCENT2 = '#4493f8';

const TEXT = {
  tr: {
    eyebrow: 'Windows için açık kaynak Claude Desktop aracı',
    title: 'Claude Desktop’ta birden çok hesap, aynı anda',
    sub: 'Her hesap kendi penceresinde, kendi oturumu ve kendi rengiyle açılır. Resmî uygulamaya dokunmaz.',
    chips: ['Aynı anda açık', 'Ayrı oturumlar', 'Kendi rengi'],
    size: 50,
  },
  en: {
    eyebrow: 'Open-source Claude Desktop tool for Windows',
    title: 'Several Claude Desktop accounts, side by side',
    sub: 'Each account opens in its own window, with its own sign-in and its own color. The official app stays untouched.',
    chips: ['Side by side', 'Separate sign-ins', 'Own color'],
    size: 50,
  },
};

// The real console output of `multi-claude add` with its color picker (Windows Terminal colors).
const SWATCHES = [
  ['green', '#13a10e'], ['blue', '#0037da'], ['purple', '#881798'], ['red', '#c50f1f'],
  ['teal', '#3a96dd'], ['pink', '#b4009e'], ['gray', '#767676'], ['custom hex...', '#cccccc'],
];
const esc = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const terminal = () => [
  `<span class="ps">PS C:\\Users\\robz&gt;</span> <span class="cmd">multi-claude add Work</span>`,
  'Pick its color with the arrow keys, then press Enter:',
  ...SWATCHES.map(([name, color], i) => `${i === 1 ? '  &gt; ' : '    '}<i style="background:${color}"></i> ${esc(name)}`),
  '',
  '  <span class="ok">Claude Work is ready.</span>',
  '  Open it from the Desktop or the Start menu, then',
  '  right-click its taskbar button &gt; Pin to taskbar.',
  '  Claude Code: its own settings and sessions.',
  '',
  `<span class="ps">PS C:\\Users\\robz&gt;</span> <span class="cmd">multi-claude list</span>`,
  'Personal                  own',
  'Work             running  own',
  `<span class="ps">PS C:\\Users\\robz&gt;</span> <span class="caret"></span>`,
].join('\n');

function html(t, { width, height }) {
  const scale = width / 1280;
  return `<!doctype html><html><head><meta charset="utf-8"><style>
@font-face { font-family: 'Mona Sans'; font-weight: 200 900; font-stretch: 75% 125%; src: url('${font('latin')}') format('woff2'); unicode-range: U+0000-00FF, U+0131, U+2000-206F; }
@font-face { font-family: 'Mona Sans'; font-weight: 200 900; font-stretch: 75% 125%; src: url('${font('latin-ext')}') format('woff2'); unicode-range: U+0100-02BA; }
* { box-sizing: border-box; margin: 0; }
html, body { width: ${width}px; height: ${height}px; overflow: hidden; background: #0d1117; }
.stage { position: relative; width: 1280px; height: ${Math.round(height / scale)}px; transform: scale(${scale}); transform-origin: 0 0; overflow: hidden;
  font-family: 'Mona Sans', 'Segoe UI Variable Display', 'Segoe UI', sans-serif; color: #f0f6fc; -webkit-font-smoothing: antialiased;
  background: radial-gradient(700px 500px at 74% 30%, rgba(251,143,68,0.08), transparent 70%),
    radial-gradient(700px 500px at 92% 70%, rgba(68,147,248,0.09), transparent 70%), #0d1117; }
.text { position: absolute; left: 72px; top: 72px; width: 560px; }
.brand { display: flex; align-items: center; gap: 14px; font-size: 26px; font-weight: 700; font-stretch: 112%; }
.brand img { width: 48px; height: 48px; }
.eyebrow { margin-top: 52px; color: ${ACCENT}; font-family: 'Cascadia Code', 'Cascadia Mono', Consolas, monospace; font-size: 17px; letter-spacing: 0.02em; }
h1 { margin-top: 16px; font-size: ${t.size}px; line-height: 1.06; font-weight: 820; font-stretch: 125%; letter-spacing: -0.025em; text-wrap: balance; }
p { margin-top: 22px; max-width: 540px; color: #9198a1; font-size: 20px; line-height: 1.45; }
.chips { display: flex; flex-wrap: wrap; gap: 12px; margin-top: 34px; }
.chips span { display: inline-flex; align-items: center; gap: 10px; height: 44px; padding: 0 18px; border: 1px solid #3d444d; border-radius: 999px;
  background: #151b23; color: #f0f6fc; font-size: 18px; font-weight: 550; white-space: nowrap; }
.chips span::before { content: ''; width: 8px; height: 8px; border-radius: 50%; background: ${ACCENT}; }
.chips span:nth-child(2)::before { background: ${ACCENT2}; }
.repo { position: absolute; left: 72px; bottom: 44px; color: #6e7681; font-family: 'Cascadia Code', Consolas, monospace; font-size: 16px; }
.window { position: absolute; left: 676px; top: 92px; width: 540px; overflow: hidden; border: 1px solid #3d444d; border-radius: 12px;
  background: #0c0c0c; box-shadow: 0 30px 80px rgba(1, 4, 9, 0.9); }
.bar { display: flex; align-items: center; height: 38px; border-bottom: 1px solid rgba(61,68,77,.7); background: #161b22; color: #9198a1; font-size: 13px; }
.tab { display: flex; align-items: center; gap: 8px; height: 100%; padding: 0 16px; background: #0c0c0c; border-right: 1px solid rgba(61,68,77,.7); color: #f0f6fc; }
.tab b { width: 14px; height: 14px; border-radius: 3px; background: #012456; border: 1px solid #2f6fbf; }
.dots { margin-left: auto; display: flex; gap: 18px; padding-right: 16px; color: #6e7681; letter-spacing: 0.1em; }
pre { padding: 16px 18px 18px; color: #cccccc; font-family: 'Cascadia Mono', 'Cascadia Code', Consolas, monospace; font-size: 14.5px; line-height: 1.5; white-space: pre; }
pre i { display: inline-block; width: 30px; height: 15px; vertical-align: -2px; }
pre .ps { color: #cccccc; } pre .cmd { color: #f9f1a5; } pre .ok { color: #16c60c; }
pre .caret { display: inline-block; width: 9px; height: 17px; vertical-align: -3px; background: #cccccc; }
.line { position: absolute; left: 0; right: 0; bottom: 0; height: 6px; background: linear-gradient(90deg, ${ACCENT} 0 50%, ${ACCENT2} 50% 100%); }
</style></head><body><div class="stage">
  <div class="text">
    <div class="brand"><img src="${file('assets/logo.svg')}" alt="">Robz Multi Claude</div>
    <div class="eyebrow">${t.eyebrow}</div>
    <h1>${t.title}</h1>
    <p>${t.sub}</p>
    <div class="chips">${t.chips.map((chip) => `<span>${chip}</span>`).join('')}</div>
  </div>
  <div class="repo">github.com/kutsalkiremitci/robz-multi-claude</div>
  <div class="window"><div class="bar"><div class="tab"><b></b>Windows PowerShell</div><div class="dots">&#8212; &#9744; &#10005;</div></div><pre>${terminal()}</pre></div>
  <div class="line"></div>
</div></body></html>`;
}

function shoot(page, output, { width, height }, deviceScale, extra = []) {
  const work = mkdtempSync(join(tmpdir(), 'robz-multi-claude-'));
  const htmlFile = join(work, 'page.html');
  writeFileSync(htmlFile, page);
  execFileSync(
    EDGE,
    [
      '--headless=new',
      '--disable-gpu',
      '--hide-scrollbars',
      '--no-first-run',
      `--user-data-dir=${join(work, 'profile')}`,
      `--force-device-scale-factor=${deviceScale}`,
      `--window-size=${width},${height}`,
      '--virtual-time-budget=3000',
      ...extra,
      `--screenshot=${join(root, output)}`,
      pathToFileURL(htmlFile).href,
    ],
    { stdio: 'ignore', timeout: 60000 },
  );
  rmSync(work, { recursive: true, force: true, maxRetries: 10, retryDelay: 300 });
  console.log(output);
}

// The app icon: the logo on a transparent background.
const logo = readFileSync(join(root, 'assets/logo.svg'), 'utf8');
shoot(`<!doctype html><html><head><style>html,body{margin:0;width:512px;height:512px;background:transparent;overflow:hidden}svg{display:block}</style></head><body>${logo}</body></html>`,
  'assets/icon.png', { width: 512, height: 512 }, 1, ['--default-background-color=00000000']);

for (const lang of Object.keys(TEXT)) {
  shoot(html(TEXT[lang], { width: 1280, height: 640 }), `docs/banner-${lang}.png`, { width: 1280, height: 640 }, 2);
  shoot(html(TEXT[lang], { width: 1200, height: 630 }), `docs/og-${lang}.png`, { width: 1200, height: 630 }, 1);
}
