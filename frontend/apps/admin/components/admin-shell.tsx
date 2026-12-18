'use client';

import { useState } from 'react';
import { cn } from '@shop/ui';
import { Sidebar } from './sidebar';
import { Topbar } from './topbar';

/**
 * 05 §1: the shell. The sidebar sits on the right because the app is RTL; on narrow screens it
 * becomes a drawer over the content rather than squeezing it.
 */
export function AdminShell({ userEmail, children }: { userEmail: string; children: React.ReactNode }) {
  const [collapsed, setCollapsed] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);

  return (
    <div className="flex h-screen bg-page">
      {/* The document is RTL, so flex-row already places the sidebar on the right, which is the
          side 05 §1 names ("الاتجاه RTL (الـ Sidebar على اليمين)"). */}
      <aside className="hidden shrink-0 border-e border-border md:block">
        <Sidebar collapsed={collapsed} />
      </aside>

      {drawerOpen ? (
        <div className="fixed inset-0 z-drawer flex flex-row-reverse md:hidden">
          <button
            type="button"
            aria-label="إغلاق القائمة"
            className="flex-1 bg-neutral-900/40"
            onClick={() => setDrawerOpen(false)}
          />
          <Sidebar collapsed={false} onNavigate={() => setDrawerOpen(false)} />
        </div>
      ) : null}

      <div className="flex min-w-0 flex-1 flex-col">
        <Topbar
          userEmail={userEmail}
          onToggleSidebar={() => {
            // Below the tablet breakpoint the sidebar is a drawer, above it the collapse is real.
            if (window.matchMedia('(max-width: 767px)').matches) {
              setDrawerOpen((open) => !open);
            } else {
              setCollapsed((value) => !value);
            }
          }}
        />

        <main className={cn('flex-1 overflow-y-auto p-6')}>{children}</main>
      </div>
    </div>
  );
}
