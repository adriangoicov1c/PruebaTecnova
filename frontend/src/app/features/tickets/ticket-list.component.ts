import { DatePipe, NgClass } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { Ticket } from '../../core/ticket.models';
import { priorityClass, priorityLabel, statusClass, statusLabel } from '../../shared/ticket-display';
import { TicketPaginationComponent } from './ticket-pagination.component';

@Component({
  imports: [DatePipe, NgClass, TicketPaginationComponent],
  selector: 'app-ticket-list',
  templateUrl: './ticket-list.component.html',
})
export class TicketListComponent {
  readonly tickets = input.required<Ticket[]>();
  readonly loading = input(false);
  readonly totalCount = input.required<number>();
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly selectedTicketId = input<string | null>(null);
  readonly selectTicket = output<Ticket>();
  readonly pageChange = output<number>();
  readonly clearFilters = output<void>();

  statusClass = statusClass;
  statusLabel = statusLabel;
  priorityClass = priorityClass;
  priorityLabel = priorityLabel;

  lastVisible(): number {
    return Math.min(this.page() * this.pageSize(), this.totalCount());
  }
}
