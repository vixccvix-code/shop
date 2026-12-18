'use client';

import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useState } from 'react';
import { formatDate, formatMoney } from '@shop/ui';
import type { Address, MyOrder, Profile, WishlistItem } from '@/lib/account';

const STATUS_LABEL: Record<string, string> = {
  new: 'تم استلام الطلب',
  confirmed: 'تم التأكيد',
  processing: 'قيد التجهيز',
  out_for_delivery: 'في الطريق إليك',
  delivered: 'تم التسليم',
  cancelled: 'ملغي',
  returned: 'مرتجع'
};

const emptyAddress = { label: '', fullName: '', phone: '', city: '', area: '', addressLine: '', isDefault: false };

/** T407: the account page. One component so the signed-out form and the signed-in panels share a shell. */
export function AccountScreen({
  signedIn,
  profile,
  addresses = [],
  wishlist = [],
  orders = []
}: {
  signedIn: boolean;
  profile?: Profile;
  addresses?: Address[];
  wishlist?: WishlistItem[];
  orders?: MyOrder[];
}) {
  const router = useRouter();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [form, setForm] = useState(emptyAddress);
  const [editing, setEditing] = useState<string | null>(null);
  const [registering, setRegistering] = useState(false);

  const signIn = async () => {
    setBusy(true);
    setError(null);

    const response = await fetch('/api/session', {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ mode: registering ? 'register' : 'login', email, password })
    }).catch(() => null);

    setBusy(false);

    if (!response?.ok) {
      setError(registering ? 'تعذر إنشاء الحساب. جرّب بريدًا آخر أو كلمة مرور أطول.' : 'بيانات الدخول غير صحيحة.');
      return;
    }

    router.refresh();
  };

  const signOut = async () => {
    await fetch('/api/session', { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  const saveAddress = async () => {
    const response = await fetch(editing ? `/api/account/addresses/${editing}` : '/api/account/addresses', {
      method: editing ? 'PUT' : 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify(form)
    }).catch(() => null);

    if (!response?.ok) {
      setError('تعذر حفظ العنوان.');
      return;
    }

    setForm(emptyAddress);
    setEditing(null);
    router.refresh();
  };

  const removeAddress = async (id: string) => {
    await fetch(`/api/account/addresses/${id}`, { method: 'DELETE' }).catch(() => null);
    router.refresh();
  };

  const toggleWishlist = async (productId: string, saved: boolean) => {
    await fetch(`/api/account/wishlist/${productId}`, { method: saved ? 'DELETE' : 'PUT' }).catch(() => null);
    router.refresh();
  };

  if (!signedIn) {
    return (
      <main className="mx-auto flex max-w-md flex-col gap-4 px-4 py-10">
        <h1 className="text-xl font-bold text-content-primary">{registering ? 'إنشاء حساب' : 'تسجيل الدخول'}</h1>
        <div className="flex flex-col gap-3 rounded-lg border border-border bg-surface p-4">
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            البريد الإلكتروني
            <input dir="ltr" value={email} onChange={(event) => setEmail(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
          </label>
          <label className="flex flex-col gap-1 text-xs text-content-secondary">
            كلمة المرور
            <input dir="ltr" type="password" value={password} onChange={(event) => setPassword(event.target.value)} className="rounded-md border border-border px-3 py-2 text-sm" />
          </label>
          {error ? <p className="text-sm text-danger-600">{error}</p> : null}
          <button type="button" onClick={signIn} disabled={busy || !email || !password} className="rounded-md bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white disabled:bg-neutral-300">
            {busy ? 'جارٍ…' : registering ? 'إنشاء الحساب' : 'دخول'}
          </button>
          <button
            type="button"
            onClick={() => {
              setRegistering(!registering);
              setError(null);
            }}
            className="text-center text-xs text-brand-600 hover:underline"
          >
            {registering ? 'عندي حساب بالفعل — تسجيل الدخول' : 'لسه ماعندكش حساب؟ اعمل حساب جديد'}
          </button>
        </div>
      </main>
    );
  }

  return (
    <main className="mx-auto flex max-w-[1320px] flex-col gap-4 px-4 py-4">
      <div className="flex items-center justify-between">
        <h1 className="text-xl font-bold text-content-primary">حسابي</h1>
        <button type="button" onClick={signOut} className="text-sm text-content-secondary hover:text-danger-600">تسجيل الخروج</button>
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <section className="rounded-lg border border-border bg-surface p-4">
          <p className="mb-2 text-sm font-semibold text-content-primary">بياناتي</p>
          <p className="text-sm">{profile?.userName}</p>
          {profile?.email ? <p className="text-sm text-content-secondary" dir="ltr">{profile.email}</p> : null}
          {profile?.phone ? <p className="text-sm text-content-secondary" dir="ltr">{profile.phone}</p> : null}
          {profile ? <p className="mt-2 text-xs text-content-muted">عضو معانا من {formatDate(profile.createdAt)}</p> : null}
        </section>

        <section className="flex flex-col gap-2 rounded-lg border border-border bg-surface p-4 lg:col-span-2">
          <p className="text-sm font-semibold text-content-primary">عناويني</p>

          {addresses.length === 0 ? <p className="text-xs text-content-muted">لا توجد عناوين محفوظة بعد.</p> : null}

          <ul className="flex flex-col gap-2">
            {addresses.map((address) => (
              <li key={address.id} className="flex items-start gap-2 rounded-md border border-border p-2 text-sm">
                <div className="flex-1">
                  <span className="block">{address.label ?? 'عنوان'}{address.isDefault ? ' — الافتراضي' : ''}</span>
                  <span className="block text-xs text-content-secondary">{address.fullName} · {address.phone}</span>
                  <span className="block text-xs text-content-secondary">{address.city}{address.area ? ` — ${address.area}` : ''} · {address.addressLine}</span>
                </div>
                <button
                  type="button"
                  className="text-xs text-brand-600"
                  onClick={() => {
                    setEditing(address.id);
                    setForm({
                      label: address.label ?? '',
                      fullName: address.fullName,
                      phone: address.phone,
                      city: address.city,
                      area: address.area ?? '',
                      addressLine: address.addressLine,
                      isDefault: address.isDefault
                    });
                  }}
                >
                  تعديل
                </button>
                <button type="button" className="text-xs text-danger-600" onClick={() => removeAddress(address.id)}>حذف</button>
              </li>
            ))}
          </ul>

          <div className="mt-2 grid grid-cols-1 gap-2 sm:grid-cols-2">
            <input placeholder="الاسم" value={form.fullName} onChange={(event) => setForm({ ...form, fullName: event.target.value })} className="rounded-md border border-border px-3 py-2 text-sm" />
            <input placeholder="الموبايل" dir="ltr" value={form.phone} onChange={(event) => setForm({ ...form, phone: event.target.value })} className="rounded-md border border-border px-3 py-2 text-sm" />
            <input placeholder="المدينة" value={form.city} onChange={(event) => setForm({ ...form, city: event.target.value })} className="rounded-md border border-border px-3 py-2 text-sm" />
            <input placeholder="المنطقة" value={form.area} onChange={(event) => setForm({ ...form, area: event.target.value })} className="rounded-md border border-border px-3 py-2 text-sm" />
            <input placeholder="العنوان" value={form.addressLine} onChange={(event) => setForm({ ...form, addressLine: event.target.value })} className="rounded-md border border-border px-3 py-2 text-sm sm:col-span-2" />
            <label className="flex items-center gap-2 text-xs text-content-secondary">
              <input type="checkbox" checked={form.isDefault} onChange={(event) => setForm({ ...form, isDefault: event.target.checked })} />
              العنوان الافتراضي
            </label>
            <button type="button" onClick={saveAddress} className="rounded-md bg-brand-600 px-4 py-2 text-sm font-semibold text-white">
              {editing ? 'حفظ التعديل' : 'إضافة عنوان'}
            </button>
          </div>
        </section>

        <section className="flex flex-col gap-2 rounded-lg border border-border bg-surface p-4 lg:col-span-2">
          <p className="text-sm font-semibold text-content-primary">طلباتي</p>
          {orders.length === 0 ? <p className="text-xs text-content-muted">لا توجد طلبات بعد.</p> : null}
          <ul className="flex flex-col gap-2">
            {orders.map((order) => (
              <li key={order.orderNumber} className="flex items-center gap-2 rounded-md border border-border p-2 text-sm">
                <Link href={`/track?orderNumber=${order.orderNumber}`} className="font-mono text-xs text-brand-600 hover:underline" dir="ltr">
                  {order.orderNumber}
                </Link>
                <span className="text-xs text-content-secondary" dir="ltr">{formatDate(order.createdAt)}</span>
                <span className="text-xs text-content-secondary">{STATUS_LABEL[order.status] ?? order.status}</span>
                <span className="ms-auto font-semibold">{formatMoney(order.total)}</span>
              </li>
            ))}
          </ul>
        </section>

        <section className="flex flex-col gap-2 rounded-lg border border-border bg-surface p-4">
          <p className="text-sm font-semibold text-content-primary">المفضلة</p>
          {wishlist.length === 0 ? <p className="text-xs text-content-muted">لا توجد منتجات محفوظة.</p> : null}
          <ul className="flex flex-col gap-2">
            {wishlist.map((item) => (
              <li key={item.productId} className="flex items-center gap-2 text-sm">
                <Link href={`/p/${item.slug}`} className="flex-1 hover:text-brand-600">{item.nameAr}</Link>
                <span className="font-semibold text-danger-600">{formatMoney(item.salePrice)}</span>
                <button type="button" className="text-xs text-content-secondary" onClick={() => toggleWishlist(item.productId, true)}>إزالة</button>
              </li>
            ))}
          </ul>
        </section>
      </div>
    </main>
  );
}
