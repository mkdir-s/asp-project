import type {
  ApiProblem,
  AuthResponse,
  BookingDto,
  CarDto,
  CarSearchQuery,
  CreateBookingRequest,
  CreateCarRequest,
  PagedResult,
  UpdateCarRequest,
} from "./types";

const tokenKey = "driveflow.accessToken";
const userKey = "driveflow.user";

export function getStoredToken(): string | null {
  return localStorage.getItem(tokenKey);
}

export function storeSession(auth: AuthResponse) {
  localStorage.setItem(tokenKey, auth.accessToken);
  localStorage.setItem(userKey, JSON.stringify(auth.user));
}

export function clearSession() {
  localStorage.removeItem(tokenKey);
  localStorage.removeItem(userKey);
}

export function getStoredUser() {
  const raw = localStorage.getItem(userKey);
  return raw ? JSON.parse(raw) : null;
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set("Accept", "application/json");
  if (options.body && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const token = getStoredToken();
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(path, { ...options, headers });
  if (!response.ok) {
    let problem: ApiProblem | null = null;
    try {
      problem = await response.json();
    } catch {
      problem = null;
    }

    const message = problem?.detail || problem?.title || `HTTP ${response.status}`;
    throw new Error(message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}

function toQueryString(query: CarSearchQuery): string {
  const params = new URLSearchParams();
  Object.entries(query).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== "") {
      params.set(key, String(value));
    }
  });
  const value = params.toString();
  return value ? `?${value}` : "";
}

export const api = {
  login(email: string, password: string) {
    return request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    });
  },

  register(email: string, fullName: string, password: string) {
    return request<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ email, fullName, password }),
    });
  },

  registerAdmin(setupKey: string, email: string, fullName: string, password: string) {
    return request<AuthResponse>(`/api/auth/admin-registration/${encodeURIComponent(setupKey)}`, {
      method: "POST",
      body: JSON.stringify({ email, fullName, password }),
    });
  },

  me() {
    return request("/api/auth/me");
  },

  getCars(query: CarSearchQuery) {
    return request<PagedResult<CarDto>>(`/api/cars${toQueryString(query)}`);
  },

  getCar(id: string) {
    return request<CarDto>(`/api/cars/${id}`);
  },

  createCar(payload: CreateCarRequest) {
    return request<CarDto>("/api/cars", {
      method: "POST",
      body: JSON.stringify(payload),
    });
  },

  updateCar(id: string, payload: UpdateCarRequest) {
    return request<CarDto>(`/api/cars/${id}`, {
      method: "PUT",
      body: JSON.stringify(payload),
    });
  },

  deleteCar(id: string) {
    return request<void>(`/api/cars/${id}`, { method: "DELETE" });
  },

  getBookings() {
    return request<BookingDto[]>("/api/bookings");
  },

  createBooking(payload: CreateBookingRequest) {
    return request<BookingDto>("/api/bookings", {
      method: "POST",
      body: JSON.stringify(payload),
    });
  },

  cancelBooking(id: string) {
    return request<BookingDto>(`/api/bookings/${id}`, { method: "DELETE" });
  },
};
