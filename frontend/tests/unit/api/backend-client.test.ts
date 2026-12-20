import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { BackendApiError, getTodoLists, login, register } from "@/src/api/backend-client";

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

	it("registers against the backend API and accepts an empty success response", async () => {
		fetchMock.mockResolvedValue(new Response(null, { status: 200 }));

		await expect(register("person@example.com", "password")).resolves.toBeUndefined();

		expect(fetchMock).toHaveBeenCalledWith(
			"https://backend.example.test/api/Users/register",
			expect.objectContaining({
				method: "POST",
				body: JSON.stringify({ email: "person@example.com", password: "password" }),
			}),
		);
	});

	it("logs in and sends bearer credentials on protected API requests", async () => {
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
			.mockResolvedValueOnce(
				new Response(JSON.stringify({ lists: [], priorityLevels: [], colours: [] }), {
					status: 200,
				}),
			);

		await expect(login("person@example.com", "password")).resolves.toMatchObject({
			accessToken: "access-token",
		});
		await getTodoLists("access-token");

		expect(fetchMock.mock.calls[1][0]).toBe("https://backend.example.test/api/TodoLists");
		expect(fetchMock.mock.calls[1][1].headers.get("authorization")).toBe("Bearer access-token");
	});

	it("surfaces backend HTTP errors with their status code", async () => {
		fetchMock.mockResolvedValue(new Response("Unauthorized", { status: 401, statusText: "Unauthorized" }));

		await expect(getTodoLists("expired-token")).rejects.toMatchObject({
			name: "BackendApiError",
			status: 401,
		} satisfies Partial<BackendApiError>);
	});
});
