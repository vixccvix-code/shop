import Link from 'next/link';
import { menuHref, type CategoryNode, type ContactBlock, type MenuNode } from '@/lib/catalog';
import type { PublicIdentity } from '@/lib/theme';

/**
 * 04 §3: about, customer service, categories, social, payment. Cash on delivery only (BR-9), and no
 * mention of tax anywhere, which is also BR-9.
 */
export function SiteFooter({ identity, categories, footerOne, footerTwo, contact }: { identity: PublicIdentity; categories: CategoryNode[]; footerOne: MenuNode[]; footerTwo: MenuNode[]; contact?: ContactBlock }) {
  return (
    <footer className="mt-10 border-t border-border bg-surface">
      <div className="mx-auto grid max-w-[1320px] grid-cols-2 gap-6 px-4 py-8 md:grid-cols-5">
        <div>
          <p className="mb-2 text-base font-bold text-content-primary">{identity.storeName}</p>
          <p className="text-sm text-content-secondary">متجر عربي يبيع بالعربي، والتوصيل لكل المحافظات.</p>

          {contact && (contact.phone || contact.whatsApp || contact.email) ? (
            <ul className="mt-3 flex flex-col gap-1 text-sm text-content-secondary">
              {contact.phone ? (
                <li>
                  <a href={`tel:${contact.phone}`} dir="ltr" className="hover:text-brand-600">{contact.phone}</a>
                </li>
              ) : null}
              {contact.whatsApp ? (
                <li>
                  <a href={`https://wa.me/${contact.whatsApp.replace(/\D/g, '')}`} dir="ltr" className="hover:text-brand-600">واتساب</a>
                </li>
              ) : null}
              {contact.email ? (
                <li>
                  <a href={`mailto:${contact.email}`} dir="ltr" className="hover:text-brand-600">{contact.email}</a>
                </li>
              ) : null}
              {contact.workingHours ? <li>{contact.workingHours}</li> : null}
            </ul>
          ) : null}
        </div>

        <div>
          <p className="mb-2 text-sm font-semibold text-content-primary">خدمة العملاء</p>
          <ul className="flex flex-col gap-1 text-sm text-content-secondary">
            {footerOne.length === 0 ? (
              <li><Link href="/p/shipping" className="hover:text-brand-600">التوصيل</Link></li>
            ) : (
              footerOne.map((item) => (
                <li key={item.id}>
                  <a href={menuHref(item)} className="hover:text-brand-600">{item.labelAr}</a>
                </li>
              ))
            )}
          </ul>
        </div>

        <div>
          <p className="mb-2 text-sm font-semibold text-content-primary">روابط</p>
          <ul className="flex flex-col gap-1 text-sm text-content-secondary">
            {footerTwo.map((item) => (
              <li key={item.id}>
                <a href={menuHref(item)} className="hover:text-brand-600">{item.labelAr}</a>
              </li>
            ))}
          </ul>
        </div>

        <div>
          <p className="mb-2 text-sm font-semibold text-content-primary">الأقسام</p>
          <ul className="flex flex-col gap-1 text-sm text-content-secondary">
            {categories.slice(0, 5).map((category) => (
              <li key={category.id}>
                <Link href={`/c/${category.slug}`} className="hover:text-brand-600">
                  {category.nameAr}
                </Link>
              </li>
            ))}
          </ul>
        </div>

        <div>
          <p className="mb-2 text-sm font-semibold text-content-primary">تابعنا</p>
          <div className="flex gap-3 text-sm text-content-secondary">
            <span>فيسبوك</span>
            <span>إنستجرام</span>
            <span>واتساب</span>
          </div>
          <p className="mt-4 text-sm text-content-secondary">طرق الدفع: الدفع عند الاستلام</p>
        </div>
      </div>

      <div className="border-t border-border py-3 text-center text-xs text-content-muted">
        جميع الحقوق محفوظة {identity.storeName} {new Date().getFullYear()}
      </div>
    </footer>
  );
}
