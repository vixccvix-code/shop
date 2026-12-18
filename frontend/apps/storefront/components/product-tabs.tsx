'use client';

import { useState } from 'react';
import type { ProductSpecification, StaticPage } from '@/lib/products';

/**
 * 04 §2.6: الوصف / المواصفات / الشحن والاسترجاع. The specifications tab disappears when the product has
 * none, and the shipping tab shows the two static pages rather than anything stored on the product.
 */
export function ProductTabs({
  description,
  specifications,
  shipping,
  returns
}: {
  description: string | null;
  specifications: ProductSpecification[];
  shipping: StaticPage | null;
  returns: StaticPage | null;
}) {
  const tabs = [
    { id: 'description', label: 'الوصف' },
    ...(specifications.length > 0 ? [{ id: 'specs', label: 'المواصفات' }] : []),
    { id: 'shipping', label: 'الشحن والاسترجاع' }
  ];

  const [active, setActive] = useState<string>(tabs[0]?.id ?? 'description');

  return (
    <section className="rounded-lg border border-border bg-surface">
      <div className="flex gap-1 border-b border-border px-2">
        {tabs.map((tab) => (
          <button
            key={tab.id}
            type="button"
            onClick={() => setActive(tab.id)}
            aria-selected={active === tab.id}
            className={`border-b-2 px-3 py-2 text-sm ${active === tab.id ? 'border-brand-600 font-semibold text-brand-600' : 'border-transparent text-content-secondary'}`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      <div className="p-4 text-sm leading-6 text-content-primary">
        {active === 'description' ? <p className="whitespace-pre-line">{description ?? 'لا يوجد وصف بعد.'}</p> : null}

        {active === 'specs' ? (
          <table className="w-full text-sm">
            <tbody>
              {specifications.map((specification) => (
                <tr key={specification.labelAr} className="border-b border-border last:border-0">
                  <th className="w-[10rem] py-1.5 text-start font-medium text-content-secondary">{specification.labelAr}</th>
                  <td className="py-1.5">{specification.valueAr}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : null}

        {active === 'shipping' ? (
          <div className="flex flex-col gap-4">
            <div>
              <h3 className="mb-1 text-sm font-semibold text-content-primary">{shipping?.titleAr ?? 'الشحن والتوصيل'}</h3>
              <p className="whitespace-pre-line text-content-secondary">{shipping?.contentAr ?? 'تفاصيل الشحن غير متاحة الآن.'}</p>
            </div>
            <div>
              <h3 className="mb-1 text-sm font-semibold text-content-primary">{returns?.titleAr ?? 'الاستبدال والاسترجاع'}</h3>
              <p className="whitespace-pre-line text-content-secondary">{returns?.contentAr ?? 'تفاصيل الاسترجاع غير متاحة الآن.'}</p>
            </div>
          </div>
        ) : null}
      </div>
    </section>
  );
}
