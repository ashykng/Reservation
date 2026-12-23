import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import {
	BackendApiError,
	findBookingAvailability,
	getPublicSalonCatalog,
	getPublicSalons,
	getSalonSetup,
	login,
	register,
} from "@/src/api/backend-client";

describe("backend API client", () => {
	const fetchMock = vi.fn();

	beforeEach(() => {
		vi.stubEnv("BACKEND_API_URL", "https://backend.example.test");
		vi.stubGlobal("fetch", fetchMock);
		fetchMock.mockReset();
	});

	afterEach(() => {
		vi.unstubAllEnvs();
		vi.unstubAllGlobals();
	});

	it("registers through the backend Identity API and accepts an empty success response", async () => {
		fetchMock.mockResolvedValue(new Response(null, { status: 200 }));

		await expect(register("person@example.com", "password")).resolves.toBeUndefined();

		expect(fetchMock).toHaveBeenCalledWith(
			"https://backend.example.test/api/identity/register",
			expect.objectContaining({
				method: "POST",
				body: JSON.stringify({ email: "person@example.com", password: "password" }),
			}),
		);
	});

	it("logs in and sends bearer credentials to protected salon endpoints", async () => {
		fetchMock
			.mockResolvedValueOnce(
				new Response(
					JSON.stringify({
						tokenType: "Bearer",
						accessToken: "access-token",
						expiresIn: 3600,
						refreshToken: "refresh-token",
					}),
					{ status: 200 },
				),
			)
			.mockResolvedValueOnce(new Response(JSON.stringify({ salon: { id: "salon-id" } }), { status: 200 }));

		await expect(login("person@example.com", "password")).resolves.toMatchObject({
			accessToken: "access-token",
		});
		await getSalonSetup("access-token", "salon-id");

		expect(fetchMock.mock.calls[0][0]).toBe("https://backend.example.test/api/identity/login?useCookies=false");
		expect(fetchMock.mock.calls[1][0]).toBe("https://backend.example.test/api/salons/salon-id");
		expect(fetchMock.mock.calls[1][1].headers.get("authorization")).toBe("Bearer access-token");
	});

	it("sends public availability requests using the booking contract", async () => {
		fetchMock.mockResolvedValue(new Response(JSON.stringify({ startsAt: "2030-01-01T10:00:00Z" }), { status: 200 }));

		await findBookingAvailability({ salonId: "salon-id", services: [{ serviceId: "service-id", staffMembershipId: "staff-id" }] });

		expect(fetchMock).toHaveBeenCalledWith(
			"https://backend.example.test/api/bookings/availability",
			expect.objectContaining({
				method: "POST",
				body: JSON.stringify({ salonId: "salon-id", services: [{ serviceId: "service-id", staffMembershipId: "staff-id" }] }),
			}),
		);
	});

	it("searches the anonymous salon discovery endpoint with query filters", async () => {
		fetchMock.mockResolvedValue(new Response(JSON.stringify({ page: 1, pageSize: 20, totalCount: 0, salons: [] }), { status: 200 }));

		await getPublicSalons({ searchTerm: "مهتاب", city: "تهران", page: 2, pageSize: 12 });

		expect(fetchMock.mock.calls[0][0]).toBe(
			"https://backend.example.test/api/salons?searchTerm=%D9%85%D9%87%D8%AA%D8%A7%D8%A8&city=%D8%AA%D9%87%D8%B1%D8%A7%D9%86&page=2&pageSize=12",
		);
	});

	it("loads a public salon catalog without bearer credentials", async () => {
		fetchMock.mockResolvedValue(new Response(JSON.stringify({ salon: { id: "salon-id" }, services: [] }), { status: 200 }));

		await getPublicSalonCatalog("salon-id");

		expect(fetchMock).toHaveBeenCalledWith(
			"https://backend.example.test/api/salons/salon-id/catalog",
			expect.objectContaining({ cache: "no-store" }),
		);
		expect(fetchMock.mock.calls[0][1].headers.get("authorization")).toBeNull();
	});

	it("treats a 404 availability response as no available slot", async () => {
		fetchMock.mockResolvedValue(new Response("", { status: 404 }));

		await expect(findBookingAvailability({ salonId: "salon-id", services: [{ serviceId: "service-id" }] })).resolves.toBeNull();
	});

	it("surfaces backend HTTP errors with their status code", async () => {
		fetchMock.mockResolvedValue(new Response("Unauthorized", { status: 401, statusText: "Unauthorized" }));

		await expect(getSalonSetup("expired-token", "salon-id")).rejects.toMatchObject({
			name: "BackendApiError",
			status: 401,
		} satisfies Partial<BackendApiError>);
	});
});
