// bentuk data dari API, disamakan dengan DTO di backend (InvenToko.Api/Dtos)

export type Role = 'Admin' | 'User';

export interface Product {
  id: number;
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number | null;
  categoryName: string | null;
  updatedAt: string;
  updatedBy: string | null;
}

// body POST /api/products dan PUT /api/products/{id}
export interface ProductInput {
  name: string;
  description: string | null;
  price: number;
  stock: number;
  categoryId: number | null;
}

export interface Category {
  id: number;
  name: string;
  productCount: number;
}

export interface User {
  id: number;
  username: string;
  role: Role;
  createdAt: string;
}

// response POST /api/auth/login
export interface TokenResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  username: string;
  role: Role;
}

// format error dari backend (ProblemDetails, RFC 9110)
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}
