"use client";

import { useState, type FormEvent } from "react";
import { CalendarClock, CheckCircle2, Clock3, Sparkles } from "lucide-react";

import { checkBookingAvailabilityAction, createBookingAction } from "@/app/actions";
import type { BookingAvailability, BookingReceipt, SalonService, SalonStaff } from "@/src/api/backend-client";

type BookingComposerProps = {
	services: SalonService[];
	staff: SalonStaff[];
	currency: string;
};

type ActionResult<T> = { error?: string; success?: string; data?: T };

export function BookingComposer({ services, staff, currency }: BookingComposerProps) {
	const [availability, setAvailability] = useState<BookingAvailability | null>();
	const [receipt, setReceipt] = useState<BookingReceipt>();
	const [selectedServices, setSelectedServices] = useState<string[]>([]);
	const [message, setMessage] = useState<{ text: string; error: boolean }>();
	const [checking, setChecking] = useState(false);
	const [submitting, setSubmitting] = useState(false);

	function invalidateEstimate() {
		setAvailability(undefined);
		setReceipt(undefined);
		setMessage(undefined);
	}

	async function checkAvailability(event: FormEvent<HTMLFormElement>) {
		event.preventDefault();
		setChecking(true);
		setMessage(undefined);
		setReceipt(undefined);
		try {
			const result = await checkBookingAvailabilityAction(formDataInSelectionOrder(event.currentTarget, selectedServices));
			if (result.error) {
				setAvailability(undefined);
				setMessage({ text: result.error, error: true });
			} else if (!result.data) {
				setAvailability(null);
				setMessage({ text: "برای این ترکیب خدمت و همکار، زمان آزادی پیدا نشد.", error: false });
			} else {
				setAvailability(result.data);
				setMessage({ text: "اولین زمان آزاد محاسبه شد. برای نهایی‌کردن، رزرو را ثبت کنید.", error: false });
			}
		} catch {
			setMessage({ text: "بررسی زمان آزاد انجام نشد. دوباره تلاش کنید.", error: true });
		} finally {
			setChecking(false);
		}
	}

	async function submitBooking(form: HTMLFormElement) {
		setSubmitting(true);
		setMessage(undefined);
		try {
			const result = await createBookingAction(formDataInSelectionOrder(form, selectedServices));
			if (result.error) {
				setReceipt(undefined);
				setMessage({ text: result.error, error: true });
			} else if (result.data) {
				setReceipt(result.data);
				setAvailability(result.data);
				setMessage({ text: `رزرو با کد ${result.data.bookingCode} ثبت شد.`, error: false });
			}
		} catch {
			setMessage({ text: "ثبت رزرو انجام نشد. دوباره تلاش کنید.", error: true });
		} finally {
			setSubmitting(false);
		}
	}

	const activeServices = services.filter((service) => service.isActive);

	return (
		<div className="space-y-5">
			<div className="rounded-xl bg-white p-4 text-sm leading-7 text-slate-600">
				<p className="font-semibold text-[#79435c]">برآورد زمان و هزینه</p>
				<p>زمان‌بندی از روی ساعات حضور و رزروهای موجود انجام می‌شود؛ خدمات انتخابی نیز به‌ترتیب و پشت‌سرهم در نظر گرفته می‌شوند. رزرو نهایی دوباره در سرور محاسبه خواهد شد.</p>
				<p className="mt-1 text-xs text-slate-500">طبق API فعلی، ثبت رزرو در اولین زمان آزاد انجام می‌شود و انتخاب ساعت دلخواه هنوز پشتیبانی نمی‌شود.</p>
			</div>

			{activeServices.length ? (
				<form className="space-y-4" onChange={invalidateEstimate} onSubmit={checkAvailability}>
					<div className="grid gap-3 sm:grid-cols-2">
						{activeServices.map((service) => {
							const assignments = service.staffServices.filter((assignment) => staff.some((member) => member.membershipId === assignment.staffMembershipId && member.isActive && member.isBookable && member.acceptsOnline));
							return (
								<div className="rounded-xl border border-rose-100 bg-white p-3" key={service.id}>
									<label className="flex cursor-pointer items-start gap-3">
										<input className="mt-1 accent-[#8d4b68]" checked={selectedServices.includes(service.id)} name="serviceIds" onChange={(event) => { setSelectedServices((current) => event.target.checked ? [...current, service.id] : current.filter((id) => id !== service.id)); invalidateEstimate(); }} type="checkbox" value={service.id} />
										<span className="min-w-0 flex-1">
											<span className="block font-semibold">{service.name}</span>
											<span className="mt-1 block text-xs text-slate-500">حدود {service.defaultDurationMinutes} دقیقه · از {money(service.defaultPriceAmount, currency)}</span>
										</span>
									</label>
									<label className="mt-3 grid gap-1.5 text-xs text-slate-500">
										<span>ترجیح ارائه‌دهنده (اختیاری)</span>
										<select className="field min-h-10" name={`staff:${service.id}`} onChange={invalidateEstimate}>
											<option value="">هر همکار آزاد</option>
											{assignments.map((assignment) => {
												const member = staff.find((person) => person.membershipId === assignment.staffMembershipId);
												if (!member) return null;
												return <option key={assignment.staffMembershipId} value={assignment.staffMembershipId}>{member.publicName || member.fullName} · {assignment.durationMinutes} دقیقه · {money(assignment.priceAmount, currency)}</option>;
											})}
										</select>
									</label>
								</div>
							);
						})}
					</div>

					<div className="grid gap-3 sm:grid-cols-2">
						<Field label="نام مشتری"><input className="field" name="customerName" required /></Field>
						<Field label="شمارهٔ تماس"><input className="field text-left" dir="ltr" name="customerPhone" required /></Field>
						<Field label="ایمیل (اختیاری)"><input className="field text-left" dir="ltr" name="customerEmail" type="email" /></Field>
						<Field label="یادداشت مشتری"><input className="field" name="customerNote" /></Field>
					</div>

					<div className="flex flex-wrap gap-3">
						<button className="secondary-button inline-flex items-center gap-2" disabled={checking || submitting} type="submit"><CalendarClock size={16} />{checking ? "در حال محاسبه…" : "محاسبهٔ اولین زمان آزاد"}</button>
						{availability && !receipt && <button className="primary-button inline-flex items-center gap-2" disabled={checking || submitting} onClick={(event) => { const form = event.currentTarget.form; if (form) void submitBooking(form); }} type="button">{submitting ? "در حال ثبت…" : "تأیید و ثبت رزرو"}</button>}
					</div>
				</form>
			) : <p className="rounded-xl bg-white p-5 text-sm text-slate-500">خدمت فعال و قابل رزروی برای این سالن ثبت نشده است.</p>}

			{message && <p className={`rounded-xl px-4 py-3 text-sm ${message.error ? "bg-rose-50 text-rose-700" : "bg-emerald-50 text-emerald-700"}`} role="status">{message.text}</p>}
			{availability && <AvailabilitySummary availability={availability} currency={currency} staff={staff} confirmed={Boolean(receipt)} />}
			{receipt && <button className="text-sm font-semibold text-[#8d4b68] underline underline-offset-4" onClick={() => { setReceipt(undefined); setAvailability(undefined); setMessage(undefined); }} type="button">ثبت رزرو دیگری</button>}
		</div>
	);
}

function AvailabilitySummary({ availability, currency, staff, confirmed }: { availability: BookingAvailability; currency: string; staff: SalonStaff[]; confirmed: boolean }) {
	const totalServiceMinutes = availability.items.reduce((total, item) => total + item.durationMinutes, 0);
	return (
		<section className="rounded-2xl border border-rose-200 bg-white p-4 sm:p-5" aria-live="polite">
			<div className="flex items-start gap-3">
				<div className="grid size-10 shrink-0 place-items-center rounded-xl bg-rose-50 text-[#8d4b68]">{confirmed ? <CheckCircle2 size={20} /> : <Sparkles size={20} />}</div>
				<div className="min-w-0 flex-1">
					<h3 className="font-bold">{confirmed ? "رزرو ثبت‌شده" : "برآورد رزرو"}</h3>
					<p className="mt-1 text-sm text-slate-600">شروع {formatDateTime(availability.startsAt)} · پایان تقریبی {formatDateTime(availability.estimatedEndAt)}</p>
					<p className="mt-1 text-xs text-slate-500">مجموع زمان خدمات: {totalServiceMinutes} دقیقه · بازهٔ حضور: {elapsedMinutes(availability.startsAt, availability.estimatedEndAt)} دقیقه</p>
				</div>
			</div>
			<div className="my-4 grid gap-3 rounded-xl bg-slate-50 p-3 sm:grid-cols-3">
				<Summary label="هزینهٔ کل" value={money(availability.totalPrice, currency)} />
				<Summary label="پیش‌پرداخت" value={money(availability.depositAmountDue, currency)} />
				<Summary label="کد رزرو" value={confirmed && "bookingCode" in availability ? String(availability.bookingCode) : "پس از ثبت نمایش داده می‌شود"} />
			</div>
			<div className="space-y-2">
				{availability.items.map((item, index) => {
					const member = staff.find((person) => person.membershipId === item.staffMembershipId);
					return <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-100 px-3 py-2.5 text-sm" key={`${item.serviceId}-${index}`}>
						<div className="min-w-0"><p className="font-semibold">{index + 1}. {item.serviceName}</p><p className="mt-1 text-xs text-slate-500">{member ? member.publicName || member.fullName : "همکار سالن"} · {item.durationMinutes} دقیقه</p></div>
						<div className="text-left"><p className="font-semibold">{formatTime(item.startsAt)} تا {formatTime(item.endsAt)}</p><p className="mt-1 text-xs text-slate-500">{money(item.priceAmount, currency)}</p></div>
					</div>;
				})}
			</div>
			<p className="mt-3 flex items-center gap-2 text-xs leading-6 text-slate-500"><Clock3 size={14} />نوبت‌های ثبت‌شدهٔ قبلی و زمان هر خدمت در این برآورد لحاظ شده‌اند.</p>
		</section>
	);
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
	return <label className="grid gap-2 text-sm font-medium text-slate-700"><span>{label}</span>{children}</label>;
}

function Summary({ label, value }: { label: string; value: string }) {
	return <div><p className="text-xs text-slate-500">{label}</p><p className="mt-1 text-sm font-bold">{value}</p></div>;
}

function money(value: number, currency: string) {
	return `${new Intl.NumberFormat("fa-IR").format(value)} ${currency}`;
}

function formatDateTime(value: string) {
	return new Intl.DateTimeFormat("fa-IR", { weekday: "long", day: "numeric", month: "long", hour: "2-digit", minute: "2-digit" }).format(new Date(value));
}

function formatTime(value: string) {
	return new Intl.DateTimeFormat("fa-IR", { hour: "2-digit", minute: "2-digit" }).format(new Date(value));
}

function elapsedMinutes(startsAt: string, endsAt: string) {
	return Math.max(0, Math.round((new Date(endsAt).getTime() - new Date(startsAt).getTime()) / 60_000));
}

function formDataInSelectionOrder(form: HTMLFormElement, serviceIds: string[]) {
	const formData = new FormData(form);
	formData.delete("serviceIds");
	serviceIds.forEach((serviceId) => formData.append("serviceIds", serviceId));
	return formData;
}
