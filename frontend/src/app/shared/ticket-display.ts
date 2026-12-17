import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { TicketPriority, TicketStatus } from '../core/ticket.models';

export const STATUS_ORDER: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];

export function statusLabel(status: TicketStatus): string {
  return {
    Open: 'Abierto',
    InProgress: 'En progreso',
    Resolved: 'Resuelto',
    Closed: 'Cerrado',
  }[status];
}

export function priorityLabel(priority: TicketPriority): string {
  return {
    Critical: 'Crítica',
    High: 'Alta',
    Medium: 'Media',
    Low: 'Baja',
  }[priority];
}

export function statusClass(status: TicketStatus): string {
  return `status-${status.toLowerCase()}`;
}

export function priorityClass(priority: TicketPriority): string {
  return `priority-${priority.toLowerCase()}`;
}

export function nextStatus(status: TicketStatus): TicketStatus | null {
  return STATUS_ORDER[STATUS_ORDER.indexOf(status) + 1] ?? null;
}

export function minimumTrimmedLength(minimum: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const length = typeof control.value === 'string' ? control.value.trim().length : 0;
    return length < minimum ? { minlength: { requiredLength: minimum, actualLength: length } } : null;
  };
}
