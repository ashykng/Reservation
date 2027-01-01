export type AccessTokenResponse = {
	tokenType: string;
	accessToken: string;
	expiresIn: number;
	refreshToken: string;
};

export type Province = { id: string; code: string; name: string; isActive: boolean };
export type City = { id: string; provinceId: string; provinceName: string; code: string; name: string; isActive: boolean };
export type ReferenceCategory = { id: string; code: string; name: string; isActive: boolean };
export type ReferenceValue = {
	id: string;
	catStatusId: string;
	catStatusCode: string;
	code: string;
	name: string;
	sortOrder: number;
	isActive: boolean;
};
export type WeekdayOption = { value: number; label: string };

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
export type StaffMySchedule = {
	isBookable: boolean;
	acceptsOnline: boolean;
	workingHours: StaffWorkingHour[];
	offerings: StaffOffering[];
};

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
