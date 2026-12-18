import { Card, CardBody, CardTitle } from '@shop/ui';
import { t } from '@shop/i18n';

/**
 * T010: an empty authenticated shell. The real AdminShell, sidebar and topbar arrive in T105.
 */
export default function AdminHomePage() {
  return (
    <main className="flex min-h-screen items-center justify-center p-6">
      <Card className="max-w-md p-6 text-center">
        <CardTitle>{t('admin.shellPlaceholder')}</CardTitle>
        <CardBody className="mt-2">{t('auth.title')}</CardBody>
      </Card>
    </main>
  );
}
