import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';

import { SESSION_COOKIE } from '@/config';
import { BackendApiError, getTodoLists, type TodoItem } from '@/src/api/backend-client';
import {
  Card,
  CardContent,
  CardHeader,
  CardTitle,
} from './_components/ui/card';
import { Separator } from './_components/ui/separator';
import { UserMenu } from './_components/ui/user-menu';
import { CreateTodo, CreateTodoList } from './add-todo';
import { TodoListSelector } from './todo-list-selector';
import { Todos } from './todos';

type HomeProps = {
  searchParams?: { listId?: string | string[] };
};

export default async function Home({ searchParams }: HomeProps) {
  const accessToken = cookies().get(SESSION_COOKIE)?.value;
  if (!accessToken) redirect('/sign-in');

  let lists;
  try {
    ({ lists } = await getTodoLists(accessToken));
  } catch (error) {
    if (error instanceof BackendApiError && error.status === 401) {
      redirect('/sign-in');
    }
    throw error;
  }

  if (lists.length === 0) {
    return (
      <Card className="w-full max-w-lg">
        <CardHeader className="flex flex-row items-center">
          <CardTitle className="flex-1">TODOs</CardTitle>
          <UserMenu />
        </CardHeader>
        <Separator />
        <CardContent className="flex flex-col p-6 gap-4">
          <p>Create a list to start organizing your todos.</p>
          <CreateTodoList />
        </CardContent>
      </Card>
    );
  }

  const requestedListId = Array.isArray(searchParams?.listId)
    ? searchParams.listId[0]
    : searchParams?.listId;
  const selectedList =
    lists.find((list) => String(list.id) === requestedListId) ?? lists[0];
  const todos: TodoItem[] = selectedList.items;

  return (
    <Card className="w-full max-w-lg">
      <CardHeader className="flex flex-row items-center">
        <CardTitle className="flex-1">TODOs</CardTitle>
        <UserMenu />
      </CardHeader>
      <Separator />
      <CardContent className="flex flex-col p-6 gap-4">
        <TodoListSelector lists={lists} selectedListId={selectedList.id} />
        <CreateTodo listId={selectedList.id} />
        <Todos todos={todos} listId={selectedList.id} />
      </CardContent>
    </Card>
  );
}
