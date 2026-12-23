export interface LoginRequest {
  correoCorporativo: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  nombreCompleto: string;
  correoCorporativo: string;
  rol: string;
  expiraEn: string;
}