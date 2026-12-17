import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { userHeaderInterceptor } from './core/user-header.interceptor';

describe('App', () => {
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(withInterceptors([userHeaderInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('renders the ticket dashboard after loading an empty page', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    const request = httpTesting.expectOne((request) => request.url === '/api/tickets');
    expect(request.request.headers.get('X-User')).toBe('sofia.ramirez@empresa.com');
    request.flush({
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 4,
    });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Tickets registrados');
    expect(fixture.nativeElement.textContent).toContain('No encontramos tickets');
  });

  it('loads the selected ticket detail and comments', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const ticket = {
      id: '60eeff00-a123-4567-89ab-0123456789ab',
      title: 'Error al ingresar al portal',
      description: 'El portal no permite iniciar sesión desde esta mañana.',
      priority: 'High',
      status: 'Open',
      createdAt: '2026-12-17T09:15:00Z',
      updatedAt: '2026-12-17T09:15:00Z',
      createdBy: 'ana@empresa.com',
    };

    httpTesting.expectOne((request) => request.url === '/api/tickets').flush({
      items: [ticket],
      totalCount: 1,
      page: 1,
      pageSize: 4,
    });
    httpTesting.expectOne(`/api/tickets/${ticket.id}`).flush(ticket);
    httpTesting.expectOne(`/api/tickets/${ticket.id}/comments`).flush([{
      id: 'a0eeff00-a123-4567-89ab-0123456789ab',
      ticketId: ticket.id,
      text: 'Estamos revisando el servicio de autenticación.',
      createdAt: '2026-12-17T09:30:00Z',
      createdBy: 'soporte@empresa.com',
    }]);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Error al ingresar al portal');
    expect(fixture.nativeElement.textContent).toContain('Estamos revisando el servicio de autenticación.');
  });

  it('shows a useful message when the API returns 404', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();

    httpTesting.expectOne((request) => request.url === '/api/tickets')
      .flush({ title: 'Not Found' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Error 404 — Ticket no encontrado');
    expect(fixture.nativeElement.textContent).toContain('Reintentar');
  });

  it('requests the next server page when pagination advances', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const ticket = {
      id: '60eeff00-a123-4567-89ab-0123456789ab',
      title: 'Error al ingresar al portal',
      description: 'El portal no permite iniciar sesión desde esta mañana.',
      priority: 'High',
      status: 'Open',
      createdAt: '2026-12-17T09:15:00Z',
      updatedAt: '2026-12-17T09:15:00Z',
      createdBy: 'ana@empresa.com',
    };

    httpTesting.expectOne((request) => request.url === '/api/tickets').flush({
      items: [ticket],
      totalCount: 5,
      page: 1,
      pageSize: 4,
    });
    httpTesting.expectOne(`/api/tickets/${ticket.id}`).flush(ticket);
    httpTesting.expectOne(`/api/tickets/${ticket.id}/comments`).flush([]);
    fixture.detectChanges();

    const nextButton = fixture.nativeElement.querySelector('.pagination button:last-child') as HTMLButtonElement;
    nextButton.click();
    const nextPageRequest = httpTesting.expectOne((request) =>
      request.url === '/api/tickets' && request.params.get('page') === '2');
    nextPageRequest.flush({ items: [ticket], totalCount: 5, page: 2, pageSize: 4 });
    httpTesting.expectOne(`/api/tickets/${ticket.id}`).flush(ticket);
    httpTesting.expectOne(`/api/tickets/${ticket.id}/comments`).flush([]);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Página 2');
  });

});
