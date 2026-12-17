import { DatePipe, isPlatformBrowser, NgClass } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, OnInit, PLATFORM_ID, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Comment, Ticket, TicketPriority, TicketStatus } from './core/ticket.models';
import { TicketsService } from './core/tickets.service';

const STATUS_ORDER: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];

function minimumTrimmedLength(minimum: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const length = typeof control.value === 'string' ? control.value.trim().length : 0;
    return length < minimum ? { minlength: { requiredLength: minimum, actualLength: length } } : null;
  };
}

@Component({
  imports: [DatePipe, NgClass, ReactiveFormsModule],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly ticketsService = inject(TicketsService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private searchTimeout?: ReturnType<typeof setTimeout>;
  private toastTimeout?: ReturnType<typeof setTimeout>;
  private listRequestId = 0;
  private detailRequestId = 0;

  readonly statuses = STATUS_ORDER;
  readonly priorities: TicketPriority[] = ['Critical', 'High', 'Medium', 'Low'];
  readonly tickets = signal<Ticket[]>([]);
  readonly comments = signal<Comment[]>([]);
  readonly selectedTicket = signal<Ticket | null>(null);
  readonly selectedTicketId = signal<string | null>(null);
  readonly loading = signal(true);
  readonly detailLoading = signal(false);
  readonly creating = signal(false);
  readonly submittingComment = signal(false);
  readonly errorTitle = signal('');
  readonly errorMessage = signal('');
  readonly toastMessage = signal('');
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = 4;
  readonly searchQuery = signal('');
  readonly statusFilter = signal('');
  readonly priorityFilter = signal('');
  readonly createModalOpen = signal(false);
  readonly mobilePane = signal<'list' | 'detail'>('list');

  private readonly retryAction = signal<(() => void) | null>(null);

  readonly createForm = this.formBuilder.nonNullable.group({
    title: ['', [Validators.required, minimumTrimmedLength(5), Validators.maxLength(120)]],
    description: ['', [Validators.required, minimumTrimmedLength(10), Validators.maxLength(2000)]],
    priority: ['Medium' as TicketPriority, Validators.required],
  });
  readonly commentForm = this.formBuilder.nonNullable.group({
    text: ['', [Validators.required, minimumTrimmedLength(2), Validators.maxLength(1000)]],
  });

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

  onStatusFilter(value: string): void {
    this.statusFilter.set(value);
    this.page.set(1);
    this.loadTickets();
  }

  onPriorityFilter(value: string): void {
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
    this.ticketsService
      .list({
        page: this.page(),
        pageSize: this.pageSize,
        q: this.searchQuery(),
        status: this.statusFilter() as TicketStatus | '',
        priority: this.priorityFilter() as TicketPriority | '',
      })
      .subscribe({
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

          const stillVisible = result.items.find((ticket) => ticket.id === this.selectedTicketId());
          const selection = stillVisible ?? result.items[0];
          this.selectedTicketId.set(selection.id);
          this.loadTicketDetail(selection.id);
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
    this.ticketsService
      .getWithComments(id)
      .subscribe({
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
    if (!ticket) return;
    const nextIndex = STATUS_ORDER.indexOf(ticket.status) + 1;
    if (nextIndex >= STATUS_ORDER.length) return;

    this.ticketsService.changeStatus(ticket.id, STATUS_ORDER[nextIndex]).subscribe({
      next: (updated) => {
        this.selectedTicket.set(updated);
        this.tickets.update((items) => items.map((item) => item.id === updated.id ? updated : item));
        this.showToast(`Estado actualizado a ${this.statusLabel(updated.status)}`);
        this.clearError();
      },
      error: (error: unknown) => this.presentError(error, 'No pudimos actualizar el estado.', () => this.changeStatus()),
    });
  }

  publishComment(): void {
    const ticket = this.selectedTicket();
    if (!ticket || this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }

    this.submittingComment.set(true);
    const text = this.commentForm.controls.text.value.trim();
    this.ticketsService.addComment(ticket.id, text).subscribe({
      next: (comment) => {
        this.comments.update((items) => [...items, comment]);
        this.commentForm.reset();
        this.submittingComment.set(false);
        this.showToast('Comentario publicado');
        this.clearError();
      },
      error: (error: unknown) => {
        this.submittingComment.set(false);
        this.presentError(error, 'No pudimos publicar el comentario.', () => this.publishComment());
      },
    });
  }

  openCreateModal(): void {
    this.createForm.reset({ title: '', description: '', priority: 'Medium' });
    this.createModalOpen.set(true);
  }

  closeCreateModal(): void {
    if (!this.creating()) this.createModalOpen.set(false);
  }

  createTicket(): void {
    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    const form = this.createForm.getRawValue();
    this.creating.set(true);
    this.ticketsService.create({
      title: form.title.trim(),
      description: form.description.trim(),
      priority: form.priority,
    }).subscribe({
      next: (created) => {
        this.creating.set(false);
        this.createModalOpen.set(false);
        this.page.set(1);
        this.selectedTicketId.set(created.id);
        this.mobilePane.set('detail');
        this.loadTickets();
        this.showToast('Ticket creado correctamente');
      },
      error: (error: unknown) => {
        this.creating.set(false);
        this.presentError(error, 'No pudimos crear el ticket.', () => this.createTicket());
      },
    });
  }

  retryRequest(): void {
    this.retryAction()?.();
  }

  totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
  }

  firstVisible(): number {
    return this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize + 1;
  }

  lastVisible(): number {
    return Math.min(this.page() * this.pageSize, this.totalCount());
  }

  previousPage(): void {
    if (this.page() > 1) {
      this.page.update((value) => value - 1);
      this.loadTickets();
    }
  }

  nextPage(): void {
    if (this.page() < this.totalPages()) {
      this.page.update((value) => value + 1);
      this.loadTickets();
    }
  }

  nextStatus(ticket: Ticket): TicketStatus | null {
    const index = STATUS_ORDER.indexOf(ticket.status);
    return STATUS_ORDER[index + 1] ?? null;
  }

  statusLabel(status: TicketStatus): string {
    return {
      Open: 'Abierto',
      InProgress: 'En progreso',
      Resolved: 'Resuelto',
      Closed: 'Cerrado',
    }[status];
  }

  priorityLabel(priority: TicketPriority): string {
    return {
      Critical: 'Crítica',
      High: 'Alta',
      Medium: 'Media',
      Low: 'Baja',
    }[priority];
  }

  statusClass(status: TicketStatus): string {
    return `status-${status.toLowerCase()}`;
  }

  priorityClass(priority: TicketPriority): string {
    return `priority-${priority.toLowerCase()}`;
  }

  createFieldInvalid(field: 'title' | 'description'): boolean {
    const control = this.createForm.controls[field];
    return control.invalid && (control.dirty || control.touched);
  }

  commentInvalid(): boolean {
    const control = this.commentForm.controls.text;
    return control.invalid && (control.dirty || control.touched);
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
    const firstError = Object.values(body.errors ?? {}).flat()[0];
    return firstError ?? body.detail ?? null;
  }

  private showToast(message: string): void {
    this.toastMessage.set(message);
    if (this.toastTimeout) clearTimeout(this.toastTimeout);
    this.toastTimeout = setTimeout(() => this.toastMessage.set(''), 3200);
  }
}
