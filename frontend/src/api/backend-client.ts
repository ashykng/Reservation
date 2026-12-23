export type AccessTokenResponse = {
	tokenType: string;
	accessToken: string;
	expiresIn: number;
	refreshToken: string;
};

export type BusinessHour = { weekday: number; opensAt: string; closesAt: string };
export type StaffWorkingHour = { weekday: number; startsAt: string; endsAt: string };
export type StaffService = {
	staffMembershipId: string;
	durationMinutes: number;
	priceAmount: number;
	bufferBeforeMinutes: number;
	bufferAfterMinutes: number;
};
export type StaffOffering = Omit<StaffService, "staffMembershipId"> & { serviceId: string };

export type SalonStaff = {
	membershipId: string;
	userId: string;
	fullName: string;
	phone: string | null;
	email: string | null;
	position: string | null;
	canManage: boolean;
	publicName: string | null;
	biography: string | null;
	isBookable: boolean;
	acceptsOnline: boolean;
	isActive: boolean;
	workingHours: StaffWorkingHour[];
};

export type SalonService = {
	id: string;
	categoryId: string | null;
	categoryName: string | null;
	name: string;
	description: string | null;
	defaultDurationMinutes: number;
	defaultPriceAmount: number;
	depositValue: number | null;
	isActive: boolean;
	staffServices: StaffService[];
};

export type SalonSetup = {
	salon: {
		id: string;
		name: string;
		slug: string;
		phone: string | null;
		email: string | null;
		countryCode: string | null;
		city: string | null;
		address: string | null;
		postalCode: string | null;
		timezone: string;
		isActive: boolean;
	};
	bookingSettings: {
		currency: string;
		allowOnlineBooking: boolean;
		depositValue: number;
		minAdvanceMinutes: number;
		maxAdvanceDays: number;
		cancellationCutoffMinutes: number;
		allowCustomerCancellation: boolean;
	};
	businessHours: BusinessHour[];
	staff: SalonStaff[];
	services: SalonService[];
};

export type PublicSalon = Pick<SalonSetup["salon"], "id" | "name" | "slug" | "phone" | "countryCode" | "city" | "address" | "timezone"> & {
	currency: string;
};
export type PublicSalonSearchResult = { page: number; pageSize: number; totalCount: number; salons: PublicSalon[] };
export type PublicSalonServiceOption = { staffMembershipId: string; staffName: string; durationMinutes: number; priceAmount: number };
export type PublicSalonService = Pick<SalonService, "id" | "categoryId" | "categoryName" | "name" | "description"> & {
	staffOptions: PublicSalonServiceOption[];
};
export type PublicSalonCatalog = {
	salon: PublicSalon;
	bookingInfo: { minAdvanceMinutes: number; maxAdvanceDays: number; cancellationCutoffMinutes: number; allowCustomerCancellation: boolean };
	services: PublicSalonService[];
};

export type BookingServiceSelection = { serviceId: string; staffMembershipId?: string | null };
export type ScheduledBookingItem = {
	serviceId: string;
	staffMembershipId: string;
	serviceName: string;
	startsAt: string;
	endsAt: string;
	durationMinutes: number;
	priceAmount: number;
	bufferBeforeMinutes: number;
	bufferAfterMinutes: number;
	depositAmountDue: number;
};
export type BookingAvailability = {
	startsAt: string;
	estimatedEndAt: string;
	totalPrice: number;
	depositAmountDue: number;
	currency: string;
	items: ScheduledBookingItem[];
};
export type BookingReceipt = BookingAvailability & {
	id: string;
	bookingCode: string;
	status: string;
	paymentDueAt: string | null;
};
export type SalonCalendarBooking = {
	bookingId: string;
	bookingCode: string;
	status: string;
	customerName: string;
	customerPhone: string;
	customerEmail: string | null;
	customerNote: string | null;
	internalNote: string | null;
	startsAt: string;
	estimatedEndAt: string;
	totalPrice: number;
	depositAmountDue: number;
	amountPaid: number;
	currency: string;
	items: {
		serviceId: string;
		serviceName: string;
		staffMembershipId: string;
		staffName: string;
		startsAt: string;
		durationMinutes: number;
		priceAmount: number;
	}[];
};
export type SalonClosure = { id: string; startsAt: string; endsAt: string; reason: string | null };
export type StaffTimeOff = SalonClosure & { staffMembershipId: string };
export type BookingPaymentHistory = {
	bookingId: string;
	depositAmountDue: number;
	amountPaid: number;
	currency: string;
	payments: { paymentId: string; amount: number; currency: string; paidAt: string | null; method: string; reference: string | null }[];
};

export class BackendApiError extends Error {
	constructor(
		message: string,
		readonly status: number,
	) {
		super(message);
		this.name = "BackendApiError";
	}
}

function getApiBaseUrl() {
	const baseUrl = process.env.BACKEND_API_URL;
	if (!baseUrl) {
		throw new Error("BACKEND_API_URL is not configured.");
	}

	return baseUrl.replace(/\/+$/, "");
}

async function request<T>(path: string, options: RequestInit = {}, accessToken?: string): Promise<T> {
	const headers = new Headers(options.headers);
	if (options.body && !headers.has("content-type")) {
		headers.set("content-type", "application/json");
	}
	if (accessToken) {
		headers.set("authorization", `Bearer ${accessToken}`);
	}

	const response = await fetch(`${getApiBaseUrl()}/api/${path}`, {
		...options,
		headers,
		cache: "no-store",
	});

	if (!response.ok) {
		const body = await response.text();
		let message = body || `درخواست به سرور با خطای ${response.status} روبه‌رو شد.`;
		if (body) {
			try {
				const details = JSON.parse(body) as { detail?: string; title?: string; errors?: Record<string, string[]> };
				message =
					details.detail ??
					details.title ??
					Object.values(details.errors ?? {})
						.flat()
						.join(" ") ??
					message;
			} catch {
				message = body;
			}
		}
		throw new BackendApiError(message, response.status);
	}

	const body = await response.text();
	return (body ? JSON.parse(body) : undefined) as T;
}

const json = (method: string, value: unknown): RequestInit => ({ method, body: JSON.stringify(value) });

export function register(email: string, password: string) {
	return request<void>("identity/register", json("POST", { email, password }));
}

export function login(email: string, password: string) {
	return request<AccessTokenResponse>("identity/login?useCookies=false", json("POST", { email, password }));
}

export function refreshAccessToken(refreshToken: string) {
	return request<AccessTokenResponse>("identity/refresh", json("POST", { refreshToken }));
}

export function createSalon(accessToken: string, payload: Record<string, unknown>) {
	return request<SalonSetup>("salons", json("POST", payload), accessToken);
}

export function getSalonSetup(accessToken: string, salonId: string) {
	return request<SalonSetup>(`salons/${salonId}`, {}, accessToken);
}

export function getPublicSalons(params: { searchTerm?: string; city?: string; page?: number; pageSize?: number } = {}) {
	const query = new URLSearchParams();
	if (params.searchTerm) query.set("searchTerm", params.searchTerm);
	if (params.city) query.set("city", params.city);
	query.set("page", String(params.page ?? 1));
	query.set("pageSize", String(params.pageSize ?? 20));
	return request<PublicSalonSearchResult>(`salons?${query.toString()}`);
}

export function getPublicSalonCatalog(salonId: string) {
	return request<PublicSalonCatalog>(`salons/${salonId}/catalog`);
}

export function updateSalonSetup(accessToken: string, salonId: string, payload: Record<string, unknown>) {
	return request<SalonSetup>(`salons/${salonId}`, json("PUT", payload), accessToken);
}

export function getSalonCalendar(accessToken: string, salonId: string, from: string, to: string, staffMembershipId?: string) {
	const query = new URLSearchParams({ from, to });
	if (staffMembershipId) query.set("staffMembershipId", staffMembershipId);
	return request<SalonCalendarBooking[]>(`salons/${salonId}/bookings?${query}`, {}, accessToken);
}

export function getServiceCatalog(accessToken: string, salonId: string) {
	return request<
		Pick<
			SalonService,
			"id" | "categoryId" | "categoryName" | "name" | "description" | "defaultDurationMinutes" | "defaultPriceAmount" | "depositValue"
		>[]
	>(`salons/${salonId}/services`, {}, accessToken);
}

export function createSalonService(accessToken: string, salonId: string, payload: Record<string, unknown>) {
	return request<{ serviceId: string }>(`salons/${salonId}/services`, json("POST", payload), accessToken);
}

export function updateSalonService(accessToken: string, salonId: string, serviceId: string, payload: Record<string, unknown>) {
	return request<void>(`salons/${salonId}/services/${serviceId}`, json("PUT", payload), accessToken);
}

export function addSalonStaff(accessToken: string, salonId: string, payload: Record<string, unknown>) {
	return request<{ membershipId: string }>(`salons/${salonId}/staff`, json("POST", payload), accessToken);
}

export function updateSalonStaff(accessToken: string, salonId: string, staffMembershipId: string, payload: Record<string, unknown>) {
	return request<void>(`salons/${salonId}/staff/${staffMembershipId}`, json("PUT", payload), accessToken);
}

export function setMySalonSchedule(accessToken: string, salonId: string, payload: Record<string, unknown>) {
	return request<{ membershipId: string }>(`salons/${salonId}/staff/me/schedule`, json("PUT", payload), accessToken);
}

export function getSalonClosures(accessToken: string, salonId: string) {
	return request<SalonClosure[]>(`salons/${salonId}/closures`, {}, accessToken);
}

export function createSalonClosure(accessToken: string, salonId: string, payload: { startsAt: string; endsAt: string; reason?: string }) {
	return request<{ id: string }>(`salons/${salonId}/closures`, json("POST", payload), accessToken);
}

export function deleteSalonClosure(accessToken: string, salonId: string, closureId: string) {
	return request<void>(`salons/${salonId}/closures/${closureId}`, { method: "DELETE" }, accessToken);
}

export function getStaffTimeOff(accessToken: string, salonId: string, staffMembershipId: string) {
	return request<StaffTimeOff[]>(`salons/${salonId}/staff/${staffMembershipId}/time-off`, {}, accessToken);
}

export function createStaffTimeOff(
	accessToken: string,
	salonId: string,
	staffMembershipId: string,
	payload: { startsAt: string; endsAt: string; reason?: string },
) {
	return request<{ id: string }>(`salons/${salonId}/staff/${staffMembershipId}/time-off`, json("POST", payload), accessToken);
}

export function deleteStaffTimeOff(accessToken: string, salonId: string, staffMembershipId: string, timeOffId: string) {
	return request<void>(`salons/${salonId}/staff/${staffMembershipId}/time-off/${timeOffId}`, { method: "DELETE" }, accessToken);
}

export function findBookingAvailability(payload: { salonId: string; services: BookingServiceSelection[] }) {
	return request<BookingAvailability>("bookings/availability", json("POST", payload)).catch((error: unknown) => {
		if (error instanceof BackendApiError && error.status === 404) return null;
		throw error;
	});
}

export function createBooking(payload: {
	salonId: string;
	customerName: string;
	customerPhone: string;
	customerEmail?: string | null;
	services: BookingServiceSelection[];
	customerNote?: string | null;
}) {
	return request<BookingReceipt>("bookings", json("POST", payload));
}

export function cancelBooking(bookingId: string, payload: { salonId: string; bookingCode: string; customerPhone: string; reason?: string | null }) {
	return request<{ bookingId: string; status: string }>(`bookings/${bookingId}/cancel`, json("POST", payload));
}

export function registerBookingPayment(
	accessToken: string,
	bookingId: string,
	payload: {
		salonId: string;
		idempotencyKey: string;
		amount: number;
		currency: string;
		reference?: string | null;
	},
) {
	return request<unknown>(`bookings/${bookingId}/payments`, json("POST", payload), accessToken);
}

export function getBookingPaymentHistory(accessToken: string, bookingId: string, salonId: string) {
	return request<BookingPaymentHistory>(`bookings/${bookingId}/payments?salonId=${encodeURIComponent(salonId)}`, {}, accessToken);
}
