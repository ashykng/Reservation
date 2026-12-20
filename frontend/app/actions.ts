"use server";

import { revalidatePath } from "next/cache";
import { cookies } from "next/headers";

import { SESSION_COOKIE } from "@/config";
import {
	createTodoItem as apiCreateTodoItem,
	createTodoList as apiCreateTodoList,
	deleteTodoItem,
	getTodoLists,
	updateTodoItem,
} from "@/src/api/backend-client";

function getAccessToken() {
	const token = cookies().get(SESSION_COOKIE)?.value;
	if (!token) throw new Error("You must be signed in.");
	return token;
}

function getErrorMessage(error: unknown) {
	return error instanceof Error ? error.message : "The API request failed.";
}

export async function createTodo(formData: FormData, listId: number) {
	try {
		const title = formData.get("todo")?.toString().trim();
		if (!title) return { error: "Enter a todo." };
		await apiCreateTodoItem(getAccessToken(), listId, title);
		revalidatePath("/");
		return { success: true };
	} catch (error) {
		return { error: getErrorMessage(error) };
	}
}

export async function createTodoList(formData: FormData) {
	try {
		const title = formData.get("title")?.toString().trim();
		if (!title) return { error: "Enter a list name." };
		await apiCreateTodoList(getAccessToken(), title);
		revalidatePath("/");
		return { success: true };
	} catch (error) {
		return { error: getErrorMessage(error) };
	}
}

export async function toggleTodo(todoId: number, listId: number) {
	try {
		const token = getAccessToken();
		const { lists } = await getTodoLists(token);
		const item = lists.find((list) => list.id === listId)?.items.find((todo) => todo.id === todoId);
		if (!item) return { error: "Todo does not exist." };

		await updateTodoItem(token, { ...item, done: !item.done });
		revalidatePath("/");
		return { success: true };
	} catch (error) {
		return { error: getErrorMessage(error) };
	}
}

export async function bulkUpdate(dirty: number[], deleted: number[], listId: number) {
	try {
		const token = getAccessToken();
		const { lists } = await getTodoLists(token);
		const list = lists.find((item) => item.id === listId);
		if (!list) return { error: "Todo list does not exist." };

		const updates = dirty.map(async (todoId) => {
			const item = list.items.find((todo) => todo.id === todoId);
			if (!item) throw new Error(`Todo ${todoId} does not exist.`);
			await updateTodoItem(token, { ...item, done: !item.done });
		});
		const deletions = deleted.map((todoId) => deleteTodoItem(token, todoId));
		await Promise.all([...updates, ...deletions]);

		revalidatePath("/");
		return { success: true };
	} catch (error) {
		revalidatePath("/");
		return { error: getErrorMessage(error) };
	}
}
