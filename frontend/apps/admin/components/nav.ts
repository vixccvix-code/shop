import type { ComponentType, SVGProps } from 'react';
import {
  ActivityIcon,
  BannerIcon,
  BrandsIcon,
  CategoriesIcon,
  CouponsIcon,
  CustomersIcon,
  HomeIcon,
  InventoryIcon,
  LayoutIcon,
  MenuIcon,
  OrdersIcon,
  PagesIcon,
  ProductsIcon,
  ReportsIcon,
  SettingsIcon,
  ShippingIcon,
  UsersIcon
} from './icons';

export type NavItem = {
  href: string;
  label: string;
  Icon: ComponentType<SVGProps<SVGSVGElement>>;
};

export type NavGroup = {
  title: string;
  items: NavItem[];
};

/** 05 §2: the sidebar items in the order the spec lists them. */
export const navGroups: NavGroup[] = [
  {
    title: 'عام',
    items: [{ href: '/', label: 'لوحة التحكم', Icon: HomeIcon }]
  },
  {
    title: 'المبيعات',
    items: [
      { href: '/orders', label: 'الطلبات', Icon: OrdersIcon },
      { href: '/customers', label: 'العملاء', Icon: CustomersIcon },
      { href: '/coupons', label: 'الكوبونات', Icon: CouponsIcon }
    ]
  },
  {
    title: 'الكتالوج',
    items: [
      { href: '/products', label: 'المنتجات', Icon: ProductsIcon },
      { href: '/categories', label: 'الأقسام', Icon: CategoriesIcon },
      { href: '/brands', label: 'البراندات', Icon: BrandsIcon },
      { href: '/inventory', label: 'المخزون', Icon: InventoryIcon }
    ]
  },
  {
    title: 'الواجهة',
    items: [
      { href: '/home-builder', label: 'الصفحة الرئيسية', Icon: LayoutIcon },
      { href: '/banners', label: 'البانرز', Icon: BannerIcon },
      { href: '/menus', label: 'القوائم', Icon: MenuIcon },
      { href: '/pages', label: 'الصفحات الثابتة', Icon: PagesIcon }
    ]
  },
  {
    title: 'التقارير',
    items: [
      { href: '/reports/sales', label: 'المبيعات', Icon: ReportsIcon },
      { href: '/reports/products', label: 'المنتجات', Icon: ReportsIcon },
      { href: '/reports/inventory', label: 'المخزون', Icon: ReportsIcon }
    ]
  },
  {
    title: 'النظام',
    items: [
      { href: '/shipping', label: 'الشحن', Icon: ShippingIcon },
      { href: '/settings', label: 'الإعدادات', Icon: SettingsIcon },
      { href: '/users', label: 'المستخدمون والصلاحيات', Icon: UsersIcon },
      { href: '/activity', label: 'سجل النشاط', Icon: ActivityIcon }
    ]
  }
];

export const allNavItems: NavItem[] = navGroups.flatMap((group) => group.items);
