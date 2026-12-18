'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { cn } from '@shop/ui';
import { navGroups } from './nav';

type SidebarProps = {
  collapsed: boolean;
  onNavigate?: () => void;
};

/**
 * 05 §1: 240px, logo on top, groups with small headings, the active item in brand-soft with
 * brand-700 text, collapsing to 72px of icons. RTL puts it on the right, which the shell does with
 * flex order rather than absolute positioning.
 */
export function Sidebar({ collapsed, onNavigate }: SidebarProps) {
  const pathname = usePathname();

  const isActive = (href: string) => (href === '/' ? pathname === '/' : pathname.startsWith(href));

  return (
    <nav
      aria-label="التنقل الرئيسي"
      className={cn(
        'flex h-full flex-col gap-6 overflow-y-auto border-border bg-surface py-4 transition-[width] duration-fast',
        collapsed ? 'w-[72px] px-2' : 'w-[240px] px-3'
      )}
    >
      <div className={cn('flex items-center gap-2 px-2', collapsed && 'justify-center px-0')}>
        <span className="flex h-8 w-8 items-center justify-center rounded-md bg-brand-600 text-base font-bold text-white">
          ش
        </span>
        {collapsed ? null : <span className="text-base font-semibold text-content-primary">لوحة المتجر</span>}
      </div>

      <div className="flex flex-col gap-5">
        {navGroups.map((group) => (
          <div key={group.title} className="flex flex-col gap-1">
            {collapsed ? (
              <span className="mx-2 mb-1 block h-px bg-border" aria-hidden="true" />
            ) : (
              <span className="px-2 pb-1 text-xs font-medium text-content-muted">{group.title}</span>
            )}

            {group.items.map((item) => {
              const active = isActive(item.href);

              return (
                <Link
                  key={item.href}
                  href={item.href}
                  onClick={onNavigate}
                  title={collapsed ? item.label : undefined}
                  aria-current={active ? 'page' : undefined}
                  className={cn(
                    'flex items-center gap-2 rounded-md px-2 py-2 text-sm transition-colors duration-fast',
                    collapsed && 'justify-center px-0',
                    active
                      ? 'bg-brand-50 font-medium text-brand-700'
                      : 'text-content-secondary hover:bg-subtle hover:text-content-primary'
                  )}
                >
                  <item.Icon className={cn('shrink-0', active ? 'text-brand-700' : 'text-content-muted')} />
                  {collapsed ? null : <span className="truncate">{item.label}</span>}
                </Link>
              );
            })}
          </div>
        ))}
      </div>
    </nav>
  );
}
