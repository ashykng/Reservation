"use client";

import { useState } from "react";
import Link from "next/link";
import { Flower2, KeyRound, Sparkles } from "lucide-react";

import { createSalonAction, connectSalonAction } from "@/app/actions";
import { signOut } from "@/app/(auth)/actions";
import { ActionForm } from "@/app/_components/action-form";
import { ProvinceCityFields } from "@/app/_components/reference-fields";
import type { Province, WeekdayOption } from "@/src/api/types";

export function SalonOnboarding({ provinces, weekdays }: { provinces: Province[]; weekdays: WeekdayOption[] }) {
	const [name, setName] = useState("");
	const [slug, setSlug] = useState("");
	const [tab, setTab] = useState<"create" | "connect">("create");

	function updateName(value: string) {
		setName(value);
		if (!slug || slug === slugify(name)) setSlug(slugify(value));
	}

	return (
		<main className="min-h-screen bg-[#faf7f8] px-4 py-10 md:px-8">
			<div className="mx-auto max-w-5xl">
				<header className="mb-10 flex items-center justify-between gap-3">
					<div className="flex items-center gap-3">
						<div className="grid size-12 place-items-center rounded-2xl bg-[#8d4b68] text-white"><Flower2 size={25} /></div>
						<div>
							<p className="text-sm font-bold text-[#8d4b68]">نوبت‌بان</p>
							<p className="text-xs text-slate-500">مدیریت هوشمند سالن زیبایی</p>
						</div>
					</div>
					<form action={signOut}><button className="secondary-button" type="submit">خروج از حساب</button></form>
				</header>
				<div className="grid gap-8 lg:grid-cols-[.8fr_1.2fr]">
					<section className="rounded-[2rem] bg-[#8d4b68] p-8 text-white md:p-10">
						<div className="mb-8 grid size-14 place-items-center rounded-2xl bg-white/15"><Sparkles size={27} /></div>
						<p className="mb-3 text-sm text-rose-100">شروع مدیریت سالن</p>
						<h1 className="mb-4 text-3xl font-bold leading-relaxed md:text-4xl">زیباییِ کارهای روزمره، با نظم بیشتر</h1>
						<p className="max-w-md leading-8 text-rose-50/90">سالن‌تان را بسازید یا با شناسهٔ سالن موجود متصل شوید تا نوبت‌ها، خدمات، همکاران و تنظیمات رزرو را مدیریت کنید.</p>
						<div className="mt-10 rounded-2xl border border-white/20 bg-white/10 p-4 text-sm leading-7 text-rose-50">
							برای افزودن همکار، او باید ابتدا در همین سامانه حساب کاربری بسازد؛ سپس می‌توانید با ایمیل ثبت‌شده به سالن اضافه‌اش کنید.
						</div>
					</section>
					<section className="rounded-[2rem] border border-rose-100 bg-white p-6 shadow-sm md:p-8">
						<div className="mb-6 flex rounded-xl bg-slate-50 p-1">
							<button className={`flex-1 rounded-lg px-4 py-3 text-sm font-semibold ${tab === "create" ? "bg-white text-[#8d4b68] shadow-sm" : "text-slate-500"}`} onClick={() => setTab("create")} type="button">ایجاد سالن</button>
							<button className={`flex-1 rounded-lg px-4 py-3 text-sm font-semibold ${tab === "connect" ? "bg-white text-[#8d4b68] shadow-sm" : "text-slate-500"}`} onClick={() => setTab("connect")} type="button">اتصال به سالن</button>
						</div>
						{tab === "create" ? (
							<ActionForm action={createSalonAction} className="space-y-5">
								<div className="grid gap-4 sm:grid-cols-2">
									<Field label="نام سالن"><input className="field" name="name" onChange={(event) => updateName(event.target.value)} required value={name} /></Field>
									<Field label="شناسهٔ کوتاه لاتین"><input className="field text-left" dir="ltr" name="slug" onChange={(event) => setSlug(event.target.value)} pattern="[a-z0-9]+(?:-[a-z0-9]+)*" required value={slug} /></Field>
									<Field label="نام مدیر"><input className="field" name="ownerName" /></Field>
									<Field label="تلفن سالن"><input className="field text-left" dir="ltr" name="phone" /></Field>
										<ProvinceCityFields provinces={provinces} />
									<Field label="ایمیل سالن"><input className="field text-left" dir="ltr" name="email" type="email" /></Field>
									<Field label="نشانی"><input className="field" name="address" /></Field>
									<Field label="واحد پول"><select className="field" defaultValue="IRR" name="currency"><option value="IRR">ریال (IRR)</option><option value="USD">دلار (USD)</option><option value="EUR">یورو (EUR)</option></select></Field>
								</div>
								<Field label="روزهای کاری">
									<div className="flex flex-wrap gap-2">
										{weekdays.map((day) => <label className="flex cursor-pointer items-center gap-2 rounded-full bg-slate-50 px-3 py-2 text-sm" key={day.value}><input defaultChecked={day.value !== 5} name="businessDays" type="checkbox" value={day.value} />{day.label}</label>)}
									</div>
								</Field>
								<div className="grid gap-4 sm:grid-cols-2">
									<Field label="شروع ساعت کاری"><input className="field text-left" defaultValue="09:00" dir="ltr" name="opensAt" required type="time" /></Field>
									<Field label="پایان ساعت کاری"><input className="field text-left" defaultValue="18:00" dir="ltr" name="closesAt" required type="time" /></Field>
								</div>
								<div className="grid gap-4 sm:grid-cols-2">
									<Field label="منطقهٔ زمانی"><input className="field text-left" defaultValue="Asia/Tehran" dir="ltr" name="timezone" required /></Field>
									<Field label="مبلغ بیعانه (در صورت نیاز)"><input className="field text-left" defaultValue="0" dir="ltr" min="0" name="depositValue" type="number" /></Field>
								</div>
								<button className="primary-button w-full" type="submit">ساخت پنل سالن</button>
							</ActionForm>
						) : (
							<ActionForm action={connectSalonAction} className="space-y-5">
								<div className="mb-5 grid size-12 place-items-center rounded-2xl bg-rose-50 text-[#8d4b68]"><KeyRound size={22} /></div>
								<p className="text-sm leading-7 text-slate-600">شناسهٔ سالن را از مالک یا مدیر سالن دریافت کنید. اتصال فقط زمانی انجام می‌شود که حساب شما دسترسی داشته باشد.</p>
								<Field label="شناسهٔ سالن"><input className="field text-left" dir="ltr" name="salonId" placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx" required /></Field>
								<button className="primary-button w-full" type="submit">اتصال و ادامه</button>
							</ActionForm>
						)}
						<div className="mt-6 border-t border-slate-100 pt-4 text-center text-sm text-slate-500">
							همکار سالن هستید؟ <Link className="font-semibold text-[#8d4b68] hover:underline" href="/my-schedule">تنظیم برنامهٔ شخصی</Link>
						</div>
					</section>
				</div>
			</div>
		</main>
	);
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
	return <div className="grid gap-2 text-sm font-medium text-slate-700"><span>{label}</span>{children}</div>;
}

function slugify(value: string) {
	return value.trim().toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
}
