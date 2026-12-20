'use client';

import { Loader, Plus } from 'lucide-react';
import { useRef, useState } from 'react';
import { toast } from 'sonner';

import { Button } from './_components/ui/button';
import { Input } from './_components/ui/input';
import { createTodo, createTodoList } from './actions';

export function CreateTodo({ listId }: { listId: number }) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (loading) return;

    const formData = new FormData(event.currentTarget);

    setLoading(true);
    const res = await createTodo(formData, listId);

    if (res) {
      if (res.error) {
        toast.error(res.error);
      } else if (res.success) {
        toast.success('Todo created!');

        if (inputRef.current) {
          inputRef.current.value = '';
        }
      }
    }
    setLoading(false);
  };

  return (
    <form onSubmit={handleSubmit} className="flex items-center w-full gap-2">
      <Input
        ref={inputRef}
        name="todo"
        className="flex-1"
        placeholder="Take out trash"
        required
      />
      <Button size="icon" disabled={loading} type="submit">
        {loading ? <Loader className="animate-spin" /> : <Plus />}
      </Button>
    </form>
  );
}

export function CreateTodoList() {
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (loading) return;
    const formData = new FormData(event.currentTarget);
    setLoading(true);
    const result = await createTodoList(formData);
    if (result?.error) toast.error(result.error);
    setLoading(false);
  };

  return (
    <form onSubmit={handleSubmit} className="flex items-center w-full gap-2">
      <Input
        name="title"
        className="flex-1"
        placeholder="My tasks"
        required
      />
      <Button disabled={loading} type="submit">
        {loading ? <Loader className="animate-spin" /> : 'Create list'}
      </Button>
    </form>
  );
}
