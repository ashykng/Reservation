import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { REFRESH_COOKIE, SALON_COOKIE, SESSION_COOKIE } from "@/config";

const mocks = vi.hoisted(() => ({
	cookieValues: new Map<string, string>(),
	fetch: vi.fn(),
	redirect: vi.fn(),
}));

vi.mock("next/headers", () => ({
	cookies: () => ({
		get: (name: string) => {
			const value = mocks.cookieValues.get(name);
			return value === undefined ? undefined : { value };
		},
		set: (name: string, value: string) => mocks.cookieValues.set(name, value),
		delete: (name: string) => mocks.cookieValues.delete(name),
	}),
}));

vi.mock("next/navigation", () => ({ redirect: mocks.redirect }));

import { signIn } from "../../../app/(auth)/actions";

describe("authentication session cookies", () => {
	beforeEach(() => {
		vi.stubEnv("BACKEND_API_URL", "https://backend.example.test");
		vi.stubGlobal("fetch", mocks.fetch);
		mocks.cookieValues.clear();
		mocks.cookieValues.set(SALON_COOKIE, "old-salon");
		mocks.fetch.mockReset();
		mocks.redirect.mockReset();
		mocks.fetch.mockResolvedValue(
			new Response(
				JSON.stringify({ tokenType: "Bearer", accessToken: "new-access-token", expiresIn: 3600, refreshToken: "new-refresh-token" }),
				{ status: 200 },
			),
		);
	});

	it("stores the returned access and refresh tokens before redirecting", async () => {
		const formData = new FormData();
		formData.set("email", "owner@example.test");
		formData.set("password", "temporary-password");

		await signIn(formData);

		expect(mocks.cookieValues.get(SESSION_COOKIE)).toBe("new-access-token");
		expect(mocks.cookieValues.get(REFRESH_COOKIE)).toBe("new-refresh-token");
		expect(mocks.cookieValues.has(SALON_COOKIE)).toBe(false);
		expect(mocks.redirect).toHaveBeenCalledWith("/");
	});

	afterEach(() => {
		vi.unstubAllEnvs();
		vi.unstubAllGlobals();
	});
});