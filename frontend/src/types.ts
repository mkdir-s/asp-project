export type Role = "Admin" | "User";

export type CarCategory = "Economy" | "Compact" | "Suv" | "Premium" | "Van";
export type TransmissionType = "Manual" | "Automatic";
export type FuelType = "Petrol" | "Diesel" | "Hybrid" | "Electric";
export type CarStatus = "Available" | "Maintenance" | "Retired";
export type BookingStatus = "Pending" | "Confirmed" | "Rejected" | "Cancelled";

export interface UserDto {
  id: string;
  email: string;
  fullName: string;
  role: Role;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserDto;
}

export interface CarDto {
  id: string;
  make: string;
  model: string;
  year: number;
  category: CarCategory;
  dailyRate: number;
  location: string;
  seats: number;
  transmission: TransmissionType;
  fuelType: FuelType;
  mileage: number;
  status: CarStatus;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CarSearchQuery {
  searchTerm?: string;
  category?: string;
  location?: string;
  minDailyRate?: string;
  maxDailyRate?: string;
  minSeats?: string;
  transmission?: string;
  fuelType?: string;
  status?: string;
  availableFrom?: string;
  availableTo?: string;
  sortBy?: string;
  descending?: boolean;
  page?: number;
  pageSize?: number;
}

export interface CreateCarRequest {
  make: string;
  model: string;
  year: number;
  category: CarCategory;
  dailyRate: number;
  location: string;
  seats: number;
  transmission: TransmissionType;
  fuelType: FuelType;
  mileage: number;
}

export interface UpdateCarRequest extends CreateCarRequest {
  status: CarStatus;
}

export interface BookingDto {
  id: string;
  userId: string;
  carId: string;
  pickupDate: string;
  returnDate: string;
  dailyRate: number;
  totalPrice: number;
  status: BookingStatus;
  failureReason?: string | null;
  createdAtUtc: string;
  confirmedAtUtc?: string | null;
  cancelledAtUtc?: string | null;
}

export interface CreateBookingRequest {
  carId: string;
  pickupDate: string;
  returnDate: string;
}

export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
}
