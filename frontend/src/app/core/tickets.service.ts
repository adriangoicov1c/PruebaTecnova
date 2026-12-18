import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { forkJoin, Observable } from 'rxjs';
import {
  Comment,
  CreateTicketRequest,
  Ticket,
  TicketFilters,
  TicketPage,
  TicketStatus,
} from './ticket.models';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class TicketsService {
  private readonly http = inject(HttpClient);
  private readonly endpoint = `${environment.apiUrl.replace(/\/+$/, '')}/tickets`;

  list(filters: TicketFilters): Observable<TicketPage> {
    let params = new HttpParams()
      .set('page', filters.page)
      .set('pageSize', filters.pageSize)
      .set('sortBy', 'createdAt')
      .set('sortDirection', 'desc');
    if (filters.q.trim()) params = params.set('q', filters.q.trim());
    if (filters.status) params = params.set('status', filters.status);
    if (filters.priority) params = params.set('priority', filters.priority);
    return this.http.get<TicketPage>(this.endpoint, { params });
  }

  getWithComments(id: string): Observable<{ ticket: Ticket; comments: Comment[] }> {
    return forkJoin({
      ticket: this.http.get<Ticket>(`${this.endpoint}/${id}`),
      comments: this.http.get<Comment[]>(`${this.endpoint}/${id}/comments`),
    });
  }

  create(request: CreateTicketRequest): Observable<Ticket> {
    return this.http.post<Ticket>(this.endpoint, request);
  }

  changeStatus(id: string, status: TicketStatus): Observable<Ticket> {
    return this.http.patch<Ticket>(`${this.endpoint}/${id}/status`, { status });
  }

  addComment(id: string, text: string): Observable<Comment> {
    return this.http.post<Comment>(`${this.endpoint}/${id}/comments`, { text });
  }
}
