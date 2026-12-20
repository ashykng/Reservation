export type AccessTokenResponse = {
	tokenType: string;
	accessToken: string;
	expiresIn: number;
	refreshToken: string;
};

export type TodoItem = {
	id: number;
	listId: number;
	title: string | null;
	done: boolean;
	priority: number;
	note: string | null;
};

export type TodoList = {
	id: number;
	title: string | null;
	colour: string | null;
	items: TodoItem[];
};

export type TodosResponse = {
	lists: TodoList[];
	priorityLevels: { id: number; name: string }[];
	colours: { code: string; name: string }[];
};

export class BackendApiError extends Error {
	constructor(
		message: string,
		readonly status: number,
	) {
		super(message);
		this.name = "BackendApiError";
	}
}

function getApiBaseUrl() {
	const baseUrl = process.env.BACKEND_API_URL;
	if (!baseUrl) {
		throw new Error("BACKEND_API_URL is not configured.");
	}

	return baseUrl.replace(/\/+$/, "");
}

async function request<T>(path: string, options: RequestInit = {}, accessToken?: string): Promise<T> {
	const headers = new Headers(options.headers);
	if (options.body && !headers.has("content-type")) {
		headers.set("content-type", "application/json");
	}
	if (accessToken) {
		headers.set("authorization", `Bearer ${accessToken}`);
	}

	const response = await fetch(`${getApiBaseUrl()}/api/${path}`, {
		...options,
		headers,
		cache: "no-store",
	});

	if (!response.ok) {
		const body = await response.text();
		throw new BackendApiError(body || `Backend request failed (${response.status}).`, response.status);
	}

	const body = await response.text();
	return (body ? JSON.parse(body) : undefined) as T;
}

export function register(email: string, password: string) {
	return request<void>("Users/register", {
		method: "POST",
		body: JSON.stringify({ email, password }),
	});
}

export function login(email: string, password: string) {
	return request<AccessTokenResponse>("Users/login?useCookies=false", {
		method: "POST",
		body: JSON.stringify({ email, password }),
	});
}

export function refreshAccessToken(refreshToken: string) {
	return request<AccessTokenResponse>("Users/refresh", {
		method: "POST",
		body: JSON.stringify({ refreshToken }),
	});
}

export function getTodoLists(accessToken: string) {
	return request<TodosResponse>("TodoLists", {}, accessToken);
}

export function createTodoList(accessToken: string, title: string) {
	return request<number>("TodoLists", { method: "POST", body: JSON.stringify({ title }) }, accessToken);
}

export function createTodoItem(accessToken: string, listId: number, title: string) {
	return request<number>("TodoItems", { method: "POST", body: JSON.stringify({ listId, title }) }, accessToken);
}

export function updateTodoItem(accessToken: string, item: TodoItem) {
	return request<void>(
		`TodoItems/${item.id}`,
		{
			method: "PUT",
			body: JSON.stringify({ id: item.id, title: item.title, done: item.done }),
		},
		accessToken,
	);
}

export function deleteTodoItem(accessToken: string, itemId: number) {
	return request<void>(`TodoItems/${itemId}`, { method: "DELETE" }, accessToken);
}
