'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { Button, Card, Input } from '@shop/ui';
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
      <Card className="w-full max-w-sm p-6">
        <form onSubmit={onSubmit}>
          <h1 className="mb-6 text-xl font-semibold text-content-primary">{t('auth.title')}</h1>

          <label className="mb-4 block">
            <span className="mb-1 block text-sm text-content-secondary">{t('auth.email')}</span>
            <Input
              type="email"
              name="email"
              dir="ltr"
              autoComplete="username"
              required
              value={email}
              invalid={Boolean(error)}
              onChange={(event) => setEmail(event.target.value)}
            />
          </label>

          <label className="mb-4 block">
            <span className="mb-1 block text-sm text-content-secondary">{t('auth.password')}</span>
            <Input
              type="password"
              name="password"
              dir="ltr"
              autoComplete="current-password"
              required
              value={password}
              invalid={Boolean(error)}
              onChange={(event) => setPassword(event.target.value)}
            />
          </label>

          {error ? (
            <p role="alert" className="mb-4 text-sm text-danger-600">
              {error}
            </p>
          ) : null}

          <Button type="submit" loading={busy} className="w-full">
            {t('auth.submit')}
          </Button>
        </form>
      </Card>
    </main>
  );
}
