// Toma las capturas del README con Edge o Chrome sin interfaz, hablándole por el protocolo DevTools.
// No instala nada: usa el WebSocket que trae Node 22 o más reciente. La app tiene que estar corriendo
// (docker compose up -d --wait) y las capturas salen siempre igual porque usan los ejemplos que ya trae.
//
//   node docs/capturas/tomar-capturas.mjs [url] [carpeta] [formato]
//   por omisión: http://localhost:8082, la carpeta de este script y png (también acepta webp)
//
// Si no encuentra el navegador, dile cuál con la variable NAVEGADOR (la ruta del ejecutable).
import { spawn } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const base = (process.argv[2] ?? 'http://localhost:8082').replace(/\/$/, '');
const carpeta = resolve(process.argv[3] ?? dirname(fileURLToPath(import.meta.url)));
const formato = process.argv[4] === 'webp' ? 'webp' : 'png';
const ANCHO = 1200; // píxeles CSS: el ancho de un escritorio
const ESCALA = 2; // píxeles reales por píxel CSS: se ven nítidas también en pantallas de alta densidad

const pausa = (ms) => new Promise((resolver) => setTimeout(resolver, ms));

function buscarNavegador() {
  const archivos = process.env['ProgramFiles(x86)'];
  const programas = process.env.ProgramFiles;
  const candidatos = [
    process.env.NAVEGADOR,
    archivos && join(archivos, 'Microsoft/Edge/Application/msedge.exe'),
    programas && join(programas, 'Microsoft/Edge/Application/msedge.exe'),
    archivos && join(archivos, 'Google/Chrome/Application/chrome.exe'),
    programas && join(programas, 'Google/Chrome/Application/chrome.exe'),
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
    '/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge',
    '/usr/bin/google-chrome',
    '/usr/bin/chromium',
    '/usr/bin/chromium-browser',
    '/usr/bin/microsoft-edge',
  ];
  return candidatos.find((ruta) => ruta && existsSync(ruta));
}

const navegador = buscarNavegador();
if (!navegador) {
  console.error('No encontré Edge ni Chrome. Pon la ruta del ejecutable en la variable NAVEGADOR.');
  process.exit(1);
}

mkdirSync(carpeta, { recursive: true });
const perfil = mkdtempSync(join(tmpdir(), 'reporteador-capturas-'));
const proceso = spawn(
  navegador,
  [
    '--headless=new',
    '--remote-debugging-port=0',
    `--user-data-dir=${perfil}`,
    '--no-first-run',
    '--no-default-browser-check',
    '--hide-scrollbars',
    '--disable-extensions',
    '--lang=es-MX',
    'about:blank',
  ],
  { stdio: 'ignore' },
);

let ws;
try {
  // Con el puerto 0 el navegador elige uno libre y lo anota en este archivo.
  const archivoPuerto = join(perfil, 'DevToolsActivePort');
  let direccion;
  for (let i = 0; i < 200 && !direccion; i++) {
    if (existsSync(archivoPuerto)) {
      const [puerto, ruta] = readFileSync(archivoPuerto, 'utf8').trim().split(/\r?\n/);
      if (puerto && ruta) direccion = `ws://127.0.0.1:${puerto}${ruta}`;
    }
    if (!direccion) await pausa(100);
  }
  if (!direccion) throw new Error('El navegador no abrió el puerto de depuración.');

  ws = new WebSocket(direccion);
  await new Promise((resolver, rechazar) => {
    ws.addEventListener('open', resolver, { once: true });
    ws.addEventListener('error', () => rechazar(new Error('No pude conectar con el navegador.')), { once: true });
  });

  let contador = 0;
  const pendientes = new Map();
  const oyentes = new Set();
  ws.addEventListener('message', (evento) => {
    const mensaje = JSON.parse(evento.data);
    if (mensaje.id) {
      const espera = pendientes.get(mensaje.id);
      pendientes.delete(mensaje.id);
      if (mensaje.error) espera?.rechazar(new Error(`${espera.metodo}: ${mensaje.error.message}`));
      else espera?.resolver(mensaje.result);
    } else {
      for (const oyente of oyentes) oyente(mensaje);
    }
  });

  let sesion;
  const enviar = (metodo, params = {}, conSesion = true) =>
    new Promise((resolver, rechazar) => {
      const id = ++contador;
      pendientes.set(id, { resolver, rechazar, metodo });
      ws.send(JSON.stringify({ id, method: metodo, params, ...(conSesion && sesion ? { sessionId: sesion } : {}) }));
    });
  const esperarEvento = (metodo) =>
    new Promise((resolver) => {
      const oyente = (mensaje) => {
        if (mensaje.method === metodo && mensaje.sessionId === sesion) {
          oyentes.delete(oyente);
          resolver(mensaje.params);
        }
      };
      oyentes.add(oyente);
    });

  const { targetId } = await enviar('Target.createTarget', { url: 'about:blank' }, false);
  ({ sessionId: sesion } = await enviar('Target.attachToTarget', { targetId, flatten: true }, false));
  await enviar('Page.enable');
  await enviar('Runtime.enable');

  const evaluar = async (expresion) => {
    const { result, exceptionDetails } = await enviar('Runtime.evaluate', {
      expression: expresion,
      awaitPromise: true,
      returnByValue: true,
    });
    if (exceptionDetails) throw new Error(exceptionDetails.exception?.description ?? exceptionDetails.text);
    return result.value;
  };
  const esperar = async (expresion, descripcion, limiteMs = 20000) => {
    const limite = Date.now() + limiteMs;
    while (Date.now() < limite) {
      if (await evaluar(`Boolean(${expresion})`)) return;
      await pausa(100);
    }
    throw new Error(`Se acabó el tiempo esperando: ${descripcion}`);
  };

  const ponerVentana = (alto) =>
    enviar('Emulation.setDeviceMetricsOverride', { width: ANCHO, height: Math.round(alto), deviceScaleFactor: ESCALA, mobile: false });

  /** Abre una ruta con el tema indicado y espera a que la página y sus tipografías estén listas. */
  const abrir = async (ruta, tema, alto = 900) => {
    await enviar('Emulation.setEmulatedMedia', {
      features: [
        { name: 'prefers-color-scheme', value: tema },
        { name: 'prefers-reduced-motion', value: 'reduce' },
      ],
    });
    await ponerVentana(alto);
    const cargada = esperarEvento('Page.loadEventFired');
    const { errorText } = await enviar('Page.navigate', { url: base + ruta });
    if (errorText) throw new Error(`No pude abrir ${base + ruta} (${errorText}). ¿Está corriendo la app? docker compose up -d --wait`);
    await cargada;
    await esperar("document.querySelector('main h1')", 'el título de la página');
    await evaluar('document.fonts.ready.then(() => true)');
  };

  const listo = () => esperar("document.querySelector('app-tabla-reporte tbody tr')", 'la vista previa');

  const resultados = [];
  const guardar = async (nombre) => {
    await evaluar('document.activeElement?.blur?.()');
    await pausa(700);
    const archivo = `${nombre}.${formato}`;
    const { data } = await enviar('Page.captureScreenshot', { format: formato, fromSurface: true, ...(formato === 'webp' ? { quality: 88 } : {}) });
    const bytes = Buffer.from(data, 'base64');
    writeFileSync(join(carpeta, archivo), bytes);
    resultados.push({ archivo, kb: Math.round(bytes.length / 1024) });
  };

  // --- El inicio: qué hace, los ejemplos y los guardados ---
  await abrir('/', 'light');
  await esperar("document.querySelector('a.ejemplo')", 'los ejemplos');
  await ponerVentana(await evaluar('document.documentElement.scrollHeight'));
  await guardar('inicio');

  // --- El diseñador con un resumen y su gráfica de barras ---
  await abrir('/disenador?ejemplo=ventas-por-region', 'light', 980);
  await listo();
  await guardar('disenador');

  // --- La gráfica de líneas en tema oscuro ---
  await abrir('/disenador?ejemplo=tendencia-mensual', 'dark', 860);
  await listo();
  await guardar('disenador-oscuro');

  // --- Un detalle agrupado, con los filtros a la vista ---
  await abrir('/disenador?ejemplo=octubre-por-vendedor', 'light', 900);
  await listo();
  await evaluar(`(() => {
    for (const d of document.querySelectorAll('app-disenador details')) d.open = /Filtros|Grupos/.test(d.querySelector('summary').textContent);
    return true;
  })()`);
  await guardar('detalle');

  console.table(resultados);
} finally {
  ws?.close();
  proceso.kill();
  await pausa(500);
  try {
    rmSync(perfil, { recursive: true, force: true });
  } catch {
    // En Windows el navegador puede tardar en soltar su perfil temporal; se borra con los temporales.
  }
}
