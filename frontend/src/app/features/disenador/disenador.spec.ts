import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';

import { registrarIconos } from '../../core/iconos';
import { CLAVE_DE_GUARDADOS } from '../../core/guardados';
import { Definicion } from '../../core/modelos';
import { CATALOGO, vistaDePrueba } from '../../testing/datos';
import { Disenador } from './disenador';

describe('diseñador', () => {
  let fixture: ComponentFixture<Disenador>;
  let http: HttpTestingController;
  let elemento: HTMLElement;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    registrarIconos(TestBed.inject(MatIconRegistry), TestBed.inject(DomSanitizer));
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => localStorage.clear());

  /** Deja correr las promesas y pinta. No usa `whenStable()`: las peticiones de la prueba se mantienen abiertas. */
  const refrescar = async (espera = 0) => {
    await new Promise((resolve) => setTimeout(resolve, espera));
    TestBed.tick();
  };

  /** La vista previa que se pidió más recientemente. */
  const pedidaVista = (): TestRequest => {
    const peticiones = http.match('/api/reportes/vista-previa').filter((p) => !p.cancelled);
    expect(peticiones.length).toBeGreaterThan(0);
    return peticiones.at(-1)!;
  };

  const abrir = async (inputs: { ejemplo?: string; guardado?: string } = {}) => {
    fixture = TestBed.createComponent(Disenador);
    for (const [nombre, valor] of Object.entries(inputs)) {
      fixture.componentRef.setInput(nombre, valor);
    }

    elemento = fixture.nativeElement;
    await refrescar();
    http.expectOne('/api/origenes').flush(CATALOGO);
    await refrescar();
  };

  const texto = (selector: string) => elemento.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  const boton = (clase: string) => elemento.querySelector<HTMLButtonElement>(`button.${clase}`)!;

  const cuerpo = (peticion: TestRequest) => JSON.parse(peticion.request.body as string) as Definicion;

  it('pide la vista previa de la definición inicial y la pinta', async () => {
    await abrir();
    await refrescar(50);

    const peticion = pedidaVista();
    expect(peticion.request.method).toBe('POST');
    expect(cuerpo(peticion).origen).toBe('ventas');
    peticion.flush(vistaDePrueba());
    await refrescar();

    expect(texto('.titulo-del-reporte h2')).toBe('Ventas por región');
    expect(texto('.cuenta-de-filas')).toContain('1 renglón');
    expect(boton('pdf').getAttribute('aria-disabled')).toBeNull();
    expect(boton('excel').getAttribute('aria-disabled')).toBeNull();
  });

  it('un reporte demasiado grande apaga el PDF y dice por qué', async () => {
    await abrir();
    await refrescar(50);
    pedidaVista().flush(vistaDePrueba({ filas: 43_000, pdf: { maximo: 5000, disponible: false } }));
    await refrescar();

    expect(boton('pdf').getAttribute('aria-disabled')).toBe('true');
    expect(texto('.limite')).toContain('El PDF admite hasta 5,000 renglones');
    expect(boton('excel').getAttribute('aria-disabled')).toBeNull();
  });

  it('los cambios se mandan después de una pausa y los errores caen en su filtro', async () => {
    await abrir();
    await refrescar(50);
    pedidaVista().flush(vistaDePrueba());
    await refrescar();

    const componente = fixture.componentInstance;
    const definicion = componente.definicion();
    componente.definicion.set({
      ...definicion,
      filtros: [
        { campo: 'fecha', operador: 'entre', valores: ['', ''] },
        { campo: 'total', operador: 'mayor', valores: ['abc'] },
      ],
    });
    await refrescar(100);
    expect(http.match('/api/reportes/vista-previa')).toHaveLength(0);
    await refrescar(450);

    const peticion = pedidaVista();
    // El filtro a medias no se manda: para la API, el de total es el filtro 0.
    expect(cuerpo(peticion).filtros).toEqual([{ campo: 'total', operador: 'mayor', valores: ['abc'] }]);
    peticion.flush(
      { title: 'Revisa la definición del reporte', errors: { 'filtros[0].valores': ['«abc» no es un número.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    await refrescar();

    const filtros = elemento.querySelectorAll('app-panel-filtros li');
    expect(filtros[0]!.querySelector('.error')).toBeNull();
    expect(filtros[1]!.querySelector('.error')?.textContent?.trim()).toBe('«abc» no es un número.');
    expect(boton('pdf').getAttribute('aria-disabled')).toBe('true');
  });

  it('carga un ejemplo antes de pedir nada y guarda el reporte en el navegador', async () => {
    await abrir({ ejemplo: 'tendencia' });
    expect(http.match('/api/reportes/vista-previa')).toHaveLength(0);

    http.expectOne('/api/ejemplos').flush([
      {
        clave: 'tendencia',
        nombre: 'Tendencia',
        descripcion: '',
        definicion: { titulo: 'Tendencia mensual', origen: 'ventas', modo: 'resumen', grupos: [{ campo: 'mes' }], columnas: [{ campo: 'total', agregacion: 'suma' }] },
      },
    ]);
    await refrescar(450);
    const peticion = pedidaVista();
    expect(cuerpo(peticion).titulo).toBe('Tendencia mensual');
    peticion.flush(vistaDePrueba({ titulo: 'Tendencia mensual' }));
    await refrescar();

    [...elemento.querySelectorAll<HTMLButtonElement>('.acciones button')].find((b) => b.textContent!.includes('Guardar'))!.click();
    await refrescar();
    const nombre = elemento.querySelector<HTMLInputElement>('form.guardar input')!;
    expect(nombre.value).toBe('Tendencia mensual');
    elemento.querySelector<HTMLButtonElement>('form.guardar button[type="submit"]')!.click();
    await refrescar();

    expect(texto('.aviso')).toBe('Guardado «Tendencia mensual» en este navegador.');
    expect(JSON.parse(localStorage.getItem(CLAVE_DE_GUARDADOS)!)).toHaveLength(1);
  });

  it('sin título no pide la vista previa', async () => {
    await abrir();
    await refrescar(50);
    pedidaVista().flush(vistaDePrueba());
    await refrescar();

    const componente = fixture.componentInstance;
    componente.definicion.set({ ...componente.definicion(), titulo: '  ' });
    await refrescar(450);

    expect(http.match('/api/reportes/vista-previa')).toHaveLength(0);
    expect(elemento.querySelector('#vista-previa')!.textContent).toContain('Escribe un título');
    expect(boton('excel').getAttribute('aria-disabled')).toBe('true');
  });
});
