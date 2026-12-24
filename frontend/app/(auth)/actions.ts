"use server";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { REFRESH_COOKIE, SALON_COOKIE, SESSION_COOKIE } from "@/config";
import { createApiClient, BackendApiError } from "@/src/api/api-client";
import type { Client } from "@/src/api/client";

function saveTokens(tokens: Awaited<ReturnType<Client["login"]>>) {
	if (!tokens?.accessToken || !tokens.refreshToken || typeof tokens.expiresIn !== "number" || !Number.isFinite(tokens.expiresIn) || tokens.expiresIn <= 0) {
		throw new Error("توکن ورود از سرور معتبر نیست؛ دوباره تلاش کنید.");
	}

	cookies().delete(SALON_COOKIE);
	const options = {
		httpOnly: true,
		secure: process.env.NODE_ENV === "production",
		sameSite: "lax" as const,
		path: "/",
	};
	cookies().set(SESSION_COOKIE, tokens.accessToken, {
		...options,
		maxAge: Math.max(0, tokens.expiresIn - 60),
	});
	cookies().set(REFRESH_COOKIE, tokens.refreshToken, {
		...options,
		maxAge: 60 * 60 * 24 * 14,
	});
}

export async function signUp(formData: FormData) {
	const email = formData.get("email")?.toString().trim();
	const password = formData.get("password")?.toString();
	const confirmPassword = formData.get("confirm_password")?.toString();
	if (!email || !password || password !== confirmPassword) {
		return { error: "ایمیل معتبر و گذرواژه‌های یکسان وارد کنید." };
	}

	try {
		const registerApi = createApiClient();
		await registerApi.client.register({ email, password } as Parameters<Client["register"]>[0]);
		const loginApi = createApiClient();
		const tokens = await loginApi.client.login(false, undefined, { email, password } as Parameters<Client["login"]>[2]);
		saveTokens(tokens);
	} catch (error) {
		return { error: getAuthError(error, "signup") };
	}

	redirect("/");
}

export async function signIn(formData: FormData) {
	const email = formData.get("email")?.toString().trim();
	const password = formData.get("password")?.toString();
	if (!email || !password) return { error: "ایمیل و گذرواژه را وارد کنید." };

	try {
		const api = createApiClient();
		const tokens = await api.client.login(false, undefined, { email, password } as Parameters<Client["login"]>[2]);
		saveTokens(tokens);
	} catch (error) {
		return { error: getAuthError(error, "signin") };
	}

	redirect("/");
}

export async function signOut() {
	cookies().delete(SESSION_COOKIE);
	cookies().delete(REFRESH_COOKIE);
	cookies().delete(SALON_COOKIE);
	redirect("/sign-in");
}

function getAuthError(error: unknown, operation: "signin" | "signup") {
	if (error instanceof BackendApiError && error.status < 500) {
		return operation === "signin"
			? "ورود انجام نشد؛ ایمیل و گذرواژه را بررسی کنید."
			: error.message || "اطلاعات ثبت‌نام را بررسی کنید.";
	}
	return "ارتباط با سرور برقرار نشد. کمی بعد دوباره تلاش کنید.";
}
