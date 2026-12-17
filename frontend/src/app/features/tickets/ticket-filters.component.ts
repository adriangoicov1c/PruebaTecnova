import { Component, input, output } from '@angular/core';
import { TicketPriority, TicketStatus } from '../../core/ticket.models';
import { priorityLabel, statusLabel } from '../../shared/ticket-display';

@Component({
  selector: 'app-ticket-filters',
  templateUrl: './ticket-filters.component.html',
})
export class TicketFiltersComponent {
  readonly searchQuery = input('');
  readonly status = input<TicketStatus | ''>('');
  readonly priority = input<TicketPriority | ''>('');
  readonly searchChange = output<string>();
  readonly statusChange = output<TicketStatus | ''>();
  readonly priorityChange = output<TicketPriority | ''>();
  readonly clear = output<void>();
  readonly statuses: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];
  readonly priorities: TicketPriority[] = ['Critical', 'High', 'Medium', 'Low'];

  statusLabel = statusLabel;
  priorityLabel = priorityLabel;

  setStatus(value: string): void {
    this.statusChange.emit(this.statuses.find((status) => status === value) ?? '');
  }

  setPriority(value: string): void {
    this.priorityChange.emit(this.priorities.find((priority) => priority === value) ?? '');
  }
}
