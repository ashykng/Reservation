import Link from "next/link";
import { notFound } from "next/navigation";
import { ArrowRight, Clock3, MapPin, Phone, Sparkles } from "lucide-react";

import { PublicBookingComposer } from "@/app/_components/public-booking-composer";
import { BackendApiError, createApiClient } from "@/src/api/api-client";
import type { PublicSalonCatalog } from "@/src/api/types";

export default async function PublicSalonPage({ params }: { params: { salonId: string } }) {
	let catalog;
	try {
		const api = createApiClient();
		await api.client.getPublicCatalog(params.salonId);
		catalog = api.getResponseBody<PublicSalonCatalog>();
	} catch (error) {
		if (error instanceof BackendApiError && error.status === 404) notFound();
		return <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4" dir="rtl"><section className="panel-card max-w-lg text-center"><h1 className="text-xl font-bold">اطلاعات سالن بارگذاری نشد</h1><p className="mt-3 text-sm leading-7 text-slate-500">{error instanceof Error ? error.message : "ارتباط با سرور برقرار نشد."}</p><Link className="primary-button mt-5 inline-flex" href="/salons">بازگشت به سالن‌ها</Link></section></main>;
	}

	return <main className="min-h-screen bg-[#faf7f8] px-4 py-6 sm:px-7 lg:px-10" dir="rtl">
		<div className="mx-auto max-w-5xl">
			<Link className="mb-6 inline-flex items-center gap-2 text-sm font-semibold text-[#8d4b68]" href="/salons"><ArrowRight size={17} />بازگشت به فهرست سالن‌ها</Link>
			<header className="relative mb-7 overflow-hidden rounded-[2rem] bg-gradient-to-l from-[#79435c] to-[#a96380] p-7 text-white sm:p-10">
				<div className="relative z-10">
					<p className="text-sm text-rose-100">رزرو آنلاین</p><h1 className="mt-2 text-3xl font-bold">{catalog.salon.name}</h1>
					<div className="mt-4 flex flex-wrap gap-x-5 gap-y-2 text-sm text-rose-50">{catalog.salon.city && <span className="inline-flex items-center gap-2"><MapPin size={16} />{catalog.salon.city}{catalog.salon.address ? `، ${catalog.salon.address}` : ""}</span>}{catalog.salon.phone && <a className="inline-flex items-center gap-2" href={`tel:${catalog.salon.phone}`} dir="ltr"><Phone size={15} />{catalog.salon.phone}</a>}<span className="inline-flex items-center gap-2"><Clock3 size={15} />رزرو تا {new Intl.NumberFormat("fa-IR").format(catalog.bookingInfo.maxAdvanceDays)} روز آینده</span></div>
				</div>
				<div className="pointer-events-none absolute -left-7 -top-20 size-60 rounded-full border-[35px] border-white/10" />
			</header>
			{catalog.bookingInfo.minAdvanceMinutes > 0 && <p className="mb-5 rounded-xl border border-amber-100 bg-amber-50 p-4 text-sm leading-6 text-amber-900">رزرو باید دست‌کم {new Intl.NumberFormat("fa-IR").format(catalog.bookingInfo.minAdvanceMinutes)} دقیقه زودتر انجام شود. {catalog.bookingInfo.allowCustomerCancellation ? `لغو نوبت تا ${new Intl.NumberFormat("fa-IR").format(catalog.bookingInfo.cancellationCutoffMinutes)} دقیقه پیش از شروع امکان‌پذیر است.` : "لغو آنلاین توسط مشتری فعال نیست."}</p>}
			<section className="panel-card">
				<div className="mb-6 flex items-center gap-3"><span className="grid size-11 place-items-center rounded-xl bg-rose-50 text-[#8d4b68]"><Sparkles size={21} /></span><div><h2 className="section-title">رزرو نوبت</h2><p className="mt-1 text-xs text-slate-500">قیمت و مدت نهایی بر اساس همکار انتخابی محاسبه می‌شود.</p></div></div>
				<PublicBookingComposer catalog={catalog} />
			</section>
			<footer className="py-6 text-center text-xs text-slate-400">نوبت‌بان · اطلاعات رزرو شما فقط برای هماهنگی با سالن استفاده می‌شود.</footer>
		</div>
	</main>;
}
