/** Matches the Server's EventResponse DTO. */
export interface FieldEvent {
  id: string;
  sourceId: string;
  title: string;
  description: string | null;
  location: string;
  status: string;
  receivedAt: string;
}
