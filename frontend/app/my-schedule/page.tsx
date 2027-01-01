import Link from "next/link";
import { cookies } from "next/headers";

import { ActionForm } from "@/app/_components/action-form";
import { StaffScheduleForm } from "@/app/_components/staff-schedule-form";
import { connectSalonAction } from "@/app/actions";
import { SALON_COOKIE, SESSION_COOKIE } from "@/config";
import { BackendApiError, createApiClient } from "@/src/api/api-client";
import { getSalonReferenceOptions } from "@/src/api/reference-data";
import type { SalonService, StaffMySchedule } from "@/src/api/types";

export default async function MySchedulePage() {
	const accessToken = cookies().get(SESSION_COOKIE)?.value;
	const salonId = cookies().get(SALON_COOKIE)?.value;
	if (!accessToken) return <Feedback title="برای ادامه وارد شوید" description="ورود به حساب همکاران سالن برای مدیریت ساعت‌ها و خدمات لازم است." />;
	if (!salonId) return <ConnectSalon />;

	try {
		const servicesApi = createApiClient(accessToken);
		const scheduleApi = createApiClient(accessToken);
		const [referenceOptions] = await Promise.all([
			getSalonReferenceOptions(),
			servicesApi.client.getServiceCatalog(salonId),
			scheduleApi.client.getMySchedule(salonId),
		]);
		const services = servicesApi.getResponseBody<Pick<SalonService, "id" | "categoryId" | "categoryName" | "name" | "description" | "defaultDurationMinutes" | "defaultPriceAmount" | "depositValue">[]>();
		const schedule = scheduleApi.getResponseBody<StaffMySchedule>();
		return <main className="min-h-screen bg-[#faf7f8] px-4 py-8 sm:px-7" dir="rtl"><div className="mx-auto max-w-4xl">
			<header className="mb-7 flex flex-wrap items-center justify-between gap-4"><div><p className="text-sm font-bold text-[#8d4b68]">نوبت‌بان · پنل همکار</p><h1 className="mt-2 text-2xl font-bold">برنامهٔ کاری من</h1><p className="mt-2 text-sm text-slate-500">ساعات حضور، نرخ و مدت خدمات قابل رزرو خود را مدیریت کنید.</p></div><Link className="secondary-button" href="/">بازگشت به پنل</Link></header>
			{services.length ? <section className="panel-card"><StaffScheduleForm initialSchedule={schedule} services={services} weekdays={referenceOptions.weekdays} /></section> : <section className="panel-card"><p className="font-bold">خدمتی برای انتخاب وجود ندارد</p><p className="mt-2 text-sm text-slate-500">از مدیر سالن بخواهید ابتدا خدمات سالن را تعریف کند.</p></section>}
		</div></main>;
	} catch (error) {
		const message = error instanceof BackendApiError && error.status === 403 ? "این حساب عضو فعال این سالن نیست. شناسهٔ سالن را بررسی کنید." : error instanceof Error ? error.message : "دریافت خدمات سالن انجام نشد.";
		return <Feedback title="دسترسی به برنامه ممکن نیست" description={message} />;
	}
}

function ConnectSalon() {
	return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="panel-card w-full max-w-lg"><h1 className="text-xl font-bold">اتصال به سالن</h1><p className="mb-5 mt-2 text-sm leading-7 text-slate-500">شناسهٔ سالن را از مدیر دریافت کنید؛ حساب شما باید عضو سالن باشد.</p><ActionForm action={connectSalonAction} className="space-y-4"><label className="grid gap-2 text-sm font-medium">شناسهٔ سالن<input className="field text-left" dir="ltr" name="salonId" required /></label><button className="primary-button w-full" type="submit">اتصال و ادامه</button></ActionForm></section></main>;
}

function Feedback({ title, description }: { title: string; description: string }) {
	return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="panel-card max-w-lg text-center"><h1 className="text-xl font-bold">{title}</h1><p className="mt-3 text-sm leading-7 text-slate-500">{description}</p><Link className="primary-button mt-5 inline-flex" href="/sign-in">ورود به حساب</Link></section></main>;
}
