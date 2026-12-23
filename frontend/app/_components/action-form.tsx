"use client";

import { useState, type FormEvent, type ReactNode } from "react";
import { useRouter } from "next/navigation";

type ActionResult = { error?: string; success?: string };

type ActionFormProps = {
	action: (formData: FormData) => Promise<ActionResult>;
	children: ReactNode;
	className?: string;
	resetOnSuccess?: boolean;
};

export function ActionForm({ action, children, className, resetOnSuccess = false }: ActionFormProps) {
	const router = useRouter();
	const [message, setMessage] = useState<{ text: string; error: boolean }>();
	const [pending, setPending] = useState(false);

	async function handleSubmit(event: FormEvent<HTMLFormElement>) {
		event.preventDefault();
		if (pending) return;
		setPending(true);
		setMessage(undefined);
		const form = event.currentTarget;
		const formData = new FormData(form);
		form.querySelectorAll<HTMLInputElement>('input[type="datetime-local"]').forEach((input) => {
			if (input.value) formData.set(input.name, new Date(input.value).toISOString());
		});

		try {
			const result = await action(formData);
			if (result.error) {
				setMessage({ text: result.error, error: true });
			} else {
				setMessage({ text: result.success ?? "تغییرات ذخیره شد.", error: false });
				if (resetOnSuccess) form.reset();
				router.refresh();
			}
		} catch {
			setMessage({ text: "انجام عملیات با خطا روبه‌رو شد. دوباره تلاش کنید.", error: true });
		} finally {
			setPending(false);
		}
	}

	return (
		<form className={className} onSubmit={handleSubmit}>
			<fieldset disabled={pending} className="contents disabled:opacity-60">
				{children}
			</fieldset>
			{message && (
				<p className={`mt-3 rounded-xl px-4 py-3 text-sm ${message.error ? "bg-rose-50 text-rose-700" : "bg-emerald-50 text-emerald-700"}`} role="status">
					{message.text}
				</p>
			)}
		</form>
	);
}