import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';

import { App } from './app';
import { registrarIconos } from './core/iconos';

describe('App', () => {
  beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset['tema'];
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    registrarIconos(TestBed.inject(MatIconRegistry), TestBed.inject(DomSanitizer));
  });

  const pintar = async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return { fixture, elemento: fixture.nativeElement as HTMLElement };
  };

  it('tiene la navegación, el aviso de datos ficticios y un enlace al código', async () => {
    const { elemento } = await pintar();

    expect([...elemento.querySelectorAll('nav a')].map((a) => a.textContent!.trim())).toEqual(['Inicio', 'Diseñador']);
    expect(elemento.querySelector('footer')!.textContent).toContain('Datos ficticios');
    expect(elemento.querySelector('footer a')!.getAttribute('href')).toBe('https://github.com/RafaelLeonTorres/reporteador');
  });

  it('el botón del tema alterna y lo dice en su nombre', async () => {
    const { fixture, elemento } = await pintar();
    const boton = elemento.querySelector<HTMLButtonElement>('button.tema')!;
    expect(boton.getAttribute('aria-label')).toBe('Cambiar al tema oscuro');

    boton.click();
    await fixture.whenStable();

    expect(document.documentElement.dataset['tema']).toBe('oscuro');
    expect(boton.getAttribute('aria-label')).toBe('Cambiar al tema claro');
  });

  it('saltar al contenido mueve el foco a la página', async () => {
    const { elemento } = await pintar();
    document.body.append(elemento);

    elemento.querySelector<HTMLAnchorElement>('a.saltar')!.click();

    expect(document.activeElement).toBe(elemento.querySelector('main'));
    elemento.remove();
  });
});
