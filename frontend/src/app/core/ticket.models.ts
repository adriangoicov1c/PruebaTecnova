export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';

export interface Ticket {
  id: string;
  title: string;
  description: string;
  priority: TicketPriority;
  status: TicketStatus;
  createdAt: string;
  updatedAt: string;
  createdBy: string;
}

export interface Comment {
  id: string;
  ticketId: string;
  text: string;
  createdAt: string;
  createdBy: string;
}

export interface TicketPage {
  items: Ticket[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface TicketFilters {
  page: number;
  pageSize: number;
  q: string;
  status: TicketStatus | '';
  priority: TicketPriority | '';
}

export interface CreateTicketRequest {
  title: string;
  description: string;
  priority: TicketPriority;
}
