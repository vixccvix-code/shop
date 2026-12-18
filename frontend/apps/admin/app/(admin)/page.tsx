import { Card, CardBody, CardTitle } from '@shop/ui';
import { t } from '@shop/i18n';

/** T105 lands the shell; the dashboard cards themselves are T106 onward. */
export default function AdminHomePage() {
  return (
    <div className="flex flex-col gap-4">
      <Card className="p-6">
        <CardTitle>{t('admin.shellPlaceholder')}</CardTitle>
        <CardBody className="mt-2">الهيكل جاهز: القائمة الجانبية، الشريط العلوي، مسار التنقل، وبحث ⌘K.</CardBody>
      </Card>
    </div>
  );
}
