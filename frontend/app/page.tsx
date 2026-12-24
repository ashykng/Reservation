import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { SALON_COOKIE, SESSION_COOKIE } from "@/config";
import { BackendApiError, createApiClient } from "@/src/api/api-client";
import { getSalonReferenceOptions } from "@/src/api/reference-data";
import type { SalonCalendarBooking, SalonClosure, SalonSetup, StaffTimeOff } from "@/src/api/types";
import { SalonDashboard } from "./dashboard";
import { SalonOnboarding } from "./onboarding";

export default async function Home() {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	if (!accessToken) redirect("/salons");
	const salonId = cookies().get(SALON_COOKIE)?.value;
	if (!salonId) return renderOnboarding();

	const now = new Date();
	const to = new Date(now.getTime() + 30 * 24 * 60 * 60 * 1000);
	try {
		const [setup, appointments, closures, referenceOptions] = await Promise.all([
			(async () => {
				const api = createApiClient(accessToken);
				await api.client.getSetup(salonId);
				return api.getResponseBody<SalonSetup>();
			})(),
			(async () => {
				const api = createApiClient(accessToken);
				await api.client.getCalendar(salonId, now, to, undefined);
				return api.getResponseBody<SalonCalendarBooking[]>();
			})(),
			(async () => {
				const api = createApiClient(accessToken);
				await api.client.getClosures(salonId);
				return api.getResponseBody<SalonClosure[]>();
			})(),
			getSalonReferenceOptions(),
		]);
		const timeOff = (await Promise.all(setup.staff.map(async (staff) => {
			const api = createApiClient(accessToken);
			await api.client.getStaffTimeOff(salonId, staff.membershipId);
			return api.getResponseBody<StaffTimeOff[]>();
		}))).flat();
		return <SalonDashboard setup={setup} appointments={appointments} closures={closures} timeOff={timeOff} {...referenceOptions} />;
	} catch (error) {
		if (error instanceof BackendApiError && error.status === 401) redirect("/sign-in");
		if (error instanceof BackendApiError && error.status === 403) redirect("/my-schedule");
		if (error instanceof BackendApiError && error.status === 404) return renderOnboarding();
		return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="max-w-lg rounded-3xl bg-white p-8 text-center shadow-sm"><h1 className="text-xl font-bold">دریافت اطلاعات سالن انجام نشد</h1><p className="mt-3 leading-7 text-slate-600">{error instanceof Error ? error.message : "ارتباط با سرور برقرار نشد."}</p><p className="mt-3 text-sm text-slate-500">اتصال بک‌اند و شناسهٔ سالن را بررسی کنید و صفحه را دوباره بارگذاری کنید.</p></section></main>;
  }
}

async function renderOnboarding() {
	try {
		const referenceOptions = await getSalonReferenceOptions();
		return <SalonOnboarding {...referenceOptions} />;
	} catch (error) {
		return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="max-w-lg rounded-3xl bg-white p-8 text-center shadow-sm"><h1 className="text-xl font-bold">دریافت اطلاعات پایه انجام نشد</h1><p className="mt-3 leading-7 text-slate-600">{error instanceof Error ? error.message : "ارتباط با سرور برقرار نشد."}</p><p className="mt-3 text-sm text-slate-500">برای نمایش استان‌ها و روزهای هفته، اتصال بک‌اند را بررسی و صفحه را دوباره بارگذاری کنید.</p></section></main>;
	}
}
