import {
  CalendarDays,
  Car,
  CheckCircle2,
  CircleDollarSign,
  Filter,
  Gauge,
  KeyRound,
  LogOut,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  Trash2,
  UserPlus,
  XCircle,
} from "lucide-react";
import { FormEvent, useEffect, useMemo, useState } from "react";
import { api, clearSession, getStoredUser, storeSession } from "./api";
import type {
  AuthResponse,
  BookingDto,
  CarCategory,
  CarDto,
  CarSearchQuery,
  CarStatus,
  CreateCarRequest,
  FuelType,
  TransmissionType,
  UpdateCarRequest,
  UserDto,
} from "./types";

const categories: CarCategory[] = ["Economy", "Compact", "Suv", "Premium", "Van"];
const transmissions: TransmissionType[] = ["Manual", "Automatic"];
const fuelTypes: FuelType[] = ["Petrol", "Diesel", "Hybrid", "Electric"];
const statuses: CarStatus[] = ["Available", "Maintenance", "Retired"];

const emptyCarForm: UpdateCarRequest = {
  make: "",
  model: "",
  year: new Date().getFullYear(),
  category: "Economy",
  dailyRate: 50,
  location: "Almaty Downtown",
  seats: 5,
  transmission: "Automatic",
  fuelType: "Petrol",
  mileage: 0,
  status: "Available",
};

function today(offset = 0) {
  const date = new Date();
  date.setDate(date.getDate() + offset);
  return date.toISOString().slice(0, 10);
}

function getAdminSetupKey() {
  const match = window.location.pathname.match(/^\/admin-registration\/([^/]+)$/);
  return match ? decodeURIComponent(match[1]) : null;
}

export function App() {
  const [user, setUser] = useState<UserDto | null>(() => getStoredUser());
  const [cars, setCars] = useState<CarDto[]>([]);
  const [adminCars, setAdminCars] = useState<CarDto[]>([]);
  const [totalCars, setTotalCars] = useState(0);
  const [bookings, setBookings] = useState<BookingDto[]>([]);
  const [bookingCars, setBookingCars] = useState<Record<string, CarDto>>({});
  const [query, setQuery] = useState<CarSearchQuery>({
    availableFrom: today(1),
    availableTo: today(3),
    page: 1,
    pageSize: 20,
    status: "Available",
  });
  const [selectedCarId, setSelectedCarId] = useState<string>("");
  const [bookingDates, setBookingDates] = useState({ pickupDate: today(1), returnDate: today(3) });
  const [carForm, setCarForm] = useState<UpdateCarRequest>(emptyCarForm);
  const [editingCarId, setEditingCarId] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<string>("");
  const [activeTab, setActiveTab] = useState<"catalog" | "bookings" | "admin">("catalog");

  const isAdmin = user?.role === "Admin";
  const selectedCar = useMemo(() => cars.find((car) => car.id === selectedCarId), [cars, selectedCarId]);
  const adminSetupKey = getAdminSetupKey();

  async function loadCars() {
    setBusy(true);
    setMessage("");
    try {
      const result = await api.getCars(query);
      setCars(result.items);
      setTotalCars(result.totalCount);
      if (!selectedCarId && result.items.length > 0) {
        setSelectedCarId(result.items[0].id);
      }
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to load cars.");
    } finally {
      setBusy(false);
    }
  }

  async function loadAdminCars() {
    if (!isAdmin) {
      setAdminCars([]);
      return;
    }

    try {
      const result = await api.getCars({ page: 1, pageSize: 100, sortBy: "make" });
      setAdminCars(result.items);
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to load admin fleet.");
    }
  }

  async function loadBookings() {
    if (!user) {
      setBookings([]);
      return;
    }

    try {
      const loadedBookings = await api.getBookings();
      setBookings(loadedBookings);
      await loadBookingCarNames(loadedBookings);
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to load bookings.");
    }
  }

  async function loadBookingCarNames(loadedBookings: BookingDto[]) {
    const knownCars = new Map<string, CarDto>();
    [...cars, ...adminCars].forEach((car) => knownCars.set(car.id, car));
    Object.values(bookingCars).forEach((car) => knownCars.set(car.id, car));

    const missingCarIds = Array.from(new Set(loadedBookings.map((booking) => booking.carId)))
      .filter((carId) => !knownCars.has(carId));

    const fetchedCars = await Promise.all(
      missingCarIds.map(async (carId) => {
        try {
          return await api.getCar(carId);
        } catch {
          return null;
        }
      })
    );

    const nextLookup: Record<string, CarDto> = {};
    knownCars.forEach((car) => {
      nextLookup[car.id] = car;
    });
    fetchedCars.forEach((car) => {
      if (car) {
        nextLookup[car.id] = car;
      }
    });
    setBookingCars(nextLookup);
  }

  useEffect(() => {
    void loadCars();
  }, []);

  useEffect(() => {
    void loadBookings();
    void loadAdminCars();
  }, [user]);

  async function handleAuth(auth: AuthResponse) {
    storeSession(auth);
    setUser(auth.user);
    setMessage(`Signed in as ${auth.user.fullName}`);
    await loadBookings();
  }

  function logout() {
    clearSession();
    setUser(null);
    setBookings([]);
    setActiveTab("catalog");
    setMessage("Signed out.");
  }

  async function createBooking() {
    if (!user) {
      setMessage("Sign in first to create a booking.");
      return;
    }
    if (!selectedCarId) {
      setMessage("Select a car first.");
      return;
    }

    setBusy(true);
    setMessage("");
    try {
      const booking = await api.createBooking({
        carId: selectedCarId,
        pickupDate: bookingDates.pickupDate,
        returnDate: bookingDates.returnDate,
      });
      setMessage(`Booking created with status ${booking.status}. Refresh bookings after a moment.`);
      setActiveTab("bookings");
      await loadBookings();
      await loadCars();
      await loadAdminCars();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to create booking.");
    } finally {
      setBusy(false);
    }
  }

  async function cancelBooking(id: string) {
    setBusy(true);
    setMessage("");
    try {
      await api.cancelBooking(id);
      setMessage("Booking cancelled.");
      await loadBookings();
      await loadCars();
      await loadAdminCars();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to cancel booking.");
    } finally {
      setBusy(false);
    }
  }

  async function saveCar(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setMessage("");
    try {
      if (editingCarId) {
        await api.updateCar(editingCarId, carForm);
        setMessage("Car updated.");
      } else {
        const { status: _status, ...createPayload } = carForm;
        await api.createCar(createPayload as CreateCarRequest);
        setMessage("Car created.");
      }
      setEditingCarId(null);
      setCarForm(emptyCarForm);
      await loadCars();
      await loadAdminCars();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to save car.");
    } finally {
      setBusy(false);
    }
  }

  async function deleteCar(id: string) {
    setBusy(true);
    setMessage("");
    try {
      await api.deleteCar(id);
      setMessage("Car deleted.");
      await loadCars();
      await loadAdminCars();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Failed to delete car.");
    } finally {
      setBusy(false);
    }
  }

  function editCar(car: CarDto) {
    setEditingCarId(car.id);
    setCarForm({
      make: car.make,
      model: car.model,
      year: car.year,
      category: car.category,
      dailyRate: car.dailyRate,
      location: car.location,
      seats: car.seats,
      transmission: car.transmission,
      fuelType: car.fuelType,
      mileage: car.mileage,
      status: car.status,
    });
    setActiveTab("admin");
  }

  if (adminSetupKey) {
    return <AdminRegistrationPage setupKey={adminSetupKey} onAuth={handleAuth} />;
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <div className="brand-mark">
            <Car size={25} />
          </div>
          <div>
            <strong>DriveFlow</strong>
            <span>Car rental console</span>
          </div>
        </div>

        <nav className="nav">
          <button className={activeTab === "catalog" ? "active" : ""} onClick={() => setActiveTab("catalog")}>
            <Search size={18} /> Catalog
          </button>
          <button className={activeTab === "bookings" ? "active" : ""} onClick={() => setActiveTab("bookings")}>
            <CalendarDays size={18} /> Bookings
          </button>
          {isAdmin && (
            <button className={activeTab === "admin" ? "active" : ""} onClick={() => setActiveTab("admin")}>
              <ShieldCheck size={18} /> Admin
            </button>
          )}
        </nav>

        <div className="auth-panel">
          {user ? (
            <div className="user-box">
              <span className="role-pill">{user.role}</span>
              <strong>{user.fullName}</strong>
              <small>{user.email}</small>
              <button className="ghost-button" onClick={logout}>
                <LogOut size={16} /> Sign out
              </button>
            </div>
          ) : (
            <AuthForms onAuth={handleAuth} />
          )}
        </div>
      </aside>

      <main className="content">
        <header className="topbar">
          <div>
            <h1>{activeTab === "catalog" ? "Fleet Catalog" : activeTab === "bookings" ? "Bookings" : "Admin Fleet Management"}</h1>
          </div>
          <button className="icon-button" onClick={() => void Promise.all([loadCars(), loadBookings(), loadAdminCars()])} title="Refresh">
            <RefreshCw size={18} />
          </button>
        </header>

        {message && <div className="notice">{message}</div>}

        {activeTab === "catalog" && (
          <CatalogView
            cars={cars}
            totalCars={totalCars}
            query={query}
            setQuery={setQuery}
            busy={busy}
            loadCars={loadCars}
            selectedCarId={selectedCarId}
            setSelectedCarId={setSelectedCarId}
            selectedCar={selectedCar}
            bookingDates={bookingDates}
            setBookingDates={setBookingDates}
            createBooking={createBooking}
            user={user}
            editCar={editCar}
          />
        )}

        {activeTab === "bookings" && (
          <BookingsView bookings={bookings} bookingCars={bookingCars} refresh={loadBookings} cancelBooking={cancelBooking} user={user} />
        )}

        {activeTab === "admin" && isAdmin && (
          <AdminView
            cars={adminCars}
            form={carForm}
            setForm={setCarForm}
            editingCarId={editingCarId}
            setEditingCarId={setEditingCarId}
            saveCar={saveCar}
            editCar={editCar}
            deleteCar={deleteCar}
          />
        )}
      </main>
    </div>
  );
}

function AuthForms({ onAuth }: { onAuth: (auth: AuthResponse) => void }) {
  const [mode, setMode] = useState<"login" | "register">("login");
  const [email, setEmail] = useState("admin@driveflow.local");
  const [fullName, setFullName] = useState("DriveFlow Admin");
  const [password, setPassword] = useState("Admin123!");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const auth =
        mode === "login" ? await api.login(email, password) : await api.register(email, fullName, password);
      onAuth(auth);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Authentication failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="auth-form" onSubmit={submit}>
      <div className="segmented">
        <button type="button" className={mode === "login" ? "active" : ""} onClick={() => setMode("login")}>
          <KeyRound size={15} /> Login
        </button>
        <button type="button" className={mode === "register" ? "active" : ""} onClick={() => setMode("register")}>
          <UserPlus size={15} /> Register
        </button>
      </div>
      {mode === "register" && (
        <label>
          Full name
          <input value={fullName} onChange={(event) => setFullName(event.target.value)} />
        </label>
      )}
      <label>
        Email
        <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} />
      </label>
      <label>
        Password
        <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} />
      </label>
      {error && <small className="error">{error}</small>}
      <button className="primary-button" disabled={busy}>
        {mode === "login" ? "Sign in" : "Create account"}
      </button>
    </form>
  );
}

function AdminRegistrationPage({ setupKey, onAuth }: { setupKey: string; onAuth: (auth: AuthResponse) => void }) {
  const [email, setEmail] = useState("manager@driveflow.local");
  const [fullName, setFullName] = useState("Fleet Manager");
  const [password, setPassword] = useState("Admin123!");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError("");
    try {
      const auth = await api.registerAdmin(setupKey, email, fullName, password);
      onAuth(auth);
      window.history.replaceState({}, "", "/");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Admin registration failed.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="secret-page">
      <form className="secret-card" onSubmit={submit}>
        <div className="brand">
          <div className="brand-mark">
            <ShieldCheck size={25} />
          </div>
          <div>
            <strong>Admin setup</strong>
            <span>Hidden DriveFlow registration</span>
          </div>
        </div>
        <label>
          Full name
          <input value={fullName} onChange={(event) => setFullName(event.target.value)} required />
        </label>
        <label>
          Email
          <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required />
        </label>
        {error && <small className="error">{error}</small>}
        <button className="primary-button" disabled={busy}>
          <ShieldCheck size={16} /> Create admin
        </button>
      </form>
    </main>
  );
}

function CatalogView(props: {
  cars: CarDto[];
  totalCars: number;
  query: CarSearchQuery;
  setQuery: (query: CarSearchQuery) => void;
  busy: boolean;
  loadCars: () => Promise<void>;
  selectedCarId: string;
  setSelectedCarId: (id: string) => void;
  selectedCar?: CarDto;
  bookingDates: { pickupDate: string; returnDate: string };
  setBookingDates: (dates: { pickupDate: string; returnDate: string }) => void;
  createBooking: () => Promise<void>;
  user: UserDto | null;
  editCar: (car: CarDto) => void;
}) {
  return (
    <section className="catalog-layout">
      <div className="filters-panel">
        <div className="section-title">
          <Filter size={18} />
          <h2>Filters</h2>
        </div>
        <div className="filter-grid">
          <label>
            Search
            <input
              placeholder="Toyota, Leaf..."
              value={props.query.searchTerm ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, searchTerm: event.target.value })}
            />
          </label>
          <label>
            Location
            <input
              placeholder="Almaty"
              value={props.query.location ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, location: event.target.value })}
            />
          </label>
          <label>
            Category
            <select value={props.query.category ?? ""} onChange={(event) => props.setQuery({ ...props.query, category: event.target.value })}>
              <option value="">Any</option>
              {categories.map((item) => (
                <option key={item}>{item}</option>
              ))}
            </select>
          </label>
          <label>
            Fuel
            <select value={props.query.fuelType ?? ""} onChange={(event) => props.setQuery({ ...props.query, fuelType: event.target.value })}>
              <option value="">Any</option>
              {fuelTypes.map((item) => (
                <option key={item}>{item}</option>
              ))}
            </select>
          </label>
          <label>
            Max rate
            <input
              type="number"
              value={props.query.maxDailyRate ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, maxDailyRate: event.target.value })}
            />
          </label>
          <label>
            Min seats
            <input
              type="number"
              value={props.query.minSeats ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, minSeats: event.target.value })}
            />
          </label>
          <label>
            From
            <input
              type="date"
              value={props.query.availableFrom ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, availableFrom: event.target.value })}
            />
          </label>
          <label>
            To
            <input
              type="date"
              value={props.query.availableTo ?? ""}
              onChange={(event) => props.setQuery({ ...props.query, availableTo: event.target.value })}
            />
          </label>
        </div>
        <button className="primary-button" onClick={() => void props.loadCars()} disabled={props.busy}>
          <Search size={16} /> Search cars
        </button>
      </div>

      <div className="cars-panel">
        <div className="list-header">
          <h2>{props.totalCars} cars found</h2>
          <span>Gateway /api/cars</span>
        </div>
        <div className="car-grid">
          {props.cars.map((car) => (
            <CarCard
              key={car.id}
              car={car}
              active={car.id === props.selectedCarId}
              onSelect={() => props.setSelectedCarId(car.id)}
              onEdit={() => props.editCar(car)}
            />
          ))}
        </div>
      </div>

      <div className="booking-panel">
        <div className="section-title">
          <CalendarDays size={18} />
          <h2>Book selected car</h2>
        </div>
        {props.selectedCar ? (
          <>
            <div className="selected-car">
              <strong>
                {props.selectedCar.make} {props.selectedCar.model}
              </strong>
              <span>${props.selectedCar.dailyRate}/day</span>
            </div>
            <label>
              Pickup
              <input
                type="date"
                value={props.bookingDates.pickupDate}
                onChange={(event) => props.setBookingDates({ ...props.bookingDates, pickupDate: event.target.value })}
              />
            </label>
            <label>
              Return
              <input
                type="date"
                value={props.bookingDates.returnDate}
                onChange={(event) => props.setBookingDates({ ...props.bookingDates, returnDate: event.target.value })}
              />
            </label>
            <button className="primary-button" onClick={() => void props.createBooking()}>
              <Plus size={16} /> Create booking
            </button>
            {!props.user && <small className="muted">Sign in to create a booking.</small>}
          </>
        ) : (
          <p className="muted">Select a car from the catalog.</p>
        )}
      </div>
    </section>
  );
}

function CarCard({ car, active, onSelect, onEdit }: { car: CarDto; active: boolean; onSelect: () => void; onEdit: () => void }) {
  return (
    <article className={`car-card ${active ? "active" : ""}`} onClick={onSelect}>
      <div className="car-card-top">
        <div>
          <h3>
            {car.make} {car.model}
          </h3>
          <span>{car.location}</span>
        </div>
        <StatusBadge status={car.status} />
      </div>
      <div className="metric-row">
        <span>
          <CircleDollarSign size={16} /> ${car.dailyRate}/day
        </span>
        <span>
          <Gauge size={16} /> {car.mileage.toLocaleString()} km
        </span>
      </div>
      <div className="chip-row">
        <span>{car.category}</span>
        <span>{car.year}</span>
        <span>{car.seats} seats</span>
        <span>{car.fuelType}</span>
        <span>{car.transmission}</span>
      </div>
      <button className="text-button" onClick={(event) => {
        event.stopPropagation();
        onEdit();
      }}>
        Edit
      </button>
    </article>
  );
}

function BookingsView({
  bookings,
  bookingCars,
  refresh,
  cancelBooking,
  user,
}: {
  bookings: BookingDto[];
  bookingCars: Record<string, CarDto>;
  refresh: () => Promise<void>;
  cancelBooking: (id: string) => Promise<void>;
  user: UserDto | null;
}) {
  if (!user) {
    return <div className="empty-state">Sign in to view bookings.</div>;
  }

  return (
    <section className="table-panel">
      <div className="list-header">
        <h2>{user.role === "Admin" ? "All bookings" : "My bookings"}</h2>
        <button className="icon-text-button" onClick={() => void refresh()}>
          <RefreshCw size={16} /> Refresh
        </button>
      </div>
      <div className="booking-list">
        {bookings.map((booking) => {
          const car = bookingCars[booking.carId];
          const carName = car ? `${car.make} ${car.model}` : "Unknown car";
          const location = car?.location ?? "Location unavailable";

          return (
            <article className="booking-card" key={booking.id}>
              <div>
                <strong>{carName}</strong>
                <span>{location} · {booking.pickupDate} to {booking.returnDate}</span>
              </div>
              <div className="booking-price">
                <strong>${booking.totalPrice}</strong>
                <span>${booking.dailyRate}/day</span>
              </div>
              <StatusBadge status={booking.status} />
              {booking.failureReason && <small className="error">{booking.failureReason}</small>}
              {booking.status !== "Cancelled" && booking.status !== "Rejected" && (
                <button className="danger-button" onClick={() => void cancelBooking(booking.id)}>
                  <XCircle size={16} /> Cancel
                </button>
              )}
            </article>
          );
        })}
        {bookings.length === 0 && <div className="empty-state">No bookings yet.</div>}
      </div>
    </section>
  );
}

function AdminView(props: {
  cars: CarDto[];
  form: UpdateCarRequest;
  setForm: (form: UpdateCarRequest) => void;
  editingCarId: string | null;
  setEditingCarId: (id: string | null) => void;
  saveCar: (event: FormEvent) => Promise<void>;
  editCar: (car: CarDto) => void;
  deleteCar: (id: string) => Promise<void>;
}) {
  return (
    <section className="admin-layout">
      <form className="admin-form" onSubmit={(event) => void props.saveCar(event)}>
        <div className="section-title">
          <Plus size={18} />
          <h2>{props.editingCarId ? "Edit car" : "Create car"}</h2>
          <button
            type="button"
            className="ghost-button"
            onClick={() => {
              props.setEditingCarId(null);
              props.setForm(emptyCarForm);
            }}
          >
            <Plus size={16} /> New car
          </button>
        </div>
        <div className="form-grid">
          <TextField label="Make" value={props.form.make} onChange={(value) => props.setForm({ ...props.form, make: value })} />
          <TextField label="Model" value={props.form.model} onChange={(value) => props.setForm({ ...props.form, model: value })} />
          <NumberField label="Year" value={props.form.year} onChange={(value) => props.setForm({ ...props.form, year: value })} />
          <NumberField label="Daily rate" value={props.form.dailyRate} onChange={(value) => props.setForm({ ...props.form, dailyRate: value })} />
          <TextField label="Location" value={props.form.location} onChange={(value) => props.setForm({ ...props.form, location: value })} />
          <NumberField label="Seats" value={props.form.seats} onChange={(value) => props.setForm({ ...props.form, seats: value })} />
          <NumberField label="Mileage" value={props.form.mileage} onChange={(value) => props.setForm({ ...props.form, mileage: value })} />
          <SelectField label="Category" value={props.form.category} options={categories} onChange={(value) => props.setForm({ ...props.form, category: value as CarCategory })} />
          <SelectField label="Transmission" value={props.form.transmission} options={transmissions} onChange={(value) => props.setForm({ ...props.form, transmission: value as TransmissionType })} />
          <SelectField label="Fuel" value={props.form.fuelType} options={fuelTypes} onChange={(value) => props.setForm({ ...props.form, fuelType: value as FuelType })} />
          <SelectField label="Status" value={props.form.status} options={statuses} onChange={(value) => props.setForm({ ...props.form, status: value as CarStatus })} />
        </div>
        <div className="button-row">
          <button className="primary-button">
            <CheckCircle2 size={16} /> {props.editingCarId ? "Save changes" : "Create car"}
          </button>
          {props.editingCarId && (
            <button
              type="button"
              className="ghost-button"
              onClick={() => {
                props.setEditingCarId(null);
                props.setForm(emptyCarForm);
              }}
            >
              Cancel edit
            </button>
          )}
        </div>
      </form>

      <div className="table-panel">
        <h2>Fleet inventory</h2>
        <div className="admin-car-list">
          {props.cars.map((car) => (
            <div className="admin-row" key={car.id}>
              <div>
                <strong>{car.make} {car.model}</strong>
                <span>{car.category} · {car.location}</span>
              </div>
              <StatusBadge status={car.status} />
              <button className="text-button" onClick={() => props.editCar(car)}>Edit</button>
              <button className="icon-button danger" onClick={() => void props.deleteCar(car.id)} title="Delete">
                <Trash2 size={17} />
              </button>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function StatusBadge({ status }: { status: string }) {
  return <span className={`status status-${status.toLowerCase()}`}>{status}</span>;
}

function TextField({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) {
  return (
    <label>
      {label}
      <input value={value} onChange={(event) => onChange(event.target.value)} required />
    </label>
  );
}

function NumberField({ label, value, onChange }: { label: string; value: number; onChange: (value: number) => void }) {
  return (
    <label>
      {label}
      <input type="number" value={value} onChange={(event) => onChange(Number(event.target.value))} required />
    </label>
  );
}

function SelectField({
  label,
  value,
  options,
  onChange,
}: {
  label: string;
  value: string;
  options: string[];
  onChange: (value: string) => void;
}) {
  return (
    <label>
      {label}
      <select value={value} onChange={(event) => onChange(event.target.value)}>
        {options.map((option) => (
          <option key={option}>{option}</option>
        ))}
      </select>
    </label>
  );
}
