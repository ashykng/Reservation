"use server";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";

import { REFRESH_COOKIE, SESSION_COOKIE } from "@/config";
import { BackendApiError, login, register } from "@/src/api/backend-client";

function saveTokens(tokens: Awaited<ReturnType<typeof login>>) {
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
		return { error: "Enter a valid email and matching passwords." };
	}

	try {
		await register(email, password);
		const token = await login(email, password);
		saveTokens(token);
	} catch (error) {
		return { error: getAuthError(error) };
	}

	redirect("/");
}

export async function signIn(formData: FormData) {
	const email = formData.get("email")?.toString().trim();
	const password = formData.get("password")?.toString();
	if (!email || !password) return { error: "Enter your email and password." };

	try {
		const token = await login(email, password);
		saveTokens(token);
	} catch (error) {
		return { error: getAuthError(error) };
	}

	redirect("/");
}

export async function signOut() {
	cookies().delete(SESSION_COOKIE);
	cookies().delete(REFRESH_COOKIE);
	redirect("/sign-in");
}

function getAuthError(error: unknown) {
	if (error instanceof BackendApiError && error.status < 500) {
		return "Unable to authenticate. Check your details and try again.";
	}
	return "The backend API could not be reached. Please try again later.";
}
