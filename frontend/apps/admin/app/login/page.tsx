'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { t } from '@shop/i18n';

export default function LoginPage() {
  const router = useRouter();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError(null);

    const response = await fetch('/api/session', {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ email, password })
    }).catch(() => null);

    if (response?.ok) {
      router.replace('/');
      router.refresh();
      return;
    }

    setBusy(false);
    setError(t(response?.status === 403 ? 'auth.forbidden' : 'auth.invalid'));
  }

  return (
    <main className="flex min-h-screen items-center justify-center p-6">
      <form
        onSubmit={onSubmit}
        className="w-full max-w-sm rounded-lg border border-border bg-surface p-6 shadow-e1"
      >
        <h1 className="mb-6 text-xl font-semibold">{t('auth.title')}</h1>

        <label className="mb-4 block">
          <span className="mb-1 block text-sm text-content-secondary">{t('auth.email')}</span>
          <input
            type="email"
            name="email"
            dir="ltr"
            autoComplete="username"
            required
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            className="w-full rounded-md border border-border bg-page px-3 py-2 text-content-primary"
          />
        </label>

        <label className="mb-4 block">
          <span className="mb-1 block text-sm text-content-secondary">{t('auth.password')}</span>
          <input
            type="password"
            name="password"
            dir="ltr"
            autoComplete="current-password"
            required
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            className="w-full rounded-md border border-border bg-page px-3 py-2 text-content-primary"
          />
        </label>

        {error ? (
          <p role="alert" className="mb-4 text-sm text-danger">
            {error}
          </p>
        ) : null}

        <button
          type="submit"
          disabled={busy}
          className="w-full rounded-md bg-accent px-4 py-2 font-medium text-white disabled:opacity-60"
        >
          {busy ? t('common.loading') : t('auth.submit')}
        </button>
      </form>
    </main>
  );
}
