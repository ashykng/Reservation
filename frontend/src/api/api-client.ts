import { Client } from "./client";

export class BackendApiError extends Error {
	constructor(
		message: string,
		readonly status: number,
	) {
		super(message);
		this.name = "BackendApiError";
	}
}

export function createApiClient(accessToken?: string) {
	const baseUrl = process.env.BACKEND_API_URL;
	if (!baseUrl) throw new Error("BACKEND_API_URL is not configured.");

	let responseBody: unknown;
	const client = new Client(baseUrl.replace(/\/+$/, ""), {
		fetch: async (url, init) => {
			const headers = new Headers(init?.headers);
			if (accessToken) headers.set("authorization", `Bearer ${accessToken}`);

			const requestInit = { ...init, headers, cache: "no-store" as RequestCache };
			let response = await fetch(url, { ...requestInit, redirect: "manual" });
			const secureRedirect = getSameHostHttpsRedirect(url, response);
			if (secureRedirect) {
				response = await fetch(secureRedirect, { ...requestInit, redirect: "error" });
			}
			const responseText = await response.clone().text();
			try {
				responseBody = responseText ? (JSON.parse(responseText) as unknown) : undefined;
			} catch {
				responseBody = undefined;
			}

			if (!response.ok) throw new BackendApiError(getErrorMessage(responseText, response.status), response.status);
			if (response.status === 200) return response;

			const responseHeaders = new Headers(response.headers);
			responseHeaders.delete("content-length");
			return new Response(responseText || null, { status: 200, headers: responseHeaders });
		},
	});

	return {
		client,
		getResponseBody<T>() {
			return responseBody as T;
		},
	};
}

function getSameHostHttpsRedirect(requestUrl: RequestInfo | URL, response: Response) {
	if (response.status !== 307 && response.status !== 308) return undefined;
	const location = response.headers.get("location");
	if (!location) return undefined;

	try {
		const sourceUrl =
			typeof requestUrl === "string" ? requestUrl
			: requestUrl instanceof URL ? requestUrl.href
			: requestUrl.url;
		const source = new URL(sourceUrl);
		const target = new URL(location, source);
		if (
			source.protocol !== "http:" ||
			target.protocol !== "https:" ||
			source.hostname !== target.hostname ||
			target.username ||
			target.password
		) {
			return undefined;
		}
		return target;
	} catch {
		return undefined;
	}
}

function getErrorMessage(body: string, status: number) {
	let message = body || `درخواست به سرور با خطای ${status} روبه‌رو شد.`;
	if (!body) return message;

	try {
		const details = JSON.parse(body) as { detail?: string; title?: string; errors?: Record<string, string[]> };
		const validationMessage = Object.values(details.errors ?? {})
			.flat()
			.join(" ");
		message = details.detail ?? details.title ?? (validationMessage || message);
	} catch {
		message = body;
	}
	return message;
}
