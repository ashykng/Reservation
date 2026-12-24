'use client';

import { useState, useTransition } from 'react';
import { Flower2, Loader } from 'lucide-react';

import Link from 'next/link';
import { Button } from '../../_components/ui/button';
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '../../_components/ui/card';
import { Input } from '../../_components/ui/input';
import { Label } from '../../_components/ui/label';
import { Separator } from '../../_components/ui/separator';
import { signIn } from '../actions';

export default function SignIn() {
  const [error, setError] = useState<string>();
  const [loading, setLoading] = useState(false);
  const [, startTransition] = useTransition();

  const handleSubmit = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (loading) return;

    const formData = new FormData(event.currentTarget);

    setLoading(true);
    setError(undefined);
    startTransition(() => {
      void signIn(formData).then((res) => {
        if (res?.error) setError(res.error);
        setLoading(false);
      });
    });
  };

  return (
    <main className="grid min-h-screen place-items-center bg-[#faf7f8] px-4 py-10" dir="rtl">
      <Card className="w-full max-w-md overflow-hidden rounded-[2rem] border-rose-100 shadow-xl shadow-rose-950/5">
        <CardHeader className="items-center px-8 pt-9 text-center">
          <div className="mb-3 grid size-14 place-items-center rounded-2xl bg-[#8d4b68] text-white"><Flower2 size={26} /></div>
          <CardTitle className="text-2xl">ورود به نوبت‌بان</CardTitle>
          <CardDescription className="leading-7">پنل مدیریت نوبت‌ها و خدمات سالن زیبایی</CardDescription>
        </CardHeader>
        <Separator />
        <CardContent className="p-8">
          <form onSubmit={handleSubmit}>
            <div className="grid gap-5">
              {error && <p className="rounded-xl bg-rose-50 p-3 text-sm text-rose-700" role="alert">{error}</p>}
              <div className="grid gap-2">
                <Label htmlFor="email">ایمیل</Label>
                <Input className="text-left" dir="ltr" id="email" name="email" type="email" placeholder="you@example.com" required />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="password">گذرواژه</Label>
                <Input className="text-left" dir="ltr" id="password" type="password" name="password" required />
              </div>
              <Button type="submit" disabled={loading} className="w-full rounded-xl bg-[#8d4b68] hover:bg-[#753b55]">
                {loading ? <Loader className="animate-spin" /> : 'ورود به حساب'}
              </Button>
            </div>
            <div className="mt-6 text-center text-sm text-slate-500">
              حساب کاربری ندارید؟{' '}
              <Link href="/sign-up" className="font-semibold text-[#8d4b68] underline-offset-4 hover:underline">ثبت‌نام کنید</Link>
            </div>
            <div className="mt-4 text-center text-sm">
              <Link href="/salons" className="font-semibold text-[#8d4b68] underline-offset-4 hover:underline">مشاهدهٔ سالن‌ها و رزرو نوبت</Link>
            </div>
          </form>
        </CardContent>
      </Card>
    </main>
  );
}
