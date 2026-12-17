import { DatePipe, NgClass } from '@angular/common';
import { Component, effect, input, output, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Comment, Ticket, TicketStatus } from '../../core/ticket.models';
import {
  minimumTrimmedLength,
  nextStatus,
  priorityClass,
  priorityLabel,
  statusClass,
  statusLabel,
  STATUS_ORDER,
} from '../../shared/ticket-display';

@Component({
  imports: [DatePipe, NgClass, ReactiveFormsModule],
  selector: 'app-ticket-detail',
  templateUrl: './ticket-detail.component.html',
})
export class TicketDetailComponent {
  private readonly formBuilder = inject(FormBuilder);
  readonly ticket = input<Ticket | null>(null);
  readonly comments = input<Comment[]>([]);
  readonly loading = input(false);
  readonly submittingComment = input(false);
  readonly statusUpdating = input(false);
  readonly commentResetVersion = input(0);
  readonly statusChange = output<void>();
  readonly addComment = output<string>();
  readonly statuses = STATUS_ORDER;
  readonly commentForm = this.formBuilder.nonNullable.group({
    text: ['', [Validators.required, minimumTrimmedLength(2), Validators.maxLength(1000)]],
  });

  statusClass = statusClass;
  statusLabel = statusLabel;
  priorityClass = priorityClass;
  priorityLabel = priorityLabel;
  nextStatus = nextStatus;

  constructor() {
    effect(() => {
      this.ticket()?.id;
      this.commentResetVersion();
      this.commentForm.reset();
    });
  }

  submitComment(): void {
    const control = this.commentForm.controls.text;
    if (this.commentForm.invalid) {
      this.commentForm.markAllAsTouched();
      return;
    }
    this.addComment.emit(control.value.trim());
  }

  commentInvalid(): boolean {
    const control = this.commentForm.controls.text;
    return control.invalid && (control.dirty || control.touched);
  }

  nextStatusLabel(status: TicketStatus): string {
    switch (nextStatus(status)) {
      case 'InProgress': return 'Pasar a En progreso';
      case 'Resolved': return 'Marcar como Resuelto';
      case 'Closed': return 'Cerrar ticket';
      default: return 'Ticket cerrado';
    }
  }
}
