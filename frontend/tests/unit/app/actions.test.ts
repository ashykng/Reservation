import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { REFRESH_COOKIE, SALON_COOKIE, SESSION_COOKIE } from "@/config";

const mocks = vi.hoisted(() => ({
	cookieValues: new Map<string, string>(),
	fetch: vi.fn(),
	setCookie: vi.fn(),
	deleteCookie: vi.fn(),
}));

vi.mock("next/headers", () => ({
	cookies: () => ({
		get: (name: string) => {
			const value = mocks.cookieValues.get(name);
			return value === undefined ? undefined : { value };
		},
		set: (name: string, value: string) => {
			mocks.cookieValues.set(name, value);
			mocks.setCookie(name, value);
		},
		delete: (name: string) => {
			mocks.cookieValues.delete(name);
			mocks.deleteCookie(name);
		},
	}),
}));

vi.mock("next/cache", () => ({ revalidatePath: vi.fn() }));

import { createSalonAction } from "@/app/actions";

describe("createSalonAction authentication recovery", () => {
	beforeEach(() => {
		vi.stubEnv("BACKEND_API_URL", "https://backend.example.test");
		vi.stubGlobal("fetch", mocks.fetch);
		mocks.cookieValues.clear();
		mocks.cookieValues.set(SESSION_COOKIE, "expired-access-token");
		mocks.cookieValues.set(REFRESH_COOKIE, "valid-refresh-token");
		mocks.fetch.mockReset();
		mocks.setCookie.mockReset();
		mocks.deleteCookie.mockReset();
	});

	it("refreshes a rejected access token and retries salon creation", async () => {
		mocks.fetch
			.mockResolvedValueOnce(new Response(JSON.stringify({ title: "Unauthorized" }), { status: 401 }))
			.mockResolvedValueOnce(
				new Response(
					JSON.stringify({ tokenType: "Bearer", accessToken: "renewed-access-token", expiresIn: 3600, refreshToken: "rotated-refresh-token" }),
					{ status: 200 },
				),
			)
			.mockResolvedValueOnce(new Response(JSON.stringify({ salon: { id: "salon-id" } }), { status: 201 }));
		const formData = new FormData();
		formData.set("name", "Test salon");
		formData.set("slug", "test-salon");
		formData.append("businessDays", "1");
		formData.set("opensAt", "09:00");
		formData.set("closesAt", "18:00");

		const result = await createSalonAction(formData);

		expect(result).toEqual({ success: "سالن ایجاد شد." });
		expect(mocks.fetch).toHaveBeenCalledTimes(3);
		expect(mocks.fetch.mock.calls[0][1].headers.get("authorization")).toBe("Bearer expired-access-token");
		expect(mocks.fetch.mock.calls[1][0]).toBe("https://backend.example.test/api/identity/refresh");
		expect(mocks.fetch.mock.calls[1][1].body).toBe(JSON.stringify({ refreshToken: "valid-refresh-token" }));
		expect(mocks.fetch.mock.calls[2][1].headers.get("authorization")).toBe("Bearer renewed-access-token");
		expect(mocks.cookieValues.get(SESSION_COOKIE)).toBe("renewed-access-token");
		expect(mocks.cookieValues.get(REFRESH_COOKIE)).toBe("rotated-refresh-token");
		expect(mocks.cookieValues.get(SALON_COOKIE)).toBe("salon-id");
	});

	it("refreshes the session when the access-token cookie is missing", async () => {
		mocks.cookieValues.delete(SESSION_COOKIE);
		mocks.fetch
			.mockResolvedValueOnce(
				new Response(
					JSON.stringify({ tokenType: "Bearer", accessToken: "renewed-access-token", expiresIn: 3600, refreshToken: "rotated-refresh-token" }),
					{ status: 200 },
				),
			)
			.mockResolvedValueOnce(new Response(JSON.stringify({ salon: { id: "salon-id" } }), { status: 201 }));
		const formData = new FormData();
		formData.set("name", "Test salon");
		formData.set("slug", "test-salon");
		formData.append("businessDays", "1");
		formData.set("opensAt", "09:00");
		formData.set("closesAt", "18:00");

		const result = await createSalonAction(formData);

		expect(result).toEqual({ success: "سالن ایجاد شد." });
		expect(mocks.fetch).toHaveBeenCalledTimes(2);
		expect(mocks.fetch.mock.calls[0][0]).toBe("https://backend.example.test/api/identity/refresh");
		expect(mocks.fetch.mock.calls[1][1].headers.get("authorization")).toBe("Bearer renewed-access-token");
		expect(mocks.cookieValues.get(SESSION_COOKIE)).toBe("renewed-access-token");
		expect(mocks.cookieValues.get(REFRESH_COOKIE)).toBe("rotated-refresh-token");
	});

	afterEach(() => {
		vi.unstubAllEnvs();
		vi.unstubAllGlobals();
	});
});