import { t } from '@shop/i18n';

/**
 * T010: an empty authenticated shell. The real AdminShell, sidebar and topbar arrive in T105.
 */
export default function AdminHomePage() {
  return (
    <main className="flex min-h-screen items-center justify-center p-6">
      <div className="rounded-lg border border-border bg-surface p-6 text-center shadow-e1">
        <h1 className="text-xl font-semibold">{t('admin.shellPlaceholder')}</h1>
      </div>
    </main>
  );
}
