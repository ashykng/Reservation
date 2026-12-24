"use client";

import { useState } from "react";
import Link from "next/link";
import {
	CalendarDays,
	ChevronLeft,
	Clock3,
	CreditCard,
	Flower2,
	LayoutDashboard,
	LogOut,
	Plus,
	Scissors,
	Settings2,
	UsersRound,
} from "lucide-react";

import {
	addSalonStaffAction,
	cancelBookingAction,
	createClosureAction,
	deleteClosureAction,
	createSalonServiceAction,
	createTimeOffAction,
	deleteTimeOffAction,
	registerPaymentAction,
	updateSalonAction,
	updateSalonServiceAction,
	updateStaffAction,
} from "@/app/actions";
import { ActionForm } from "@/app/_components/action-form";
import { BookingComposer } from "@/app/_components/booking-composer";
import { PaymentHistory } from "@/app/_components/payment-history";
import { ProvinceCityFields } from "@/app/_components/reference-fields";
import { signOut } from "@/app/(auth)/actions";
import type { BusinessHour, Province, SalonCalendarBooking, SalonClosure, SalonService, SalonSetup, SalonStaff, StaffTimeOff, WeekdayOption } from "@/src/api/types";

type DashboardProps = {
	setup: SalonSetup;
	appointments: SalonCalendarBooking[];
	closures: SalonClosure[];
	timeOff: StaffTimeOff[];
	provinces: Province[];
	weekdays: WeekdayOption[];
};

const navigation = [
	{ id: "overview", label: "نمای کلی", icon: LayoutDashboard },
	{ id: "appointments", label: "نوبت‌ها", icon: CalendarDays },
	{ id: "services", label: "خدمات", icon: Scissors },
	{ id: "team", label: "پرسنل", icon: UsersRound },
	{ id: "schedule", label: "برنامه‌ریزی", icon: Clock3 },
	{ id: "settings", label: "تنظیمات سالن", icon: Settings2 },
] as const;

type SectionId = (typeof navigation)[number]["id"];

export function SalonDashboard({ setup, appointments, closures, timeOff, provinces, weekdays }: DashboardProps) {
	const [section, setSection] = useState<SectionId>("overview");
	const activeAppointments = appointments.filter((appointment) => appointment.status.toLowerCase() === "confirmed");
	const upcoming = activeAppointments.filter((appointment) => new Date(appointment.startsAt).getTime() >= Date.now());
	const todayCount = upcoming.filter((appointment) => dateKey(appointment.startsAt, setup.salon.timezone) === dateKey(new Date().toISOString(), setup.salon.timezone)).length;

	return (
		<div className="min-h-screen bg-[#faf7f8] text-slate-800" dir="rtl">
			<div className="mx-auto flex min-h-screen max-w-[1600px]">
				<aside className="hidden w-64 shrink-0 border-l border-rose-100 bg-white px-5 py-7 lg:flex lg:flex-col">
					<Brand />
					<div className="mt-10 rounded-2xl bg-[#fbf2f6] p-4">
						<p className="text-xs text-slate-500">پنل مدیریت</p>
						<p className="mt-1 truncate font-bold text-[#79435c]">{setup.salon.name}</p>
						<p className="mt-1 truncate text-xs text-slate-500">{setup.salon.city || setup.salon.slug}</p>
					</div>
					<nav className="mt-8 space-y-1">
						{navigation.map((item) => {
							const Icon = item.icon;
							return <button className={`nav-item ${section === item.id ? "nav-item-active" : ""}`} key={item.id} onClick={() => setSection(item.id)} type="button"><Icon size={18} /><span>{item.label}</span>{section === item.id && <ChevronLeft className="mr-auto" size={16} />}</button>;
						})}
					</nav>
					<div className="mt-auto rounded-2xl bg-[#fbf2f6] p-4 text-sm leading-7 text-slate-600">
						<p className="font-bold text-[#79435c]">یادآوری</p>
						<p>زمان‌های نوبت بر اساس منطقهٔ زمانی سالن ثبت می‌شوند.</p>
					</div>
				</aside>
				<main className="min-w-0 flex-1 px-4 py-5 sm:px-7 lg:px-10 lg:py-8">
					<header className="mb-7 flex flex-wrap items-center justify-between gap-4">
						<div className="flex items-center gap-3 lg:hidden"><Brand compact /></div>
						<div className="hidden lg:block">
							<p className="text-sm text-slate-500">{formatDate(new Date().toISOString(), setup.salon.timezone)}</p>
							<h1 className="mt-1 text-2xl font-bold">{sectionTitle(section)}</h1>
						</div>
						<div className="flex items-center gap-3">
							<span className="hidden rounded-full bg-white px-4 py-2 text-sm text-slate-600 shadow-sm sm:inline-flex">{setup.salon.name}</span>
							<Link className="hidden rounded-xl border border-rose-100 bg-white px-3 py-2.5 text-sm text-[#8d4b68] hover:bg-rose-50 sm:inline-flex" href="/my-schedule">برنامهٔ من</Link>
							<form action={signOut}><button className="flex items-center gap-2 rounded-xl border border-rose-100 bg-white px-3 py-2.5 text-sm text-slate-600 hover:bg-rose-50" type="submit"><LogOut size={16} /><span className="hidden sm:inline">خروج</span></button></form>
						</div>
					</header>
					<div className="mb-5 flex gap-2 overflow-x-auto pb-2 lg:hidden">
						{navigation.map((item) => { const Icon = item.icon; return <button className={`nav-chip ${section === item.id ? "nav-chip-active" : ""}`} key={item.id} onClick={() => setSection(item.id)} type="button"><Icon size={16} />{item.label}</button>; })}
					</div>
					<div className="mb-6 lg:hidden"><h1 className="text-2xl font-bold">{sectionTitle(section)}</h1><p className="mt-1 text-sm text-slate-500">{formatDate(new Date().toISOString(), setup.salon.timezone)}</p></div>
					{section === "overview" && <Overview setup={setup} appointments={activeAppointments} closures={closures} todayCount={todayCount} onNavigate={setSection} />}
					{section === "appointments" && <Appointments setup={setup} appointments={appointments} />}
					{section === "services" && <Services setup={setup} />}
					{section === "team" && <Team setup={setup} weekdays={weekdays} />}
					{section === "schedule" && <Schedule setup={setup} closures={closures} timeOff={timeOff} />}
					{section === "settings" && <Settings setup={setup} provinces={provinces} weekdays={weekdays} />}
				</main>
			</div>
		</div>
	);
}

function Overview({ setup, appointments, closures, todayCount, onNavigate }: {
	setup: SalonSetup;
	appointments: SalonCalendarBooking[];
	closures: SalonClosure[];
	todayCount: number;
	onNavigate: (section: SectionId) => void;
}) {
	const next = appointments.filter((item) => new Date(item.startsAt).getTime() >= Date.now()).slice(0, 4);
	return <div className="space-y-6">
		<section className="relative overflow-hidden rounded-[2rem] bg-gradient-to-l from-[#8d4b68] to-[#a96380] p-7 text-white md:p-9">
			<div className="relative z-10 max-w-2xl">
				<p className="text-sm text-rose-100">به پنل مدیریت خوش آمدید</p>
				<h2 className="mt-2 text-3xl font-bold">سلامتِ برنامه، زیباییِ روز شما</h2>
				<p className="mt-3 max-w-xl leading-7 text-rose-50/90">نوبت‌ها و همکاران {setup.salon.name} را از یک جا مدیریت کنید. برای افزودن رزرو جدید، خدمات موردنظر و مشخصات مشتری را ثبت کنید.</p>
				<button className="mt-6 inline-flex items-center gap-2 rounded-xl bg-white px-5 py-3 text-sm font-bold text-[#8d4b68] hover:bg-rose-50" onClick={() => onNavigate("appointments")} type="button"><Plus size={17} />ثبت نوبت جدید</button>
			</div>
			<div className="pointer-events-none absolute -left-8 -top-16 size-64 rounded-full border-[35px] border-white/10" />
			<div className="pointer-events-none absolute -left-20 -bottom-36 size-72 rounded-full border-[35px] border-white/10" />
		</section>
		<div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
			<Stat icon={<CalendarDays size={20} />} label="نوبت‌های امروز" value={todayCount} tint="rose" />
			<Stat icon={<Clock3 size={20} />} label="نوبت‌های آینده" value={appointments.filter((item) => new Date(item.startsAt).getTime() >= Date.now()).length} tint="violet" />
			<Stat icon={<Scissors size={20} />} label="خدمات فعال" value={setup.services.filter((service) => service.isActive).length} tint="amber" />
			<Stat icon={<UsersRound size={20} />} label="همکاران فعال" value={setup.staff.filter((staff) => staff.isActive).length} tint="teal" />
		</div>
		<div className="grid gap-6 xl:grid-cols-[1.4fr_.8fr]">
			<section className="panel-card">
				<div className="mb-5 flex items-center justify-between"><div><h3 className="section-title">نوبت‌های پیش‌رو</h3><p className="mt-1 text-sm text-slate-500">برنامهٔ ۳۰ روز آینده</p></div><button className="text-sm font-semibold text-[#8d4b68]" onClick={() => onNavigate("appointments")} type="button">مشاهدهٔ همه</button></div>
				{next.length ? <div className="space-y-3">{next.map((item) => <AppointmentSummary appointment={item} timezone={setup.salon.timezone} key={item.bookingId} />)}</div> : <EmptyState title="نوبت پیش‌رو ندارید" text="با ثبت نوبت جدید، برنامهٔ روزهای آینده را تکمیل کنید." />}
			</section>
			<section className="panel-card">
				<h3 className="section-title">وضعیت سالن</h3>
				<div className="mt-5 space-y-4">
					<InfoRow label="وضعیت سالن" value={setup.salon.isActive ? "فعال" : "غیرفعال"} good={setup.salon.isActive} />
					<InfoRow label="رزرو آنلاین" value={setup.bookingSettings.allowOnlineBooking ? "فعال" : "غیرفعال"} good={setup.bookingSettings.allowOnlineBooking} />
					<InfoRow label="لغو توسط مشتری" value={setup.bookingSettings.allowCustomerCancellation ? "مجاز" : "غیرفعال"} good={setup.bookingSettings.allowCustomerCancellation} />
					<InfoRow label="تعطیلی‌های ثبت‌شده" value={String(closures.length)} />
				</div>
				<div className="mt-6 rounded-xl bg-[#fbf2f6] p-4 text-sm leading-6 text-slate-600">برای تغییر جزئیات سالن، ساعات کاری یا شرایط رزرو به بخش تنظیمات سالن بروید.</div>
			</section>
		</div>
	</div>;
}

function Appointments({ setup, appointments }: { setup: SalonSetup; appointments: SalonCalendarBooking[] }) {
	const [showNew, setShowNew] = useState(false);
	const sorted = [...appointments].sort((a, b) => a.startsAt.localeCompare(b.startsAt));
	return <div className="space-y-6">
		<section className="panel-card">
			<div className="mb-5 flex flex-wrap items-center justify-between gap-3"><div><h2 className="section-title">تقویم نوبت‌ها</h2><p className="mt-1 text-sm text-slate-500">رزروهای تأییدشده در ۳۰ روز آینده</p></div><button className="primary-button inline-flex items-center gap-2" onClick={() => setShowNew((value) => !value)} type="button"><Plus size={17} />{showNew ? "بستن فرم" : "رزرو جدید"}</button></div>
			{showNew && <div className="mb-6 rounded-2xl border border-rose-100 bg-rose-50/50 p-5"><h3 className="mb-4 font-bold">ثبت رزرو برای مشتری</h3><BookingComposer currency={setup.bookingSettings.currency} services={setup.services} staff={setup.staff} /></div>}
			{sorted.length ? <div className="space-y-3">{sorted.map((appointment) => <AppointmentCard appointment={appointment} currency={setup.bookingSettings.currency} timezone={setup.salon.timezone} key={appointment.bookingId} />)}</div> : <EmptyState title="نوبتی در بازهٔ فعلی نیست" text="تقویم، رزروهای تأییدشدهٔ ماه آینده را نمایش می‌دهد." />}
		</section>
	</div>;
}

function Services({ setup }: { setup: SalonSetup }) {
	const bookableStaff = setup.staff.filter((staff) => staff.isActive && staff.isBookable);
	return <div className="grid gap-6 xl:grid-cols-[1fr_.85fr]">
		<section className="panel-card"><div className="mb-5 flex items-center justify-between"><div><h2 className="section-title">خدمات سالن</h2><p className="mt-1 text-sm text-slate-500">قیمت، زمان و همکاران ارائه‌دهنده</p></div><span className="rounded-full bg-rose-50 px-3 py-1 text-sm text-[#8d4b68]">{setup.services.length} خدمت</span></div>
			{setup.services.length ? (
				<div className="space-y-3">
					{setup.services.map((service) => <ServiceEditor key={service.id} service={service} staff={bookableStaff} currency={setup.bookingSettings.currency} />)}
				</div>
			) : <EmptyState title="فهرست خدمات خالی است" text="بعد از افزودن پرسنل، خدمات قابل رزرو را تعریف کنید." />}
		</section>
		<section className="panel-card"><h2 className="section-title">افزودن خدمت</h2><p className="mb-5 mt-1 text-sm leading-6 text-slate-500">برای هر خدمت دست‌کم یک همکار فعال و قابل رزرو لازم است.</p>
			{bookableStaff.length ? <ActionForm action={createSalonServiceAction} resetOnSuccess className="space-y-4"><Field label="نام خدمت"><input className="field" name="name" placeholder="مثلاً کوتاهی مو" required /></Field><Field label="دسته‌بندی"><input className="field" name="categoryName" placeholder="مو، ناخن، پوست..." /></Field><Field label="توضیحات"><textarea className="field min-h-20" name="description" /></Field><div className="grid grid-cols-2 gap-3"><Field label="مدت (دقیقه)"><input className="field text-left" defaultValue="60" dir="ltr" min="1" name="durationMinutes" required type="number" /></Field><Field label={`قیمت (${setup.bookingSettings.currency})`}><input className="field text-left" dir="ltr" min="0" name="priceAmount" required type="number" /></Field><Field label="بیعانهٔ خدمت"><input className="field text-left" dir="ltr" min="0" name="serviceDeposit" type="number" /></Field><Field label="بافر قبل (دقیقه)"><input className="field text-left" defaultValue="0" dir="ltr" min="0" name="bufferBeforeMinutes" type="number" /></Field><Field label="بافر بعد (دقیقه)"><input className="field text-left" defaultValue="0" dir="ltr" min="0" name="bufferAfterMinutes" type="number" /></Field></div><Field label="همکاران ارائه‌دهنده"><div className="space-y-2">{bookableStaff.map((staff) => <label className="flex items-center gap-2 rounded-xl bg-slate-50 px-3 py-2 text-sm" key={staff.membershipId}><input className="accent-[#8d4b68]" name="staffMembershipIds" type="checkbox" value={staff.membershipId} />{staff.publicName || staff.fullName}</label>)}</div></Field><button className="primary-button w-full" type="submit">افزودن خدمت</button></ActionForm> : <EmptyState title="ابتدا همکار اضافه کنید" text="بک‌اند برای هر خدمت، یک ارائه‌دهندهٔ فعال و قابل رزرو لازم دارد." />}
		</section>
	</div>;
}

function ServiceEditor({ service, staff, currency }: { service: SalonService; staff: SalonStaff[]; currency: string }) {
	const assignedIds = new Set(service.staffServices.map((assignment) => assignment.staffMembershipId));
	return <div className="rounded-2xl border border-slate-100 p-4">
		<div className="mb-3 flex items-center justify-between gap-3"><div><h3 className="font-bold">{service.name}</h3><p className="mt-1 text-xs text-slate-500">{service.categoryName || "بدون دسته‌بندی"}</p></div><span className={`rounded-full px-2 py-1 text-[11px] ${service.isActive ? "bg-emerald-50 text-emerald-700" : "bg-slate-100 text-slate-500"}`}>{service.isActive ? "فعال" : "غیرفعال"}</span></div>
		<ActionForm action={updateSalonServiceAction} className="space-y-3"><input name="serviceId" type="hidden" value={service.id} /><div className="grid gap-3 sm:grid-cols-2"><Field label="نام خدمت"><input className="field" defaultValue={service.name} name="name" required /></Field><Field label="دسته‌بندی"><input className="field" defaultValue={service.categoryName ?? ""} name="categoryName" /></Field><Field label="توضیحات"><input className="field" defaultValue={service.description ?? ""} name="description" /></Field><Field label="بیعانهٔ خدمت"><input className="field text-left" defaultValue={service.depositValue ?? ""} dir="ltr" min="0" name="serviceDeposit" type="number" /></Field><Field label="مدت (دقیقه)"><input className="field text-left" defaultValue={service.defaultDurationMinutes} dir="ltr" min="1" name="durationMinutes" required type="number" /></Field><Field label={`قیمت هر همکار (${currency})`}><input className="field text-left" defaultValue={service.defaultPriceAmount} dir="ltr" min="0" name="priceAmount" required type="number" /></Field><Field label="بافر قبل (دقیقه)"><input className="field text-left" defaultValue={service.staffServices[0]?.bufferBeforeMinutes ?? 0} dir="ltr" min="0" name="bufferBeforeMinutes" type="number" /></Field><Field label="بافر بعد (دقیقه)"><input className="field text-left" defaultValue={service.staffServices[0]?.bufferAfterMinutes ?? 0} dir="ltr" min="0" name="bufferAfterMinutes" type="number" /></Field></div>
			<Field label="ارائه‌دهندگان"><div className="flex flex-wrap gap-2">{staff.map((member) => <label className="flex items-center gap-2 rounded-full bg-slate-50 px-3 py-2 text-xs" key={member.membershipId}><input className="accent-[#8d4b68]" defaultChecked={assignedIds.has(member.membershipId)} name="staffMembershipIds" type="checkbox" value={member.membershipId} />{member.publicName || member.fullName}</label>)}</div></Field>
			<div className="flex flex-wrap items-center justify-between gap-3"><Toggle label="خدمت فعال" name="isActive" checked={service.isActive} /><span className="text-xs text-slate-400">ذخیره، مدت/قیمت یکسانی را برای همکاران انتخاب‌شده اعمال می‌کند.</span><button className="secondary-button" type="submit">ذخیرهٔ خدمت</button></div>
		</ActionForm>
	</div>;
}

function Team({ setup, weekdays }: { setup: SalonSetup; weekdays: WeekdayOption[] }) {
	return <div className="grid gap-6 xl:grid-cols-[1fr_.85fr]">
		<section className="panel-card"><div className="mb-5 flex items-center justify-between"><div><h2 className="section-title">تیم سالن</h2><p className="mt-1 text-sm text-slate-500">مدیریت پروفایل و امکان پذیرش نوبت</p></div><span className="rounded-full bg-rose-50 px-3 py-1 text-sm text-[#8d4b68]">{setup.staff.length} نفر</span></div>
			{setup.staff.length ? <div className="space-y-4">{setup.staff.map((staff) => <div className="rounded-2xl border border-slate-100 p-4" key={staff.membershipId}><div className="mb-4 flex items-center gap-3"><div className="grid size-11 place-items-center rounded-full bg-rose-100 font-bold text-[#8d4b68]">{(staff.publicName || staff.fullName).slice(0, 1)}</div><div className="min-w-0 flex-1"><h3 className="font-bold">{staff.publicName || staff.fullName}</h3><p className="truncate text-xs text-slate-500">{staff.position || "همکار سالن"} · {staff.email || "بدون ایمیل"}</p></div><span className={`rounded-full px-2 py-1 text-xs ${staff.isActive ? "bg-emerald-50 text-emerald-700" : "bg-slate-100 text-slate-500"}`}>{staff.isActive ? "فعال" : "غیرفعال"}</span></div>
					<ActionForm action={updateStaffAction} className="grid gap-3 sm:grid-cols-[1fr_1.5fr_auto] sm:items-end"><input name="staffMembershipId" type="hidden" value={staff.membershipId} /><Field label="نام نمایشی"><input className="field" defaultValue={staff.publicName ?? ""} name="publicName" /></Field><Field label="معرفی کوتاه"><input className="field" defaultValue={staff.biography ?? ""} name="biography" /></Field><div className="flex flex-wrap gap-3 text-xs"><Toggle label="فعال" name="isActive" checked={staff.isActive} /><Toggle label="قابل رزرو" name="isBookable" checked={staff.isBookable} /><Toggle label="رزرو آنلاین" name="acceptsOnline" checked={staff.acceptsOnline} /><button className="secondary-button" type="submit">ذخیره</button></div></ActionForm>
					<p className="mt-3 text-xs text-slate-400">ساعات کاری: {staff.workingHours.length ? staff.workingHours.map((hour) => `${weekdayLabel(hour.weekday, weekdays)} ${hour.startsAt.slice(0, 5)}–${hour.endsAt.slice(0, 5)}`).join("، ") : "ثبت نشده"}</p>
				</div>)}</div> : <EmptyState title="هنوز همکاری اضافه نشده" text="برای اضافه‌کردن همکار، حساب کاربری او باید از قبل ساخته شده باشد." />}
		</section>
		<section className="panel-card"><h2 className="section-title">دعوت همکار به سالن</h2><p className="mb-5 mt-1 text-sm leading-6 text-slate-500">همکار باید قبلاً با همین ایمیل در سامانه ثبت‌نام کرده باشد.</p>
			<ActionForm action={addSalonStaffAction} resetOnSuccess className="space-y-4"><div className="grid gap-3 sm:grid-cols-2"><Field label="نام و نام خانوادگی"><input className="field" name="fullName" required /></Field><Field label="ایمیل حساب کاربری"><input className="field text-left" dir="ltr" name="email" required type="email" /></Field><Field label="شمارهٔ تماس"><input className="field text-left" dir="ltr" name="phone" /></Field><Field label="عنوان شغلی"><input className="field" name="positionName" placeholder="آرایشگر، ناخن‌کار..." required /></Field><Field label="نام نمایشی"><input className="field" name="publicName" /></Field><Field label="معرفی کوتاه"><input className="field" name="biography" /></Field></div><div className="flex flex-wrap gap-3 text-sm"><Toggle label="دسترسی مدیریت" name="canManage" /><span className="text-xs leading-6 text-slate-500">همکار به‌صورت پیش‌فرض قابل رزرو آنلاین است.</span></div><div className="grid gap-3 sm:grid-cols-2"><Field label="شروع ساعت کاری"><input className="field text-left" defaultValue="09:00" dir="ltr" name="startsAt" required type="time" /></Field><Field label="پایان ساعت کاری"><input className="field text-left" defaultValue="18:00" dir="ltr" name="endsAt" required type="time" /></Field></div><Field label="روزهای کاری"><WeekdayChecks name="workingDays" weekdays={weekdays} /></Field><button className="primary-button w-full" type="submit">افزودن به تیم</button></ActionForm>
		</section>
	</div>;
}

function Schedule({ setup, closures, timeOff }: { setup: SalonSetup; closures: SalonClosure[]; timeOff: StaffTimeOff[] }) {
	return <div className="grid gap-6 xl:grid-cols-[1fr_.85fr]">
		<section className="panel-card"><div className="mb-5"><h2 className="section-title">روزهای تعطیل سالن</h2><p className="mt-1 text-sm text-slate-500">تعطیلی‌هایی که روی زمان‌بندی رزرو اثر می‌گذارند</p></div>{closures.length ? <div className="space-y-3">{closures.map((closure) => <div className="flex flex-wrap items-center justify-between gap-4 rounded-xl bg-slate-50 p-4" key={closure.id}><div><p className="font-semibold">{formatDate(closure.startsAt, setup.salon.timezone)}</p><p className="mt-1 text-sm text-slate-500">{formatTime(closure.startsAt, setup.salon.timezone)} تا {formatTime(closure.endsAt, setup.salon.timezone)}{closure.reason ? ` · ${closure.reason}` : ""}</p></div><ActionForm action={deleteClosureAction}><input name="closureId" type="hidden" value={closure.id} /><button className="danger-button" type="submit">حذف تعطیلی</button></ActionForm></div>)}</div> : <EmptyState title="تعطیلی ثبت نشده" text="در صورت نیاز، برای بستن بازه‌ای از تقویم تعطیلی اضافه کنید." />}</section>
		<section className="space-y-6"><div className="panel-card"><h2 className="section-title">ثبت تعطیلی سالن</h2><p className="mb-5 mt-1 text-sm leading-6 text-slate-500">بازهٔ زمانی را به وقت محلی مرورگر وارد کنید؛ در سرور به UTC تبدیل می‌شود. اگر با نوبت تأییدشده تداخل داشته باشد، بک‌اند آن را نمی‌پذیرد.</p><ActionForm action={createClosureAction} resetOnSuccess className="space-y-4"><Field label="شروع"><input className="field text-left" dir="ltr" name="startsAt" required type="datetime-local" /></Field><Field label="پایان"><input className="field text-left" dir="ltr" name="endsAt" required type="datetime-local" /></Field><Field label="دلیل"><input className="field" name="reason" /></Field><button className="primary-button w-full" type="submit">ثبت تعطیلی</button></ActionForm></div>
			<div className="panel-card"><h2 className="section-title">مرخصی پرسنل</h2><p className="mb-5 mt-1 text-sm text-slate-500">برای همکار، بازهٔ عدم حضور ثبت کنید.</p>{setup.staff.length ? <ActionForm action={createTimeOffAction} resetOnSuccess className="space-y-4"><Field label="انتخاب همکار"><select className="field" name="staffMembershipId" required>{setup.staff.map((staff) => <option key={staff.membershipId} value={staff.membershipId}>{staff.publicName || staff.fullName}</option>)}</select></Field><Field label="شروع"><input className="field text-left" dir="ltr" name="startsAt" required type="datetime-local" /></Field><Field label="پایان"><input className="field text-left" dir="ltr" name="endsAt" required type="datetime-local" /></Field><Field label="دلیل"><input className="field" name="reason" /></Field><button className="secondary-button w-full" type="submit">ثبت مرخصی</button></ActionForm> : <EmptyState title="همکاری ثبت نشده" text="برای ثبت مرخصی، ابتدا عضو تیم اضافه کنید." />}</div>
			<div className="panel-card"><h2 className="section-title">مرخصی‌های ثبت‌شده</h2><p className="mb-4 mt-1 text-sm text-slate-500">مرخصی‌هایی که هنوز روی برنامهٔ آینده اثر می‌گذارند.</p>{timeOff.length ? <div className="space-y-3">{timeOff.map((item) => { const staff = setup.staff.find((member) => member.membershipId === item.staffMembershipId); return <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-slate-50 p-3" key={item.id}><div><p className="font-semibold">{staff?.publicName || staff?.fullName || "همکار سالن"}</p><p className="mt-1 text-xs text-slate-500">{formatDate(item.startsAt, setup.salon.timezone)} · {formatTime(item.startsAt, setup.salon.timezone)} تا {formatTime(item.endsAt, setup.salon.timezone)}{item.reason ? ` · ${item.reason}` : ""}</p></div><ActionForm action={deleteTimeOffAction}><input name="staffMembershipId" type="hidden" value={item.staffMembershipId} /><input name="timeOffId" type="hidden" value={item.id} /><button className="danger-button" type="submit">حذف</button></ActionForm></div>; })}</div> : <EmptyState title="مرخصی فعالی ثبت نشده" text="مرخصی‌های پرسنل را از فرم بالا اضافه کنید." />}</div>
		</section>
	</div>;
}

function Settings({ setup, provinces, weekdays }: { setup: SalonSetup; provinces: Province[]; weekdays: WeekdayOption[] }) {
	const { salon, bookingSettings } = setup;
	const [businessHours, setBusinessHours] = useState(setup.businessHours);
	return <div className="grid gap-6 xl:grid-cols-[1fr_.65fr]">
		<section className="panel-card"><h2 className="section-title">مشخصات و سیاست‌های رزرو</h2><p className="mb-6 mt-1 text-sm text-slate-500">این موارد روی زمان‌بندی و نمایش اطلاعات سالن تأثیر می‌گذارند.</p>
			<ActionForm action={updateSalonAction} className="space-y-5"><input name="businessHours" type="hidden" value={JSON.stringify(businessHours)} /><div className="grid gap-4 sm:grid-cols-2"><Field label="نام سالن"><input className="field" defaultValue={salon.name} name="name" required /></Field><Field label="شناسهٔ کوتاه"><input className="field text-left" defaultValue={salon.slug} dir="ltr" name="slug" required /></Field><ProvinceCityFields initialCity={salon.city} provinces={provinces} /><Field label="تلفن"><input className="field text-left" defaultValue={salon.phone ?? ""} dir="ltr" name="phone" /></Field><Field label="ایمیل"><input className="field text-left" defaultValue={salon.email ?? ""} dir="ltr" name="email" type="email" /></Field><Field label="منطقهٔ زمانی"><input className="field text-left" defaultValue={salon.timezone} dir="ltr" name="timezone" required /></Field><Field label="نشانی"><input className="field" defaultValue={salon.address ?? ""} name="address" /></Field><Field label="کد کشور"><input className="field text-left" defaultValue={salon.countryCode ?? ""} dir="ltr" maxLength={2} name="countryCode" /></Field><Field label="کد پستی"><input className="field text-left" defaultValue={salon.postalCode ?? ""} dir="ltr" name="postalCode" /></Field><Field label="واحد پول"><input className="field text-left" defaultValue={bookingSettings.currency} dir="ltr" maxLength={3} name="currency" required /></Field></div>
				<div className="rounded-2xl bg-slate-50 p-4"><h3 className="mb-3 font-semibold">ساعات کاری سالن</h3><BusinessHoursEditor hours={businessHours} onChange={setBusinessHours} weekdays={weekdays} /></div>
				<div className="grid gap-4 sm:grid-cols-2"><Field label="بیعانهٔ پیش‌فرض"><input className="field text-left" defaultValue={bookingSettings.depositValue} dir="ltr" min="0" name="depositValue" type="number" /></Field><Field label="حداکثر روز رزرو آینده"><input className="field text-left" defaultValue={bookingSettings.maxAdvanceDays} dir="ltr" min="1" name="maxAdvanceDays" type="number" /></Field><Field label="حداقل زمان قبل از نوبت (دقیقه)"><input className="field text-left" defaultValue={bookingSettings.minAdvanceMinutes} dir="ltr" min="0" name="minAdvanceMinutes" type="number" /></Field><Field label="مهلت لغو قبل از نوبت (دقیقه)"><input className="field text-left" defaultValue={bookingSettings.cancellationCutoffMinutes} dir="ltr" min="0" name="cancellationCutoffMinutes" type="number" /></Field></div>
				<div className="flex flex-wrap gap-x-6 gap-y-3"><Toggle label="سالن فعال" name="isActive" checked={salon.isActive} /><Toggle label="رزرو آنلاین" name="allowOnlineBooking" checked={bookingSettings.allowOnlineBooking} /><Toggle label="امکان لغو توسط مشتری" name="allowCustomerCancellation" checked={bookingSettings.allowCustomerCancellation} /></div><button className="primary-button" type="submit">ذخیرهٔ تنظیمات</button>
			</ActionForm>
		</section>
		<section className="panel-card"><div className="mb-4 grid size-12 place-items-center rounded-2xl bg-rose-50 text-[#8d4b68]"><Settings2 size={22} /></div><h3 className="font-bold">زمان‌بندی دقیق</h3><p className="mt-2 text-sm leading-7 text-slate-500">ساعات کاری سالن محدودهٔ عمومی رزرو را مشخص می‌کند. ساعات هر همکار مستقل است و در زمان دعوت او تنظیم می‌شود؛ برای تغییر ساعات همکار، تنظیم دوبارهٔ برنامهٔ کاری لازم است.</p><div className="mt-5 rounded-xl bg-[#fbf2f6] p-4 text-sm leading-7 text-slate-600">منطقهٔ زمانی جاری: <span className="font-semibold" dir="ltr">{salon.timezone}</span><br />رزروها در API با زمان UTC ذخیره می‌شوند.</div><div className="mt-4 rounded-xl border border-rose-100 p-4"><p className="text-sm font-semibold text-slate-700">شناسهٔ سالن برای اتصال همکاران</p><p className="mt-1 text-xs text-slate-500">این شناسه را برای همکاران مورداعتماد بفرستید تا بتوانند به سالن متصل شوند.</p><p className="mt-2 select-all break-all font-mono text-sm text-[#79435c]" dir="ltr">{salon.id}</p></div></section>
	</div>;
}

function AppointmentCard({ appointment, currency, timezone }: { appointment: SalonCalendarBooking; currency: string; timezone: string }) {
	const paid = appointment.amountPaid;
	const remaining = Math.max(0, appointment.depositAmountDue - paid);
	return <article className="rounded-2xl border border-slate-100 bg-white p-4 sm:p-5">
		<div className="flex flex-wrap items-start justify-between gap-4"><div className="flex items-start gap-3"><div className="grid size-11 shrink-0 place-items-center rounded-xl bg-rose-50 text-[#8d4b68]"><CalendarDays size={20} /></div><div><div className="flex flex-wrap items-center gap-2"><h3 className="font-bold">{appointment.customerName}</h3><span className={`rounded-full px-2.5 py-1 text-xs ${appointment.status.toLowerCase() === "confirmed" ? "bg-emerald-50 text-emerald-700" : "bg-slate-100 text-slate-600"}`}>{appointment.status.toLowerCase() === "confirmed" ? "تأییدشده" : appointment.status}</span></div><p className="mt-1 text-sm text-slate-500" dir="ltr">{appointment.customerPhone}</p></div></div><div className="text-left"><p className="font-bold text-[#8d4b68]">{money(appointment.totalPrice, currency)}</p><p className="mt-1 text-xs text-slate-500">کد رزرو: {appointment.bookingCode}</p></div></div>
		<div className="my-4 grid gap-3 rounded-xl bg-slate-50 p-4 sm:grid-cols-3"><InfoMini label="زمان" value={`${formatDate(appointment.startsAt, timezone)} · ${formatTime(appointment.startsAt, timezone)}`} /><InfoMini label="بیعانهٔ موردنیاز" value={money(appointment.depositAmountDue, currency)} /><InfoMini label="پرداخت‌شده" value={money(paid, currency)} /></div>
		<div className="flex flex-wrap gap-2">{appointment.items.map((item, index) => <span className="rounded-full border border-rose-100 px-3 py-1.5 text-xs text-slate-600" key={`${item.serviceId}-${index}`}>{item.serviceName} · {item.staffName} · {item.durationMinutes} دقیقه</span>)}</div>
		{appointment.customerNote && <p className="mt-3 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">یادداشت مشتری: {appointment.customerNote}</p>}
		<div className="mt-4 flex flex-wrap gap-3 border-t border-slate-100 pt-4">
			{remaining > 0 && appointment.status.toLowerCase() === "confirmed" && <ActionForm action={registerPaymentAction} className="flex flex-wrap items-end gap-2"><input name="bookingId" type="hidden" value={appointment.bookingId} /><input name="currency" type="hidden" value={appointment.currency} /><Field label="ثبت بیعانه"><input className="field w-44 text-left" defaultValue={remaining} dir="ltr" min="0.01" name="amount" step="0.01" type="number" /></Field><Field label="شماره پیگیری"><input className="field w-44" name="reference" /></Field><button className="secondary-button inline-flex items-center gap-2" type="submit"><CreditCard size={16} />ثبت پرداخت</button></ActionForm>}
			{appointment.status.toLowerCase() === "confirmed" && <ActionForm action={cancelBookingAction} className="inline-flex items-end"><input name="bookingId" type="hidden" value={appointment.bookingId} /><input name="bookingCode" type="hidden" value={appointment.bookingCode} /><input name="customerPhone" type="hidden" value={appointment.customerPhone} /><button className="danger-button" type="submit">لغو نوبت</button></ActionForm>}
		</div>
		<div className="mt-3 border-t border-slate-100 pt-3"><PaymentHistory bookingId={appointment.bookingId} currency={currency} /></div>
	</article>;
}

function AppointmentSummary({ appointment, timezone }: { appointment: SalonCalendarBooking; timezone: string }) {
	return <div className="flex items-center gap-3 rounded-xl bg-slate-50 p-3"><div className="grid size-10 shrink-0 place-items-center rounded-xl bg-white text-[#8d4b68]"><Clock3 size={18} /></div><div className="min-w-0 flex-1"><p className="truncate font-semibold">{appointment.customerName}</p><p className="mt-1 truncate text-xs text-slate-500">{appointment.items.map((item) => item.serviceName).join("، ")}</p></div><div className="text-left"><p className="text-sm font-bold">{formatTime(appointment.startsAt, timezone)}</p><p className="mt-1 text-[11px] text-slate-500">{formatDate(appointment.startsAt, timezone)}</p></div></div>;
}

function Stat({ icon, label, value, tint }: { icon: React.ReactNode; label: string; value: number; tint: string }) {
	const color = { rose: "bg-rose-50 text-rose-700", violet: "bg-violet-50 text-violet-700", amber: "bg-amber-50 text-amber-700", teal: "bg-teal-50 text-teal-700" }[tint] ?? "bg-slate-50 text-slate-700";
	return <div className="panel-card flex items-center gap-4"><div className={`grid size-12 place-items-center rounded-2xl ${color}`}>{icon}</div><div><p className="text-sm text-slate-500">{label}</p><p className="mt-1 text-2xl font-bold">{new Intl.NumberFormat("fa-IR").format(value)}</p></div></div>;
}

function InfoRow({ label, value, good }: { label: string; value: string; good?: boolean }) {
	return <div className="flex items-center justify-between gap-3 border-b border-slate-100 pb-3 last:border-0 last:pb-0"><span className="text-sm text-slate-500">{label}</span><span className={`text-sm font-semibold ${good === false ? "text-slate-400" : good ? "text-emerald-700" : "text-slate-700"}`}>{value}</span></div>;
}

function InfoMini({ label, value }: { label: string; value: string }) {
	return <div><p className="text-xs text-slate-500">{label}</p><p className="mt-1 text-sm font-semibold">{value}</p></div>;
}

function Field({ label, children }: { label: string; children: React.ReactNode }) {
	return <div className="grid gap-2 text-sm font-medium text-slate-700"><span>{label}</span>{children}</div>;
}

function BusinessHoursEditor({ hours, onChange, weekdays }: { hours: BusinessHour[]; onChange: (hours: BusinessHour[]) => void; weekdays: WeekdayOption[] }) {
	return <div className="space-y-2">{weekdays.map((day) => {
		const current = hours.find((item) => item.weekday === day.value);
		return <div className="grid gap-2 rounded-xl bg-white p-3 sm:grid-cols-[1fr_1fr_1fr] sm:items-center" key={day.value}>
			<label className="flex items-center gap-2 text-sm"><input className="accent-[#8d4b68]" checked={Boolean(current)} onChange={(event) => onChange(event.target.checked ? [...hours, { weekday: day.value, opensAt: "09:00:00", closesAt: "18:00:00" }].sort((a, b) => a.weekday - b.weekday) : hours.filter((item) => item.weekday !== day.value))} type="checkbox" />{day.label}</label>
			{current ? <><input aria-label={`${day.label} شروع`} className="field text-left" dir="ltr" onChange={(event) => onChange(hours.map((item) => item.weekday === day.value ? { ...item, opensAt: `${event.target.value}:00` } : item))} required type="time" value={current.opensAt.slice(0, 5)} /><input aria-label={`${day.label} پایان`} className="field text-left" dir="ltr" onChange={(event) => onChange(hours.map((item) => item.weekday === day.value ? { ...item, closesAt: `${event.target.value}:00` } : item))} required type="time" value={current.closesAt.slice(0, 5)} /></> : <span className="text-xs text-slate-400 sm:col-span-2">تعطیل</span>}
		</div>;
	})}</div>;
}

function Toggle({ label, name, checked }: { label: string; name: string; checked?: boolean }) {
	return <label className="inline-flex items-center gap-2 text-sm text-slate-600"><input className="size-4 accent-[#8d4b68]" defaultChecked={checked} name={name} type="checkbox" />{label}</label>;
}

function WeekdayChecks({ name, weekdays }: { name: string; weekdays: WeekdayOption[] }) {
	return <div className="flex flex-wrap gap-2">{weekdays.map((day) => <label className="flex cursor-pointer items-center gap-2 rounded-full bg-slate-50 px-3 py-2 text-xs" key={day.value}><input className="accent-[#8d4b68]" defaultChecked={day.value !== 5} name={name} type="checkbox" value={day.value} />{day.label}</label>)}</div>;
}

function EmptyState({ title, text }: { title: string; text: string }) {
	return <div className="rounded-2xl border border-dashed border-rose-200 bg-[#fdfafb] px-5 py-9 text-center"><div className="mx-auto mb-3 grid size-11 place-items-center rounded-2xl bg-rose-50 text-[#8d4b68]"><Flower2 size={21} /></div><h3 className="font-bold">{title}</h3><p className="mx-auto mt-2 max-w-md text-sm leading-6 text-slate-500">{text}</p></div>;
}

function Brand({ compact = false }: { compact?: boolean }) {
	return <div className="flex items-center gap-3"><div className="grid size-11 place-items-center rounded-2xl bg-[#8d4b68] text-white"><Flower2 size={23} /></div><div><p className="font-bold text-[#79435c]">نوبت‌بان</p>{!compact && <p className="text-xs text-slate-500">ویژهٔ سالن‌های زیبایی</p>}</div></div>;
}

function sectionTitle(section: SectionId) {
	return navigation.find((item) => item.id === section)?.label ?? "نمای کلی";
}

function money(value: number, currency: string) {
	return `${new Intl.NumberFormat("fa-IR").format(value)} ${currency}`;
}

function formatDate(value: string, timezone?: string) {
	return new Intl.DateTimeFormat("fa-IR", { weekday: "long", day: "numeric", month: "long", timeZone: timezone }).format(new Date(value));
}

function formatTime(value: string, timezone?: string) {
	return new Intl.DateTimeFormat("fa-IR", { hour: "2-digit", minute: "2-digit", timeZone: timezone }).format(new Date(value));
}

function dateKey(value: string, timezone: string) {
	return new Intl.DateTimeFormat("en-CA", { year: "numeric", month: "2-digit", day: "2-digit", timeZone: timezone }).format(new Date(value));
}

function weekdayLabel(value: number, weekdays: WeekdayOption[]) {
	return weekdays.find((day) => day.value === value)?.label ?? "";
}
