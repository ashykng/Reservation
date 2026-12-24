import Link from "next/link";
import { ArrowLeft, MapPin, Search, Sparkles } from "lucide-react";

import { ProvinceCityFields } from "@/app/_components/reference-fields";
import { BackendApiError, createApiClient } from "@/src/api/api-client";
import type { Province, PublicSalonSearchResult } from "@/src/api/types";

type SalonSearchPageProps = {
	searchParams: { searchTerm?: string; city?: string; page?: string };
};

export default async function SalonSearchPage({ searchParams }: SalonSearchPageProps) {
	const searchTerm = searchParams.searchTerm?.trim() ?? "";
	const city = searchParams.city?.trim() ?? "";
	const page = Math.max(1, Number(searchParams.page) || 1);
	let result: PublicSalonSearchResult | undefined;
	let error: string | undefined;
	let provinces: Province[] = [];
	try {
		const [salons, provinceOptions] = await Promise.all([
			(async () => {
				const api = createApiClient();
				await api.client.getPublicSalons(searchTerm, city, page, 12);
				return api.getResponseBody<PublicSalonSearchResult>();
			})(),
			(async () => {
				const api = createApiClient();
				await api.client.getProvinces();
				return api.getResponseBody<Province[]>();
			})(),
		]);
		result = salons;
		provinces = provinceOptions.filter((province) => province.isActive);
	} catch (cause) {
		error = cause instanceof BackendApiError ? cause.message : "ارتباط با فهرست سالن‌ها برقرار نشد.";
	}

	return (
		<main className="min-h-screen bg-[#faf7f8] px-4 py-6 sm:px-7 lg:px-10" dir="rtl">
			<div className="mx-auto max-w-6xl">
				<header className="mb-12 flex items-center justify-between gap-4">
					<Link className="flex items-center gap-3" href="/salons"><span className="grid size-11 place-items-center rounded-2xl bg-[#8d4b68] text-white"><Sparkles size={22} /></span><span><span className="block font-bold text-[#79435c]">نوبت‌بان</span><span className="text-xs text-slate-500">رزرو آسان خدمات زیبایی</span></span></Link>
					<Link className="secondary-button inline-flex items-center gap-2" href="/sign-in">ورود سالن‌داران<ArrowLeft size={16} /></Link>
				</header>

				<section className="relative mb-8 overflow-hidden rounded-[2rem] bg-gradient-to-l from-[#79435c] via-[#965a73] to-[#b77891] px-6 py-10 text-white sm:px-10 sm:py-14">
					<div className="relative z-10 max-w-2xl">
						<p className="text-sm font-semibold text-rose-100">رزرو آنلاین سالن‌های زیبایی زنانه</p>
						<h1 className="mt-3 text-3xl font-bold leading-relaxed sm:text-4xl">سالن دلخواهت را پیدا کن، نوبتت را آنلاین بگیر</h1>
						<p className="mt-3 max-w-xl text-sm leading-7 text-rose-50/90">خدمات، هزینه و اولین زمان آزاد را ببین و بدون تماس تلفنی رزروت را ثبت کن.</p>
					</div>
					<div className="pointer-events-none absolute -left-12 -top-20 size-72 rounded-full border-[38px] border-white/10" />
				</section>

				<form action="/salons" className="panel-card mb-8 grid gap-3 sm:grid-cols-[1fr_1fr_1fr_auto] sm:items-end">
					<label className="grid gap-2 text-sm font-medium text-slate-700"><span>نام سالن</span><input className="field" defaultValue={searchTerm} name="searchTerm" placeholder="مثلاً سالن مهتاب" /></label>
					<ProvinceCityFields initialCity={city} provinces={provinces} />
					<button className="primary-button inline-flex items-center justify-center gap-2" type="submit"><Search size={17} />جست‌وجو</button>
				</form>

				<div className="mb-4 flex items-center justify-between gap-3"><h2 className="text-xl font-bold">سالن‌های قابل رزرو</h2>{result && <span className="text-sm text-slate-500">{new Intl.NumberFormat("fa-IR").format(result.totalCount)} سالن</span>}</div>
				{error ? <div className="panel-card text-sm leading-7 text-rose-700" role="alert">{error}<p className="mt-2 text-slate-500">آدرس و وضعیت اجرای API بک‌اند را بررسی کنید.</p></div> : null}
				{result && result.salons.length ? <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">{result.salons.map((salon) => <article className="panel-card flex flex-col" key={salon.id}>
					<div className="mb-4 flex items-start gap-3"><span className="grid size-12 shrink-0 place-items-center rounded-2xl bg-rose-50 text-[#8d4b68]"><Sparkles size={22} /></span><div className="min-w-0"><h3 className="truncate text-lg font-bold">{salon.name}</h3><p className="mt-1 text-xs text-slate-500" dir="ltr">{salon.slug}</p></div></div>
					{(salon.city || salon.address) && <p className="mb-4 flex items-start gap-2 text-sm leading-6 text-slate-500"><MapPin className="mt-1 shrink-0" size={16} />{[salon.city, salon.address].filter(Boolean).join("، ")}</p>}
					<div className="mt-auto flex items-center justify-between border-t border-slate-100 pt-4"><span className="text-xs text-slate-500">رزرو آنلاین · {salon.currency}</span><Link className="inline-flex items-center gap-2 text-sm font-bold text-[#8d4b68] hover:text-[#6f374f]" href={`/salons/${salon.id}`}>دیدن خدمات<ArrowLeft size={16} /></Link></div>
				</article>)}</div> : result && <div className="panel-card py-12 text-center"><p className="font-bold">سالن منطبق با جست‌وجو پیدا نشد</p><p className="mt-2 text-sm text-slate-500">نام سالن یا شهر دیگری را جست‌وجو کنید.</p></div>}
				{result && result.totalCount > result.page * result.pageSize && <div className="mt-7 text-center"><Link className="secondary-button inline-flex" href={`/salons?${new URLSearchParams({ ...(searchTerm ? { searchTerm } : {}), ...(city ? { city } : {}), page: String(page + 1) })}`}>نمایش سالن‌های بیشتر</Link></div>}
				<footer className="mt-12 border-t border-rose-100 py-6 text-center text-xs text-slate-400">نوبت‌بان · تجربهٔ ساده‌تر رزرو خدمات زیبایی</footer>
			</div>
		</main>
	);
}
