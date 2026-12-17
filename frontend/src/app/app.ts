import { isPlatformBrowser } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, OnInit, PLATFORM_ID, inject, signal } from '@angular/core';
import { Comment, CreateTicketRequest, Ticket, TicketPriority, TicketStatus } from './core/ticket.models';
import { TicketsService } from './core/tickets.service';
import { CreateTicketDialogComponent } from './features/tickets/create-ticket-dialog.component';
import { TicketDetailComponent } from './features/tickets/ticket-detail.component';
import { TicketFiltersComponent } from './features/tickets/ticket-filters.component';
import { TicketListComponent } from './features/tickets/ticket-list.component';
import { nextStatus } from './shared/ticket-display';

@Component({
  imports: [
    CreateTicketDialogComponent,
    TicketDetailComponent,
    TicketFiltersComponent,
    TicketListComponent,
  ],
  selector: 'app-root',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly ticketsService = inject(TicketsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private searchTimeout?: ReturnType<typeof setTimeout>;
  private toastTimeout?: ReturnType<typeof setTimeout>;
  private listRequestId = 0;
  private detailRequestId = 0;
  private readonly retryAction = signal<(() => void) | null>(null);

  readonly tickets = signal<Ticket[]>([]);
  readonly selectedTicket = signal<Ticket | null>(null);
  readonly comments = signal<Comment[]>([]);
  readonly selectedTicketId = signal<string | null>(null);
  readonly loading = signal(true);
  readonly detailLoading = signal(false);
  readonly creating = signal(false);
  readonly submittingComment = signal(false);
  readonly statusUpdating = signal(false);
  readonly commentResetVersion = signal(0);
  readonly errorTitle = signal('');
  readonly errorMessage = signal('');
  readonly toastMessage = signal('');
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = 4;
  readonly searchQuery = signal('');
  readonly statusFilter = signal<TicketStatus | ''>('');
  readonly priorityFilter = signal<TicketPriority | ''>('');
  readonly createModalOpen = signal(false);
  readonly mobilePane = signal<'list' | 'detail'>('list');

  constructor() {
    this.destroyRef.onDestroy(() => {
      if (this.searchTimeout) clearTimeout(this.searchTimeout);
      if (this.toastTimeout) clearTimeout(this.toastTimeout);
    });
  }

  ngOnInit(): void {
    if (this.isBrowser) this.loadTickets();
  }

  onSearch(value: string): void {
    this.searchQuery.set(value);
    if (this.searchTimeout) clearTimeout(this.searchTimeout);
    this.searchTimeout = setTimeout(() => {
      this.page.set(1);
      this.loadTickets();
    }, 300);
  }

  onStatusFilter(value: TicketStatus | ''): void {
    this.statusFilter.set(value);
    this.page.set(1);
    this.loadTickets();
  }

  onPriorityFilter(value: TicketPriority | ''): void {
    this.priorityFilter.set(value);
    this.page.set(1);
    this.loadTickets();
  }

  clearFilters(): void {
    if (this.searchTimeout) clearTimeout(this.searchTimeout);
    this.searchQuery.set('');
    this.statusFilter.set('');
    this.priorityFilter.set('');
    this.page.set(1);
    this.loadTickets();
  }

  loadTickets(): void {
    const requestId = ++this.listRequestId;
    this.loading.set(true);
    this.clearError();
    this.ticketsService.list({
      page: this.page(),
      pageSize: this.pageSize,
      q: this.searchQuery(),
      status: this.statusFilter(),
      priority: this.priorityFilter(),
    }).subscribe({
      next: (result) => {
        if (requestId !== this.listRequestId) return;
        this.tickets.set(result.items);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);

        if (result.items.length === 0) {
          this.detailRequestId++;
          this.detailLoading.set(false);
          this.selectedTicketId.set(null);
          this.selectedTicket.set(null);
          this.comments.set([]);
          return;
        }

        const selected = result.items.find((ticket) => ticket.id === this.selectedTicketId()) ?? result.items[0];
        this.selectedTicketId.set(selected.id);
        this.loadTicketDetail(selected.id);
      },
      error: (error: unknown) => {
        if (requestId !== this.listRequestId) return;
        this.loading.set(false);
        this.presentError(error, 'No pudimos cargar los tickets.', () => this.loadTickets());
      },
    });
  }

  selectTicket(ticket: Ticket): void {
    this.selectedTicketId.set(ticket.id);
    this.mobilePane.set('detail');
    this.loadTicketDetail(ticket.id);
  }

  loadTicketDetail(id: string): void {
    const requestId = ++this.detailRequestId;
    this.detailLoading.set(true);
    this.ticketsService.getWithComments(id).subscribe({
      next: ({ ticket, comments }) => {
        if (requestId !== this.detailRequestId) return;
        this.selectedTicket.set(ticket);
        this.comments.set(comments);
        this.detailLoading.set(false);
      },
      error: (error: unknown) => {
        if (requestId !== this.detailRequestId) return;
        this.detailLoading.set(false);
        this.selectedTicket.set(null);
        this.comments.set([]);
        this.presentError(error, 'No pudimos cargar el detalle del ticket.', () => this.loadTicketDetail(id));
      },
    });
  }

  changeStatus(): void {
    const ticket = this.selectedTicket();
    const status = ticket ? nextStatus(ticket.status) : null;
    if (!ticket || !status || this.statusUpdating()) return;

    this.statusUpdating.set(true);
    this.ticketsService.changeStatus(ticket.id, status).subscribe({
      next: (updated) => {
        this.statusUpdating.set(false);
        this.selectedTicket.set(updated);
        this.tickets.update((items) => items.map((item) => item.id === updated.id ? updated : item));
        this.clearError();
        this.showToast('Estado actualizado');
      },
      error: (error: unknown) => {
        this.statusUpdating.set(false);
        this.presentError(error, 'No pudimos actualizar el estado.', () => this.changeStatus());
      },
    });
  }

  addComment(text: string): void {
    const ticket = this.selectedTicket();
    if (!ticket || this.submittingComment()) return;

    this.submittingComment.set(true);
    this.ticketsService.addComment(ticket.id, text).subscribe({
      next: (comment) => {
        this.submittingComment.set(false);
        this.comments.update((items) => [...items, comment]);
        this.commentResetVersion.update((version) => version + 1);
        this.clearError();
        this.showToast('Comentario publicado');
      },
      error: (error: unknown) => {
        this.submittingComment.set(false);
        this.presentError(error, 'No pudimos publicar el comentario.', () => this.addComment(text));
      },
    });
  }

  openCreateModal(): void {
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (!this.creating()) this.createModalOpen.set(false);
  }

  createTicket(request: CreateTicketRequest): void {
    if (this.creating()) return;
    this.creating.set(true);
    this.ticketsService.create(request).subscribe({
      next: (created) => {
        this.creating.set(false);
        this.createModalOpen.set(false);
        if (this.searchTimeout) clearTimeout(this.searchTimeout);
        this.searchQuery.set('');
        this.statusFilter.set('');
        this.priorityFilter.set('');
        this.page.set(1);
        this.selectedTicketId.set(created.id);
        this.mobilePane.set('detail');
        this.loadTickets();
        this.showToast('Ticket creado correctamente');
      },
      error: (error: unknown) => {
        this.creating.set(false);
        this.presentError(error, 'No pudimos crear el ticket.', () => this.createTicket(request));
      },
    });
  }

  changePage(page: number): void {
    if (page < 1 || page > Math.max(1, Math.ceil(this.totalCount() / this.pageSize))) return;
    this.page.set(page);
    this.loadTickets();
  }

  retryRequest(): void {
    this.retryAction()?.();
  }

  clearError(): void {
    this.errorTitle.set('');
    this.errorMessage.set('');
    this.retryAction.set(null);
  }

  private presentError(error: unknown, fallback: string, retry: () => void): void {
    const status = error instanceof HttpErrorResponse ? error.status : 0;
    this.retryAction.set(retry);

    if (status === 400) {
      this.errorTitle.set('Error 400 — Revisa los datos');
      this.errorMessage.set(this.validationMessage(error) ?? 'Los datos enviados no cumplen con el formato esperado.');
    } else if (status === 404) {
      this.errorTitle.set('Error 404 — Ticket no encontrado');
      this.errorMessage.set('El ticket solicitado ya no existe o fue eliminado.');
    } else if (status === 500) {
      this.errorTitle.set('Error 500 — Error del servidor');
      this.errorMessage.set('Ocurrió un error interno. Inténtalo nuevamente en unos segundos.');
    } else {
      this.errorTitle.set('No se pudo conectar con el servidor');
      this.errorMessage.set(fallback);
    }
  }

  private validationMessage(error: unknown): string | null {
    if (!(error instanceof HttpErrorResponse) || typeof error.error !== 'object' || error.error === null) return null;
    const body = error.error as { errors?: Record<string, string[]>; detail?: string };
    return Object.values(body.errors ?? {}).flat()[0] ?? body.detail ?? null;
  }

  private showToast(message: string): void {
    this.toastMessage.set(message);
    if (this.toastTimeout) clearTimeout(this.toastTimeout);
    this.toastTimeout = setTimeout(() => this.toastMessage.set(''), 3200);
  }
}
