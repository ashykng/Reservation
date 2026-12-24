import { NextResponse, type NextRequest } from "next/server";

import { REFRESH_COOKIE, SESSION_COOKIE } from "@/config";
import { createApiClient } from "@/src/api/api-client";
import type { Client } from "@/src/api/client";

export async function middleware(request: NextRequest) {
	const isAuthPath = request.nextUrl.pathname === "/sign-in" || request.nextUrl.pathname === "/sign-up";
	const isPublicPath =
		request.nextUrl.pathname === "/" || request.nextUrl.pathname === "/salons" || request.nextUrl.pathname.startsWith("/salons/");

	if (!isAuthPath && !isPublicPath) {
		const accessToken = request.cookies.get(SESSION_COOKIE)?.value;
		if (accessToken) return NextResponse.next();

		const refreshToken = request.cookies.get(REFRESH_COOKIE)?.value;
		if (refreshToken) {
			try {
				const api = createApiClient();
				const tokens = await api.client.refresh({ refreshToken } as Parameters<Client["refresh"]>[0]);
				if (!tokens?.accessToken || !tokens.refreshToken || !tokens.expiresIn) throw new Error("Session refresh returned no tokens.");
				request.cookies.set(SESSION_COOKIE, tokens.accessToken);
				request.cookies.set(REFRESH_COOKIE, tokens.refreshToken);
				const response = NextResponse.next({ request });
				const cookieOptions = {
					httpOnly: true,
					secure: process.env.NODE_ENV === "production",
					sameSite: "lax" as const,
					path: "/",
				};
				response.cookies.set(SESSION_COOKIE, tokens.accessToken, {
					...cookieOptions,
					maxAge: Math.max(0, tokens.expiresIn - 60),
				});
				response.cookies.set(REFRESH_COOKIE, tokens.refreshToken, {
					...cookieOptions,
					maxAge: 60 * 60 * 24 * 14,
				});
				return response;
			} catch {
				// Expired or revoked refresh credentials require a new sign-in.
			}
		}
		return NextResponse.redirect(new URL("/sign-in", request.url));
	}

	return NextResponse.next();
}

export const config = {
	matcher: [
		/*
		 * Match all request paths except for the ones starting with:
		 * - api (API routes)
		 * - _next/static (static files)
		 * - _next/image (image optimization files)
		 * - favicon.ico, sitemap.xml, robots.txt (metadata files)
		 */
		"/((?!api|_next/static|_next/image|favicon.ico|sitemap.xml|robots.txt).*)",
	],
};
