'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { cn } from '@shop/ui';
import { Breadcrumb } from './breadcrumb';
import { CommandPalette } from './command-palette';
import { BellIcon, ChevronIcon, CollapseIcon, UserIcon } from './icons';

type TopbarProps = {
  onToggleSidebar: () => void;
  userEmail: string;
};

/** 05 §1: collapse toggle, breadcrumb, ⌘K search, notification bell and the user menu. */
export function Topbar({ onToggleSidebar, userEmail }: TopbarProps) {
  const router = useRouter();
  const [menuOpen, setMenuOpen] = useState(false);
  const [busy, setBusy] = useState(false);

  async function signOut() {
    setBusy(true);
    await fetch('/api/session', { method: 'DELETE' }).catch(() => null);
    router.replace('/login');
    router.refresh();
  }

  return (
    <header className="flex h-14 items-center justify-between gap-4 border-b border-border bg-surface px-4">
      <div className="flex items-center gap-3">
        <button
          type="button"
          onClick={onToggleSidebar}
          className="rounded-md p-2 text-content-secondary hover:bg-subtle"
          aria-label="طي القائمة"
        >
          <CollapseIcon />
        </button>
        <Breadcrumb />
      </div>

      <div className="flex items-center gap-2">
        <CommandPalette />

        <button type="button" className="relative rounded-md p-2 text-content-secondary hover:bg-subtle" aria-label="الإشعارات">
          <BellIcon />
        </button>

        <div className="relative">
          <button
            type="button"
            onClick={() => setMenuOpen((open) => !open)}
            className="flex items-center gap-2 rounded-md px-2 py-1.5 text-sm text-content-secondary hover:bg-subtle"
            aria-expanded={menuOpen}
          >
            <span className="flex h-8 w-8 items-center justify-center rounded-full bg-subtle text-content-muted">
              <UserIcon width={18} height={18} />
            </span>
            <span className="hidden max-w-[12rem] truncate sm:inline" dir="ltr">
              {userEmail}
            </span>
            <ChevronIcon width={16} height={16} className={cn('transition-transform duration-fast', menuOpen && '-rotate-90')} />
          </button>

          {menuOpen ? (
            <div className="absolute left-0 top-full z-dropdown mt-1 w-[200px] rounded-md border border-border bg-surface p-1 shadow-e2">
              <button
                type="button"
                onClick={signOut}
                disabled={busy}
                className="w-full rounded-sm px-2 py-2 text-right text-sm text-danger-600 hover:bg-subtle disabled:opacity-50"
              >
                {busy ? 'جارٍ الخروج…' : 'تسجيل الخروج'}
              </button>
            </div>
          ) : null}
        </div>
      </div>
    </header>
  );
}
