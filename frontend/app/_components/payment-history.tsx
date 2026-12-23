"use client";

import { useState } from "react";
import { History } from "lucide-react";

import { getBookingPaymentHistoryAction } from "@/app/actions";
import type { BookingPaymentHistory } from "@/src/api/backend-client";

type PaymentHistoryProps = { bookingId: string; currency: string };

export function PaymentHistory({ bookingId, currency }: PaymentHistoryProps) {
	const [history, setHistory] = useState<BookingPaymentHistory>();
	const [error, setError] = useState<string>();
	const [loading, setLoading] = useState(false);
	const [open, setOpen] = useState(false);

	async function load() {
		if (history) { setOpen((value) => !value); return; }
		setLoading(true);
		setError(undefined);
		const result = await getBookingPaymentHistoryAction(bookingId);
		if (result.error) setError(result.error);
		else { setHistory(result.data); setOpen(true); }
		setLoading(false);
	}

	return <div className="w-full">
		<button className="inline-flex items-center gap-2 text-sm font-semibold text-[#8d4b68] hover:underline" onClick={() => void load()} type="button"><History size={16} />{loading ? "در حال دریافت…" : open ? "بستن سوابق پرداخت" : "مشاهدهٔ سوابق پرداخت"}</button>
		{error && <p className="mt-3 rounded-lg bg-rose-50 p-3 text-sm text-rose-700" role="alert">{error}</p>}
		{open && history && <div className="mt-3 rounded-xl bg-slate-50 p-4">
			<div className="mb-3 flex flex-wrap gap-x-6 gap-y-2 text-sm"><span>کل بیعانه: <b>{money(history.depositAmountDue, currency)}</b></span><span>پرداخت‌شده: <b>{money(history.amountPaid, currency)}</b></span></div>
			{history.payments.length ? <div className="space-y-2">{history.payments.map((payment) => <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg bg-white px-3 py-2 text-xs" key={payment.paymentId}><span>{payment.paidAt ? formatDate(payment.paidAt) : "زمان ثبت نامشخص"} · {payment.method}{payment.reference ? ` · پیگیری ${payment.reference}` : ""}</span><b>{money(payment.amount, payment.currency)}</b></div>)}</div> : <p className="text-sm text-slate-500">پرداختی برای این نوبت ثبت نشده است.</p>}
		</div>}
	</div>;
}

function money(value: number, currency: string) { return `${new Intl.NumberFormat("fa-IR").format(value)} ${currency}`; }
function formatDate(value: string) { return new Intl.DateTimeFormat("fa-IR", { dateStyle: "medium", timeStyle: "short" }).format(new Date(value)); }
