"use client";

import { useState, type FormEvent } from "react";
import { CalendarClock, CheckCircle2, Clock3, Sparkles } from "lucide-react";

import { cancelPublicBookingAction, checkPublicBookingAvailabilityAction, createPublicBookingAction } from "@/app/actions";
import type { BookingAvailability, BookingReceipt, PublicSalonCatalog } from "@/src/api/backend-client";

type PublicBookingComposerProps = { catalog: PublicSalonCatalog };

export function PublicBookingComposer({ catalog }: PublicBookingComposerProps) {
	const [selected, setSelected] = useState<string[]>([]);
	const [availability, setAvailability] = useState<BookingAvailability | null>();
	const [receipt, setReceipt] = useState<BookingReceipt>();
	const [customerPhone, setCustomerPhone] = useState("");
	const [message, setMessage] = useState<{ text: string; error: boolean }>();
	const [busy, setBusy] = useState(false);

	function resetEstimate() {
		setAvailability(undefined);
		setReceipt(undefined);
		setMessage(undefined);
	}

	function orderedFormData(form: HTMLFormElement) {
		const data = new FormData(form);
		data.delete("serviceIds");
		selected.forEach((serviceId) => data.append("serviceIds", serviceId));
		return data;
	}

	async function check(event: FormEvent<HTMLFormElement>) {
		event.preventDefault();
		setBusy(true);
		setMessage(undefined);
		setReceipt(undefined);
		try {
			const result = await checkPublicBookingAvailabilityAction(orderedFormData(event.currentTarget));
			if (result.error) {
				setAvailability(undefined);
				setMessage({ text: result.error, error: true });
			} else if (!result.data) {
				setAvailability(null);
				setMessage({ text: "برای خدمات انتخاب‌شده فعلاً زمان آزادی پیدا نشد.", error: false });
			} else {
				setAvailability(result.data);
				setMessage({ text: "اولین زمان آزاد محاسبه شد.", error: false });
			}
		} catch {
			setMessage({ text: "بررسی زمان آزاد با خطا روبه‌رو شد. دوباره تلاش کنید.", error: true });
		} finally {
			setBusy(false);
		}
	}

	async function book(form: HTMLFormElement) {
		setBusy(true);
		setMessage(undefined);
		try {
			const formData = orderedFormData(form);
			const result = await createPublicBookingAction(formData);
			if (result.error) {
				setReceipt(undefined);
				setMessage({ text: result.error, error: true });
			} else if (result.data) {
				setCustomerPhone(String(formData.get("customerPhone") ?? ""));
				setReceipt(result.data);
				setAvailability(result.data);
				setMessage({ text: `رزرو با کد ${result.data.bookingCode} با موفقیت ثبت شد.`, error: false });
			}
		} catch {
			setMessage({ text: "ثبت رزرو انجام نشد. دوباره تلاش کنید.", error: true });
		} finally {
			setBusy(false);
		}
	}

	async function cancelBooking() {
		if (!receipt) return;
		setBusy(true);
		const result = await cancelPublicBookingAction({ bookingId: receipt.id, salonId: catalog.salon.id, bookingCode: receipt.bookingCode, customerPhone });
		if (result.error) setMessage({ text: result.error, error: true });
		else {
			setReceipt({ ...receipt, status: "Cancelled" });
			setMessage({ text: "درخواست لغو نوبت ثبت شد.", error: false });
		}
		setBusy(false);
	}

	return (
		<form className="space-y-5" onSubmit={check}>
			<input name="salonId" type="hidden" value={catalog.salon.id} />
			<section className="space-y-3">
				<div><h2 className="section-title">خدمات موردنظرت را انتخاب کن</h2><p className="mt-1 text-sm text-slate-500">چند خدمت را به ترتیب دلخواه انتخاب کن؛ زمان‌ها پشت‌سرهم محاسبه می‌شوند.</p></div>
				{catalog.services.length ? catalog.services.map((service) => {
					const optionName = `staff:${service.id}`;
					return <article className="rounded-2xl border border-slate-100 bg-white p-4" key={service.id}>
						<label className="flex cursor-pointer items-start gap-3"><input checked={selected.includes(service.id)} className="mt-1 accent-[#8d4b68]" name="serviceIds" onChange={(event) => { setSelected((current) => event.target.checked ? [...current, service.id] : current.filter((id) => id !== service.id)); resetEstimate(); }} type="checkbox" value={service.id} /><span><span className="block font-bold">{service.name}</span><span className="mt-1 block text-xs text-slate-500">{service.categoryName || "خدمات زیبایی"}{service.description ? ` · ${service.description}` : ""}</span></span></label>
						{selected.includes(service.id) && <div className="mt-4 grid gap-3 sm:grid-cols-[1fr_auto] sm:items-end"><label className="grid gap-2 text-xs font-medium text-slate-600"><span>انتخاب همکار</span><select className="field" name={optionName} onChange={resetEstimate}><option value="">اولین همکار آزاد</option>{service.staffOptions.map((option) => <option key={option.staffMembershipId} value={option.staffMembershipId}>{option.staffName} · {option.durationMinutes} دقیقه</option>)}</select></label><p className="text-sm font-bold text-[#8d4b68]">از {money(Math.min(...service.staffOptions.map((option) => option.priceAmount)), catalog.salon.currency)}</p></div>}
					</article>;
				}) : <div className="rounded-xl bg-amber-50 p-4 text-sm text-amber-900">این سالن فعلاً خدمات آنلاین فعالی ندارد.</div>}
			</section>

			<section className="rounded-2xl border border-rose-100 bg-[#fffafb] p-4 sm:p-5">
				<h3 className="mb-4 font-bold">اطلاعات تماس برای ثبت رزرو</h3>
				<div className="grid gap-3 sm:grid-cols-2"><Field label="نام و نام خانوادگی"><input className="field" autoComplete="name" name="customerName" required /></Field><Field label="شمارهٔ همراه"><input className="field text-left" autoComplete="tel" dir="ltr" name="customerPhone" required /></Field><Field label="ایمیل (اختیاری)"><input className="field text-left" autoComplete="email" dir="ltr" name="customerEmail" type="email" /></Field><Field label="توضیحات (اختیاری)"><input className="field" name="customerNote" placeholder="توضیحی برای سالن دارید؟" /></Field></div>
			</section>

			<div className="flex flex-wrap gap-3"><button className="secondary-button inline-flex items-center gap-2" disabled={busy || !selected.length} type="submit"><CalendarClock size={16} />{busy ? "در حال بررسی…" : "محاسبهٔ زمان و هزینه"}</button>{availability && !receipt && <button className="primary-button" disabled={busy} onClick={(event) => { const form = event.currentTarget.form; if (form) void book(form); }} type="button">{busy ? "در حال ثبت…" : "تأیید و ثبت نوبت"}</button>}</div>
			{message && <p className={`rounded-xl px-4 py-3 text-sm ${message.error ? "bg-rose-50 text-rose-700" : "bg-emerald-50 text-emerald-700"}`} role={message.error ? "alert" : "status"}>{message.text}</p>}
			{availability && <AvailabilityCard availability={availability} currency={catalog.salon.currency} confirmed={Boolean(receipt)} />}
			{receipt?.paymentDueAt && <p className="rounded-xl bg-amber-50 p-4 text-sm leading-6 text-amber-900">برای قطعی‌ماندن نوبت، پیش‌پرداخت را تا {formatDateTime(receipt.paymentDueAt, catalog.salon.timezone)} پرداخت و با سالن هماهنگ کنید.</p>}
			{receipt && receipt.status.toLowerCase() !== "cancelled" && catalog.bookingInfo.allowCustomerCancellation && <button className="danger-button" disabled={busy} onClick={() => void cancelBooking()} type="button">{busy ? "در حال لغو…" : "لغو این نوبت"}</button>}
			{receipt?.status.toLowerCase() === "cancelled" && <p className="rounded-xl bg-slate-100 p-3 text-center text-sm text-slate-600">این نوبت لغو شده است.</p>}
			{receipt && <a className="inline-flex text-sm font-bold text-[#8d4b68] underline underline-offset-4" href="/salons">بازگشت به فهرست سالن‌ها</a>}
			<p className="text-xs leading-6 text-slate-500">سامانه اولین زمان آزاد را با درنظرگرفتن برنامهٔ کاری همکاران، نوبت‌های قبلی و مدت همهٔ خدمات محاسبه می‌کند. انتخاب ساعت دلخواه در حال حاضر پشتیبانی نمی‌شود.</p>
		</form>
	);
}

function AvailabilityCard({ availability, currency, confirmed }: { availability: BookingAvailability; currency: string; confirmed: boolean }) {
	return <section className="rounded-2xl border border-rose-200 bg-white p-4 sm:p-5" aria-live="polite">
		<div className="flex items-center gap-3"><div className="grid size-10 place-items-center rounded-xl bg-rose-50 text-[#8d4b68]">{confirmed ? <CheckCircle2 size={20} /> : <Sparkles size={20} />}</div><div><h3 className="font-bold">{confirmed ? "نوبت شما ثبت شد" : "خلاصهٔ نوبت"}</h3><p className="mt-1 text-sm text-slate-600">{formatDateTime(availability.startsAt)} تا {formatDateTime(availability.estimatedEndAt)}</p></div></div>
		<div className="my-4 grid gap-3 rounded-xl bg-slate-50 p-3 sm:grid-cols-3"><Summary label="هزینهٔ کل" value={money(availability.totalPrice, currency)} /><Summary label="پیش‌پرداخت لازم" value={money(availability.depositAmountDue, currency)} /><Summary label="مجموع زمان خدمات" value={`${availability.items.reduce((sum, item) => sum + item.durationMinutes, 0)} دقیقه`} /></div>
		<div className="space-y-2">{availability.items.map((item, index) => <div className="flex items-center justify-between gap-3 rounded-xl border border-slate-100 px-3 py-2.5 text-sm" key={`${item.serviceId}-${index}`}><div><p className="font-semibold">{item.serviceName}</p><p className="mt-1 text-xs text-slate-500">{item.durationMinutes} دقیقه</p></div><div className="text-left"><p>{formatTime(item.startsAt)}–{formatTime(item.endsAt)}</p><p className="mt-1 text-xs text-slate-500">{money(item.priceAmount, currency)}</p></div></div>)}</div>
		{confirmed && "bookingCode" in availability && typeof availability.bookingCode === "string" && <p className="mt-4 rounded-lg bg-emerald-50 p-3 text-center font-bold text-emerald-800">کد پیگیری: <bdi dir="ltr">{availability.bookingCode}</bdi></p>}
		<p className="mt-3 flex items-center gap-2 text-xs text-slate-500"><Clock3 size={14} />زمان پایان با جمع زمان خدمات و فاصله‌های بین نوبت‌ها محاسبه شده است.</p>
	</section>;
}

function Field({ label, children }: { label: string; children: React.ReactNode }) { return <label className="grid gap-2 text-sm font-medium text-slate-700"><span>{label}</span>{children}</label>; }
function Summary({ label, value }: { label: string; value: string }) { return <div><p className="text-xs text-slate-500">{label}</p><p className="mt-1 text-sm font-bold">{value}</p></div>; }
function money(value: number, currency: string) { return `${new Intl.NumberFormat("fa-IR").format(value)} ${currency}`; }
function formatTime(value: string) { return new Intl.DateTimeFormat("fa-IR", { hour: "2-digit", minute: "2-digit" }).format(new Date(value)); }
function formatDateTime(value: string, timezone?: string) { return new Intl.DateTimeFormat("fa-IR", { weekday: "long", day: "numeric", month: "long", hour: "2-digit", minute: "2-digit", timeZone: timezone }).format(new Date(value)); }
