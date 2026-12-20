'use client';

import { useRouter } from 'next/navigation';

import type { TodoList } from '@/src/api/backend-client';

export function TodoListSelector({
  lists,
  selectedListId,
}: {
  lists: TodoList[];
  selectedListId: number;
}) {
  const router = useRouter();

  return (
    <label className="grid gap-2 text-sm font-medium">
      Todo list
      <select
        className="h-10 rounded-md border bg-background px-3"
        value={selectedListId}
        onChange={(event) =>
          router.push(`/?listId=${encodeURIComponent(event.target.value)}`)
        }
      >
        {lists.map((list) => (
          <option key={list.id} value={list.id}>
            {list.title || `List ${list.id}`}
          </option>
        ))}
      </select>
    </label>
  );
}
