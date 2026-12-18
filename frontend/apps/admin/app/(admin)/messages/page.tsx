import { Card } from '@shop/ui';
import { MessagesScreen } from '@/components/messages-screen';
import { apiFetch } from '@/lib/api';

export const dynamic = 'force-dynamic';

type Message = { id: string; name: string; phone: string | null; email: string | null; message: string; isRead: boolean; createdAt: string };

/** T504: the contact messages screen. */
export default async function MessagesPage() {
  const messages = await apiFetch<Message[]>('/api/v1/admin/contact-messages');

  if (messages === null) {
    return <Card className="p-6">تعذر تحميل الرسائل.</Card>;
  }

  return <MessagesScreen messages={messages} />;
}
