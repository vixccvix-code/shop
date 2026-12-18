import { Card } from '@shop/ui';
import { ContactSettingsScreen } from '@/components/contact-settings-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Contact = { phone: string | null; whatsApp: string | null; email: string | null; address: string | null; workingHours: string | null };

/** T504: the contact block's screen. */
export default async function ContactSettingsPage() {
  const contact = await apiFetch<Contact>('/api/v1/admin/settings/contact');

  if (contact === null) {
    return <Card className="p-6">تعذر تحميل بيانات التواصل.</Card>;
  }

  return <ContactSettingsScreen contact={contact} />;
}
