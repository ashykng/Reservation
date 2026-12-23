"use client";

import { useState } from "react";

import { saveMyScheduleAction } from "@/app/actions";
import { ActionForm } from "@/app/_components/action-form";
type ScheduleService = { id: string; name: string; defaultDurationMinutes: number; defaultPriceAmount: number };
const weekDays = [
	{ value: 6, label: "شنبه" }, { value: 0, label: "یکشنبه" }, { value: 1, label: "دوشنبه" },
	{ value: 2, label: "سه‌شنبه" }, { value: 3, label: "چهارشنبه" }, { value: 4, label: "پنجشنبه" }, { value: 5, label: "جمعه" },
];

export function StaffScheduleForm({ services }: { services: ScheduleService[] }) {
	const [days, setDays] = useState<number[]>([6, 0, 1, 2, 3, 4]);
	const [offerings, setOfferings] = useState<string[]>([]);

	return <ActionForm action={saveMyScheduleAction} className="space-y-6">
		<section className="space-y-3">
			<div><h2 className="section-title">روزها و ساعت‌های حضور</h2><p className="mt-1 text-sm text-slate-500">برای هر روز، ساعت شروع و پایان را مشخص کنید.</p></div>
			{weekDays.map((day) => {
				const active = days.includes(day.value);
				return <div className="grid gap-3 rounded-xl bg-slate-50 p-3 sm:grid-cols-[1fr_1fr_1fr] sm:items-end" key={day.value}>
					<label className="flex items-center gap-2 pb-2 text-sm font-medium"><input checked={active} className="size-4 accent-[#8d4b68]" name="workingDays" onChange={(event) => setDays((current) => event.target.checked ? [...current, day.value] : current.filter((value) => value !== day.value))} type="checkbox" value={day.value} />{day.label}</label>
					<label className="grid gap-1 text-xs text-slate-500">شروع<input className="field text-left" disabled={!active} dir="ltr" defaultValue="09:00" name={`startsAt:${day.value}`} required={active} type="time" /></label>
					<label className="grid gap-1 text-xs text-slate-500">پایان<input className="field text-left" disabled={!active} dir="ltr" defaultValue="18:00" name={`endsAt:${day.value}`} required={active} type="time" /></label>
				</div>;
			})}
		</section>

		<section className="space-y-3">
			<div><h2 className="section-title">خدماتی که ارائه می‌دهید</h2><p className="mt-1 text-sm text-slate-500">مدت و قیمت می‌تواند برای هر همکار متفاوت باشد. این تنظیمات در نوبت‌های آینده اعمال می‌شود.</p></div>
			{services.length ? services.map((service) => {
					const active = offerings.includes(service.id);
					return <article className="rounded-2xl border border-slate-100 p-4" key={service.id}>
						<label className="flex items-center gap-3 font-semibold"><input checked={active} className="size-4 accent-[#8d4b68]" name="offeredServiceIds" onChange={(event) => setOfferings((current) => event.target.checked ? [...current, service.id] : current.filter((id) => id !== service.id))} type="checkbox" value={service.id} />{service.name}</label>
						{active && <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-4"><Field label="مدت (دقیقه)"><input className="field text-left" defaultValue={service.defaultDurationMinutes} dir="ltr" min="1" name={`duration:${service.id}`} required type="number" /></Field><Field label="قیمت"><input className="field text-left" defaultValue={service.defaultPriceAmount} dir="ltr" min="0" name={`price:${service.id}`} required type="number" /></Field><Field label="بافر قبل (دقیقه)"><input className="field text-left" defaultValue="0" dir="ltr" min="0" name={`before:${service.id}`} type="number" /></Field><Field label="بافر بعد (دقیقه)"><input className="field text-left" defaultValue="0" dir="ltr" min="0" name={`after:${service.id}`} type="number" /></Field></div>}
					</article>;
				}) : <p className="rounded-xl bg-amber-50 p-4 text-sm text-amber-900">مدیر سالن هنوز خدمتی تعریف نکرده است.</p>}
		</section>

		<div className="flex flex-wrap gap-5"><Toggle label="پذیرش نوبت" name="isBookable" checked /><Toggle label="پذیرش رزرو آنلاین" name="acceptsOnline" checked /></div>
		<p className="rounded-xl bg-amber-50 p-4 text-xs leading-6 text-amber-900">با ذخیرهٔ این فرم، برنامهٔ هفتگی و فهرست خدمات شما با مقادیر بالا جایگزین می‌شوند. پیش از ذخیره، روزها و خدمت‌های موردنظر را کامل انتخاب کنید.</p>
		<button className="primary-button" type="submit">ذخیرهٔ برنامه و خدمات</button>
	</ActionForm>;
}

function Field({ label, children }: { label: string; children: React.ReactNode }) { return <label className="grid gap-2 text-sm font-medium text-slate-700"><span>{label}</span>{children}</label>; }
function Toggle({ label, name, checked }: { label: string; name: string; checked?: boolean }) { return <label className="inline-flex items-center gap-2 text-sm text-slate-600"><input className="size-4 accent-[#8d4b68]" defaultChecked={checked} name={name} type="checkbox" />{label}</label>; }
