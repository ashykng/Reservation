"use server";

import { cookies } from "next/headers";
import { revalidatePath } from "next/cache";

import { SALON_COOKIE, SESSION_COOKIE } from "@/config";
import {
	addSalonStaff,
	cancelBooking,
	createBooking,
	createSalon,
	createSalonClosure,
	createSalonService,
	createStaffTimeOff,
	deleteSalonClosure,
	findBookingAvailability,
	getServiceCatalog,
	getBookingPaymentHistory,
	registerBookingPayment,
	setMySalonSchedule,
	getStaffTimeOff,
	deleteStaffTimeOff,
	updateSalonService,
	updateSalonSetup,
	updateSalonStaff,
	type BookingServiceSelection,
	type BookingAvailability,
	type BookingReceipt,
	type StaffOffering,
	type StaffTimeOff,
	type BookingPaymentHistory,
} from "@/src/api/backend-client";

type ActionResult = { error?: string; success?: string };
type AvailabilityActionResult = { error?: string; data?: BookingAvailability | null };
type CreateBookingActionResult = { error?: string; success?: string; data?: BookingReceipt };

function readSalonContext() {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	const salonId = cookies().get(SALON_COOKIE)?.value;
	if (!accessToken) return { error: "نشست شما منقضی شده است؛ دوباره وارد شوید." } as const;
	if (!salonId) return { error: "ابتدا سالن را ایجاد یا به آن متصل کنید." } as const;
	return { accessToken, salonId } as const;
}

function text(formData: FormData, name: string) {
	return formData.get(name)?.toString().trim() ?? "";
}

function optional(formData: FormData, name: string) {
	return text(formData, name) || null;
}

function number(formData: FormData, name: string, fallback = 0) {
	const raw = text(formData, name);
	if (!raw) return fallback;
	const value = Number(raw);
	return Number.isFinite(value) ? value : fallback;
}

function timeOnly(value: string) {
	return value.length === 5 ? `${value}:00` : value;
}

function selectedDays(formData: FormData, name = "businessDays") {
	return formData
		.getAll(name)
		.map((value) => Number(value))
		.filter((value) => Number.isInteger(value) && value >= 0 && value <= 6);
}

export async function connectSalonAction(formData: FormData): Promise<ActionResult> {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	const salonId = text(formData, "salonId");
	if (!accessToken) return { error: "نشست شما منقضی شده است؛ دوباره وارد شوید." };
	if (!salonId) return { error: "شناسهٔ سالن را وارد کنید." };

	try {
		await getServiceCatalog(accessToken, salonId);
		cookies().set(SALON_COOKIE, salonId, {
			httpOnly: true,
			secure: process.env.NODE_ENV === "production",
			sameSite: "lax",
			path: "/",
			maxAge: 60 * 60 * 24 * 365,
		});
		revalidatePath("/");
		return { success: "سالن با موفقیت متصل شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "اتصال به سالن انجام نشد." };
	}
}

export async function createSalonAction(formData: FormData): Promise<ActionResult> {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	if (!accessToken) return { error: "نشست شما منقضی شده است؛ دوباره وارد شوید." };
	const name = text(formData, "name");
	const businessDays = selectedDays(formData);
	const opensAt = timeOnly(text(formData, "opensAt"));
	const closesAt = timeOnly(text(formData, "closesAt"));
	if (!name || !businessDays.length || !opensAt || !closesAt || opensAt >= closesAt) {
		return { error: "نام سالن، روزهای کاری و بازهٔ زمانی معتبر را وارد کنید." };
	}

	try {
		const setup = await createSalon(accessToken, {
			name,
			slug: text(formData, "slug").toLowerCase(),
			timezone: text(formData, "timezone") || "Asia/Tehran",
			currency: (text(formData, "currency") || "IRR").toUpperCase(),
			ownerName: optional(formData, "ownerName"),
			phone: optional(formData, "phone"),
			email: optional(formData, "email"),
			countryCode: optional(formData, "countryCode"),
			city: optional(formData, "city"),
			address: optional(formData, "address"),
			postalCode: optional(formData, "postalCode"),
			allowOnlineBooking: true,
			depositValue: number(formData, "depositValue"),
			minAdvanceMinutes: number(formData, "minAdvanceMinutes", 60),
			maxAdvanceDays: number(formData, "maxAdvanceDays", 30),
			cancellationCutoffMinutes: number(formData, "cancellationCutoffMinutes", 1440),
			allowCustomerCancellation: true,
			businessHours: businessDays.map((weekday) => ({ weekday, opensAt, closesAt })),
		});
		cookies().set(SALON_COOKIE, setup.salon.id, {
			httpOnly: true,
			secure: process.env.NODE_ENV === "production",
			sameSite: "lax",
			path: "/",
			maxAge: 60 * 60 * 24 * 365,
		});
		revalidatePath("/");
		return { success: "سالن ایجاد شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ایجاد سالن انجام نشد." };
	}
}

export async function updateSalonAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await updateSalonSetup(context.accessToken, context.salonId, {
			name: text(formData, "name"),
			slug: text(formData, "slug").toLowerCase(),
			timezone: text(formData, "timezone"),
			currency: text(formData, "currency").toUpperCase(),
			phone: optional(formData, "phone"),
			email: optional(formData, "email"),
			countryCode: optional(formData, "countryCode"),
			city: optional(formData, "city"),
			address: optional(formData, "address"),
			postalCode: optional(formData, "postalCode"),
			isActive: formData.get("isActive") === "on",
			allowOnlineBooking: formData.get("allowOnlineBooking") === "on",
			depositValue: number(formData, "depositValue"),
			minAdvanceMinutes: number(formData, "minAdvanceMinutes"),
			maxAdvanceDays: number(formData, "maxAdvanceDays"),
			cancellationCutoffMinutes: number(formData, "cancellationCutoffMinutes"),
			allowCustomerCancellation: formData.get("allowCustomerCancellation") === "on",
			businessHours: JSON.parse(text(formData, "businessHours")),
		});
		revalidatePath("/");
		return { success: "تنظیمات سالن ذخیره شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ذخیرهٔ تنظیمات انجام نشد." };
	}
}

export async function createSalonServiceAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const assignments = formData.getAll("staffMembershipIds").map(String);
	if (!assignments.length) return { error: "برای این خدمت دست‌کم یک پرسنل فعال و قابل رزرو انتخاب کنید." };
	try {
		await createSalonService(context.accessToken, context.salonId, {
			name: text(formData, "name"),
			description: optional(formData, "description"),
			categoryName: optional(formData, "categoryName"),
			defaultDurationMinutes: number(formData, "durationMinutes"),
			defaultPriceAmount: number(formData, "priceAmount"),
			depositValue: text(formData, "serviceDeposit") ? number(formData, "serviceDeposit") : null,
			staffServices: assignments.map((staffMembershipId) => ({
				staffMembershipId,
				durationMinutes: number(formData, "durationMinutes"),
				priceAmount: number(formData, "priceAmount"),
				bufferBeforeMinutes: number(formData, "bufferBeforeMinutes"),
				bufferAfterMinutes: number(formData, "bufferAfterMinutes"),
			})),
		});
		revalidatePath("/");
		return { success: "خدمت جدید اضافه شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "افزودن خدمت انجام نشد." };
	}
}

export async function updateSalonServiceAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const assignments = formData.getAll("staffMembershipIds").map(String);
	const isActive = formData.get("isActive") === "on";
	if (isActive && !assignments.length) return { error: "برای خدمت فعال، دست‌کم یک همکار قابل رزرو انتخاب کنید." };
	try {
		await updateSalonService(context.accessToken, context.salonId, text(formData, "serviceId"), {
			name: text(formData, "name"),
			description: optional(formData, "description"),
			categoryName: optional(formData, "categoryName"),
			defaultDurationMinutes: number(formData, "durationMinutes"),
			defaultPriceAmount: number(formData, "priceAmount"),
			depositValue: text(formData, "serviceDeposit") ? number(formData, "serviceDeposit") : null,
			isActive,
			staffServices: assignments.map((staffMembershipId) => ({
				staffMembershipId,
				durationMinutes: number(formData, "durationMinutes"),
				priceAmount: number(formData, "priceAmount"),
				bufferBeforeMinutes: number(formData, "bufferBeforeMinutes"),
				bufferAfterMinutes: number(formData, "bufferAfterMinutes"),
			})),
		});
		revalidatePath("/");
		return { success: "اطلاعات خدمت به‌روزرسانی شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "به‌روزرسانی خدمت انجام نشد." };
	}
}

export async function addSalonStaffAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const days = selectedDays(formData, "workingDays");
	const startsAt = timeOnly(text(formData, "startsAt"));
	const endsAt = timeOnly(text(formData, "endsAt"));
	if (!days.length || !startsAt || !endsAt || startsAt >= endsAt) {
		return { error: "روزهای کاری و ساعت شروع و پایان معتبر را مشخص کنید." };
	}
	try {
		await addSalonStaff(context.accessToken, context.salonId, {
			email: text(formData, "email"),
			fullName: text(formData, "fullName"),
			phone: optional(formData, "phone"),
			positionName: text(formData, "positionName"),
			positionDescription: optional(formData, "positionDescription"),
			canManage: formData.get("canManage") === "on",
			publicName: optional(formData, "publicName"),
			biography: optional(formData, "biography"),
			displayColor: "#d887a5",
			isBookable: true,
			acceptsOnline: true,
			workingHours: days.map((weekday) => ({ weekday, startsAt, endsAt })),
		});
		revalidatePath("/");
		return { success: "عضو جدید به سالن اضافه شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "افزودن عضو انجام نشد." };
	}
}

export async function updateStaffAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await updateSalonStaff(context.accessToken, context.salonId, text(formData, "staffMembershipId"), {
			publicName: optional(formData, "publicName"),
			biography: optional(formData, "biography"),
			displayColor: "#d887a5",
			isBookable: formData.get("isBookable") === "on",
			acceptsOnline: formData.get("acceptsOnline") === "on",
			isActive: formData.get("isActive") === "on",
		});
		revalidatePath("/");
		return { success: "پروفایل پرسنل به‌روزرسانی شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "به‌روزرسانی انجام نشد." };
	}
}

function selectedBookingServices(formData: FormData): BookingServiceSelection[] {
	return formData
		.getAll("serviceIds")
		.map(String)
		.filter(Boolean)
		.map((serviceId) => ({
			serviceId,
			staffMembershipId: optional(formData, `staff:${serviceId}`),
		}));
}

export async function checkBookingAvailabilityAction(formData: FormData): Promise<AvailabilityActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const services = selectedBookingServices(formData);
	if (!services.length || services.length > 8) return { error: "بین یک تا هشت خدمت انتخاب کنید." };
	try {
		const availability = await findBookingAvailability({ salonId: context.salonId, services });
		return { data: availability };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "بررسی زمان آزاد انجام نشد." };
	}
}

export async function createBookingAction(formData: FormData): Promise<CreateBookingActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const services = selectedBookingServices(formData);
	if (!services.length || services.length > 8) return { error: "بین یک تا هشت خدمت انتخاب کنید." };
	try {
		const booking = await createBooking({
			salonId: context.salonId,
			customerName: text(formData, "customerName"),
			customerPhone: text(formData, "customerPhone"),
			customerEmail: optional(formData, "customerEmail"),
			customerNote: optional(formData, "customerNote"),
			services,
		});
		revalidatePath("/");
		return { success: `رزرو با کد ${booking.bookingCode} ثبت شد.`, data: booking };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ثبت رزرو انجام نشد." };
	}
}

export async function checkPublicBookingAvailabilityAction(formData: FormData): Promise<AvailabilityActionResult> {
	const salonId = text(formData, "salonId");
	const services = selectedBookingServices(formData);
	if (!salonId) return { error: "شناسهٔ سالن معتبر نیست." };
	if (!services.length || services.length > 8) return { error: "بین یک تا هشت خدمت انتخاب کنید." };
	try {
		return { data: await findBookingAvailability({ salonId, services }) };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "بررسی زمان آزاد انجام نشد." };
	}
}

export async function createPublicBookingAction(formData: FormData): Promise<CreateBookingActionResult> {
	const salonId = text(formData, "salonId");
	const services = selectedBookingServices(formData);
	const customerName = text(formData, "customerName");
	const customerPhone = text(formData, "customerPhone");
	if (!salonId || !customerName || !customerPhone) return { error: "اطلاعات مشتری را کامل کنید." };
	if (!services.length || services.length > 8) return { error: "بین یک تا هشت خدمت انتخاب کنید." };
	try {
		const receipt = await createBooking({
			salonId,
			customerName,
			customerPhone,
			customerEmail: optional(formData, "customerEmail"),
			customerNote: optional(formData, "customerNote"),
			services,
		});
		return { success: `رزرو با کد ${receipt.bookingCode} ثبت شد.`, data: receipt };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ثبت رزرو انجام نشد." };
	}
}

export async function cancelPublicBookingAction(payload: { bookingId: string; salonId: string; bookingCode: string; customerPhone: string }) {
	if (!payload.bookingId || !payload.salonId || !payload.bookingCode.trim() || !payload.customerPhone.trim()) {
		return { error: "اطلاعات لازم برای لغو نوبت کامل نیست." };
	}
	try {
		const result = await cancelBooking(payload.bookingId, {
			salonId: payload.salonId,
			bookingCode: payload.bookingCode.trim(),
			customerPhone: payload.customerPhone.trim(),
			reason: "لغو توسط مشتری",
		});
		return { success: result.status };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "لغو نوبت انجام نشد." };
	}
}

export async function saveMyScheduleAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const workingHours = selectedDays(formData, "workingDays").map((weekday) => ({
		weekday,
		startsAt: timeOnly(text(formData, `startsAt:${weekday}`)),
		endsAt: timeOnly(text(formData, `endsAt:${weekday}`)),
	}));
	if (workingHours.some((hour) => !hour.startsAt || !hour.endsAt || hour.startsAt >= hour.endsAt)) {
		return { error: "برای هر روز انتخاب‌شده، ساعت شروع و پایان معتبر وارد کنید." };
	}
	const serviceIds = formData.getAll("offeredServiceIds").map(String).filter(Boolean);
	const offerings: StaffOffering[] = serviceIds.map((serviceId) => {
		const durationMinutes = Number(text(formData, `duration:${serviceId}`));
		const priceAmount = Number(text(formData, `price:${serviceId}`));
		return {
			serviceId,
			durationMinutes,
			priceAmount,
			bufferBeforeMinutes: Number(text(formData, `before:${serviceId}`) || 0),
			bufferAfterMinutes: Number(text(formData, `after:${serviceId}`) || 0),
		};
	});
	if (
		offerings.some(
			(offering, index) =>
				!text(formData, `duration:${serviceIds[index]}`) ||
				!text(formData, `price:${serviceIds[index]}`) ||
				!Number.isInteger(offering.durationMinutes) ||
				offering.durationMinutes < 1 ||
				!Number.isFinite(offering.priceAmount) ||
				offering.priceAmount < 0 ||
				!Number.isInteger(offering.bufferBeforeMinutes) ||
				offering.bufferBeforeMinutes < 0 ||
				!Number.isInteger(offering.bufferAfterMinutes) ||
				offering.bufferAfterMinutes < 0,
		)
	) {
		return { error: "مدت و قیمت هر خدمت را به‌درستی وارد کنید." };
	}
	const isBookable = formData.get("isBookable") === "on";
	if (isBookable && !offerings.length) return { error: "برای فعال بودن امکان رزرو، دست‌کم یک خدمت انتخاب کنید." };
	try {
		await setMySalonSchedule(context.accessToken, context.salonId, {
			isBookable,
			acceptsOnline: formData.get("acceptsOnline") === "on",
			workingHours,
			offerings,
		});
		revalidatePath("/");
		return { success: "برنامهٔ کاری و خدمات شما ذخیره شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ذخیرهٔ برنامه انجام نشد." };
	}
}

export async function getStaffTimeOffAction(staffMembershipId: string): Promise<{ error?: string; data?: StaffTimeOff[] }> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		return { data: await getStaffTimeOff(context.accessToken, context.salonId, staffMembershipId) };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "دریافت مرخصی‌ها انجام نشد." };
	}
}

export async function deleteTimeOffAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await deleteStaffTimeOff(context.accessToken, context.salonId, text(formData, "staffMembershipId"), text(formData, "timeOffId"));
		revalidatePath("/");
		return { success: "مرخصی حذف شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "حذف مرخصی انجام نشد." };
	}
}

export async function getBookingPaymentHistoryAction(bookingId: string): Promise<{ error?: string; data?: BookingPaymentHistory }> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		return { data: await getBookingPaymentHistory(context.accessToken, bookingId, context.salonId) };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "دریافت سوابق پرداخت انجام نشد." };
	}
}

export async function cancelBookingAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await cancelBooking(text(formData, "bookingId"), {
			salonId: context.salonId,
			bookingCode: text(formData, "bookingCode"),
			customerPhone: text(formData, "customerPhone"),
			reason: "لغو از پنل سالن",
		});
		revalidatePath("/");
		return { success: "رزرو لغو شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "لغو رزرو انجام نشد." };
	}
}

export async function registerPaymentAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	const amount = number(formData, "amount");
	if (amount <= 0) return { error: "مبلغ پرداخت باید بیشتر از صفر باشد." };
	try {
		await registerBookingPayment(context.accessToken, text(formData, "bookingId"), {
			salonId: context.salonId,
			idempotencyKey: crypto.randomUUID(),
			amount,
			currency: text(formData, "currency"),
			reference: optional(formData, "reference"),
		});
		revalidatePath("/");
		return { success: "پرداخت ثبت شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ثبت پرداخت انجام نشد." };
	}
}

export async function createClosureAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await createSalonClosure(context.accessToken, context.salonId, {
			startsAt: text(formData, "startsAt"),
			endsAt: text(formData, "endsAt"),
			reason: optional(formData, "reason") ?? undefined,
		});
		revalidatePath("/");
		return { success: "تعطیلی سالن ثبت شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ثبت تعطیلی انجام نشد." };
	}
}

export async function deleteClosureAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await deleteSalonClosure(context.accessToken, context.salonId, text(formData, "closureId"));
		revalidatePath("/");
		return { success: "تعطیلی حذف شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "حذف تعطیلی انجام نشد." };
	}
}

export async function createTimeOffAction(formData: FormData): Promise<ActionResult> {
	const context = readSalonContext();
	if ("error" in context) return context;
	try {
		await createStaffTimeOff(context.accessToken, context.salonId, text(formData, "staffMembershipId"), {
			startsAt: text(formData, "startsAt"),
			endsAt: text(formData, "endsAt"),
			reason: optional(formData, "reason") ?? undefined,
		});
		revalidatePath("/");
		return { success: "مرخصی پرسنل ثبت شد." };
	} catch (error) {
		return { error: error instanceof Error ? error.message : "ثبت مرخصی انجام نشد." };
	}
}
