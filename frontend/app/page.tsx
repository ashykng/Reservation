import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { SALON_COOKIE, SESSION_COOKIE } from "@/config";
import { BackendApiError, getSalonCalendar, getSalonClosures, getSalonSetup, getStaffTimeOff } from "@/src/api/backend-client";
import { SalonDashboard } from "./dashboard";
import { SalonOnboarding } from "./onboarding";

export default async function Home() {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	if (!accessToken) redirect("/salons");
	const salonId = cookies().get(SALON_COOKIE)?.value;
	if (!salonId) return <SalonOnboarding />;

	const now = new Date();
	const to = new Date(now.getTime() + 30 * 24 * 60 * 60 * 1000);
	try {
		const [setup, appointments, closures] = await Promise.all([
			getSalonSetup(accessToken, salonId),
			getSalonCalendar(accessToken, salonId, now.toISOString(), to.toISOString()),
			getSalonClosures(accessToken, salonId),
		]);
		const timeOff = (await Promise.all(setup.staff.map((staff) => getStaffTimeOff(accessToken, salonId, staff.membershipId)))).flat();
		return <SalonDashboard setup={setup} appointments={appointments} closures={closures} timeOff={timeOff} />;
	} catch (error) {
		if (error instanceof BackendApiError && error.status === 401) redirect("/sign-in");
		if (error instanceof BackendApiError && error.status === 403) redirect("/my-schedule");
		if (error instanceof BackendApiError && error.status === 404) return <SalonOnboarding />;
		return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="max-w-lg rounded-3xl bg-white p-8 text-center shadow-sm"><h1 className="text-xl font-bold">دریافت اطلاعات سالن انجام نشد</h1><p className="mt-3 leading-7 text-slate-600">{error instanceof Error ? error.message : "ارتباط با سرور برقرار نشد."}</p><p className="mt-3 text-sm text-slate-500">اتصال بک‌اند و شناسهٔ سالن را بررسی کنید و صفحه را دوباره بارگذاری کنید.</p></section></main>;
  }
}
