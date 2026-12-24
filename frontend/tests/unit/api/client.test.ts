import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { BackendApiError, createApiClient } from "@/src/api/api-client";
import type { Client } from "@/src/api/client";
import type { AccessTokenResponse, BookingAvailability, SalonSetup } from "@/src/api/types";

describe("generated API client usage", () => {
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

	it("registers and logs in through generated Client methods", async () => {
		fetchMock
			.mockResolvedValueOnce(new Response(null, { status: 200 }))
			.mockResolvedValueOnce(
				new Response(JSON.stringify({ tokenType: "Bearer", accessToken: "access-token", expiresIn: 3600, refreshToken: "refresh-token" }), {
					status: 200,
				}),
			);
		const registerApi = createApiClient();
		await registerApi.client.register({ email: "person@example.com", password: "password" } as Parameters<Client["register"]>[0]);
		const loginApi = createApiClient();
		await loginApi.client.login(false, undefined, { email: "person@example.com", password: "password" } as Parameters<Client["login"]>[2]);

		expect(loginApi.getResponseBody<AccessTokenResponse>().accessToken).toBe("access-token");
		expect(fetchMock.mock.calls[0][0]).toBe("https://backend.example.test/api/identity/register");
		expect(fetchMock.mock.calls[1][0]).toBe("https://backend.example.test/api/identity/login?useCookies=false");
	});

	it("preserves JSON from a Created response and attaches bearer credentials", async () => {
		const setup = { salon: { id: "salon-id", name: "Test salon" } };
		fetchMock.mockResolvedValue(new Response(JSON.stringify(setup), { status: 201 }));
		const api = createApiClient("access-token");

		await api.client.createSalon({ name: "Test salon" } as Parameters<Client["createSalon"]>[0]);

		expect(api.getResponseBody<SalonSetup>()).toEqual(setup);
		expect(fetchMock).toHaveBeenCalledWith(
			"https://backend.example.test/api/salons",
			expect.objectContaining({ method: "POST", cache: "no-store" }),
		);
		expect(fetchMock.mock.calls[0][1].headers.get("authorization")).toBe("Bearer access-token");
	});

	it("keeps bearer credentials on a same-host HTTP-to-HTTPS backend redirect", async () => {
		vi.stubEnv("BACKEND_API_URL", "http://localhost:5229");
		const setup = { salon: { id: "salon-id", name: "Test salon" } };
		fetchMock
			.mockResolvedValueOnce(new Response(null, { status: 307, headers: { location: "https://localhost:7250/api/salons" } }))
			.mockResolvedValueOnce(new Response(JSON.stringify(setup), { status: 201 }));
		const api = createApiClient("access-token");

		await api.client.createSalon({ name: "Test salon" } as Parameters<Client["createSalon"]>[0]);

		expect(api.getResponseBody<SalonSetup>()).toEqual(setup);
		expect(fetchMock).toHaveBeenCalledTimes(2);
		expect(fetchMock.mock.calls[0][1].redirect).toBe("manual");
		expect(fetchMock.mock.calls[1][0].toString()).toBe("https://localhost:7250/api/salons");
		expect(fetchMock.mock.calls[1][1].redirect).toBe("error");
		expect(fetchMock.mock.calls[1][1].headers.get("authorization")).toBe("Bearer access-token");
	});

	it("does not forward bearer credentials to a different host on redirect", async () => {
		vi.stubEnv("BACKEND_API_URL", "http://localhost:5229");
		fetchMock.mockResolvedValueOnce(new Response(null, { status: 307, headers: { location: "https://other.example.test/api/salons" } }));
		const api = createApiClient("access-token");

		await expect(api.client.createSalon({ name: "Test salon" } as Parameters<Client["createSalon"]>[0])).rejects.toMatchObject({ status: 307 });
		expect(fetchMock).toHaveBeenCalledTimes(1);
	});

	it("returns JSON from API methods whose generated OpenAPI response type is void", async () => {
		const availability = { startsAt: "2030-01-01T10:00:00Z", estimatedEndAt: "2030-01-01T11:00:00Z", items: [] };
		fetchMock.mockResolvedValue(new Response(JSON.stringify(availability), { status: 200 }));
		const api = createApiClient();

		await api.client.findAvailability({ salonId: "salon-id", services: [{ serviceId: "service-id" }] } as Parameters<
			Client["findAvailability"]
		>[0]);

		expect(api.getResponseBody<BookingAvailability>()).toEqual(availability);
		expect(fetchMock.mock.calls[0][0]).toBe("https://backend.example.test/api/bookings/availability");
	});

	it("exposes backend errors with status and a useful response message", async () => {
		fetchMock.mockResolvedValue(new Response(JSON.stringify({ title: "Unauthorized" }), { status: 401 }));

		await expect(createApiClient("expired-token").client.getSetup("salon-id")).rejects.toMatchObject({
			name: "BackendApiError",
			message: "Unauthorized",
			status: 401,
		} satisfies Partial<BackendApiError>);
	});
});
