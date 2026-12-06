/** Matches the Server's EventResponse DTO. */
export interface FieldEvent {
  id: string;
  sourceId: string;
  title: string;
  description: string | null;
  location: string;
  status: string;
  priority: string;
  assignedTechnicianId: string | null;
  receivedAt: string;
}

/** Matches the Server's EventStatusHistoryResponse DTO. */
export interface StatusChange {
  fromStatus: string;
  toStatus: string;
  changedAt: string;
  changedBy: string;
}

/** Matches the Server's ManualEventRequest DTO. */
export interface ManualEventRequest {
  title: string;
  description: string | null;
  location: string;
}

/** Matches the Server's ReportedEventResponse DTO. */
export interface ReportedEvent {
  eventId: string;
}
