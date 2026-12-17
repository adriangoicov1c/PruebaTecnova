import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-ticket-pagination',
  templateUrl: './ticket-pagination.component.html',
})
export class TicketPaginationComponent {
  readonly page = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly pageChange = output<number>();

  totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize()));
  }

  firstVisible(): number {
    return this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1;
  }

  lastVisible(): number {
    return Math.min(this.page() * this.pageSize(), this.totalCount());
  }

  previousPage(): void {
    if (this.page() > 1) this.pageChange.emit(this.page() - 1);
  }

  nextPage(): void {
    if (this.page() < this.totalPages()) this.pageChange.emit(this.page() + 1);
  }
}
