/** Matches the Server's UserRole enum. */
export type UserRole = 'Dispatcher' | 'Technician';

export interface LoginRequest {
  userName: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  userName: string;
  role: UserRole;
}
