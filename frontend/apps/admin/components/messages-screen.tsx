'use client';

import { useRouter } from 'next/navigation';
import { Badge, Button, Card, formatDateTime } from '@shop/ui';

type Message = { id: string; name: string; phone: string | null; email: string | null; message: string; isRead: boolean; createdAt: string };

/** T504: what people send through the contact form, newest first. */
export function MessagesScreen({ messages }: { messages: Message[] }) {
  const router = useRouter();

  const markRead = async (id: string) => {
    await fetch(`/api/admin/contact-messages/${id}/read`, { method: 'PATCH' }).catch(() => null);
    router.refresh();
  };

  return (
    <div className="flex flex-col gap-4">
      <h1 className="text-xl font-semibold text-content-primary">رسائل اتصل بنا</h1>

      {messages.length === 0 ? (
        <Card className="p-6 text-center text-sm text-content-muted">لا توجد رسائل.</Card>
      ) : (
        <div className="flex flex-col gap-2">
          {messages.map((message) => (
            <Card key={message.id} className="flex flex-col gap-2 p-4">
              <div className="flex items-center gap-2">
                <span className="text-sm font-semibold">{message.name}</span>
                {message.phone ? <span className="text-xs text-content-secondary" dir="ltr">{message.phone}</span> : null}
                {message.email ? <span className="text-xs text-content-secondary" dir="ltr">{message.email}</span> : null}
                <span className="ms-auto text-xs text-content-muted" dir="ltr">{formatDateTime(message.createdAt)}</span>
                <Badge variant={message.isRead ? 'neutral' : 'warning'}>{message.isRead ? 'مقروءة' : 'جديدة'}</Badge>
              </div>
              <p className="text-sm text-content-primary">{message.message}</p>
              {!message.isRead ? (
                <div>
                  <Button size="sm" variant="secondary" onClick={() => markRead(message.id)}>تمييز كمقروءة</Button>
                </div>
              ) : null}
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
