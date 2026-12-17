import { TestBed } from '@angular/core/testing';
import { TicketPaginationComponent } from './ticket-pagination.component';

describe('TicketPaginationComponent', () => {
  it('emits adjacent pages and disables navigation at the boundaries', () => {
    const fixture = TestBed.createComponent(TicketPaginationComponent);
    fixture.componentRef.setInput('page', 1);
    fixture.componentRef.setInput('totalCount', 9);
    fixture.componentRef.setInput('pageSize', 4);
    fixture.detectChanges();
    const requestedPages: number[] = [];
    fixture.componentInstance.pageChange.subscribe((page) => requestedPages.push(page));
    let buttons = fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;

    expect(buttons[0].disabled).toBe(true);
    expect(buttons[1].disabled).toBe(false);
    buttons[1].click();
    expect(requestedPages).toEqual([2]);

    fixture.componentRef.setInput('page', 3);
    fixture.detectChanges();
    buttons = fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>;
    expect(buttons[1].disabled).toBe(true);
  });
});
