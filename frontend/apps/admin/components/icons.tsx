import type { SVGProps } from 'react';

/**
 * T105 needs icons for the shell. They are inline SVG rather than an icon package: one dependency
 * fewer, and every stroke comes from currentColor so the token colours still decide.
 */
type IconProps = SVGProps<SVGSVGElement>;

const base = (props: IconProps) => ({
  width: 20,
  height: 20,
  viewBox: '0 0 24 24',
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 1.8,
  strokeLinecap: 'round' as const,
  strokeLinejoin: 'round' as const,
  ...props
});

export const HomeIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M3 10.5 12 3l9 7.5" /><path d="M5 9.5V21h14V9.5" /></svg>
);

export const OrdersIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M6 3h9l4 4v14H6z" /><path d="M9 12h7M9 16h7" /></svg>
);

export const CustomersIcon = (props: IconProps) => (
  <svg {...base(props)}><circle cx="9" cy="8" r="3.2" /><path d="M3.5 20c0-3 2.5-5 5.5-5s5.5 2 5.5 5" /><path d="M16 11a3 3 0 1 0 0-6" /><path d="M17 20c0-2.2-.8-3.9-2-5" /></svg>
);

export const CouponsIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M3 8a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2 2 2 0 0 0 0 4 2 2 0 0 1-2 2H5a2 2 0 0 1-2-2 2 2 0 0 0 0-4z" /><path d="M12 6v2M12 12v2M12 16v2" /></svg>
);

export const ProductsIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 8l8-4 8 4v8l-8 4-8-4z" /><path d="M4 8l8 4 8-4M12 12v8" /></svg>
);

export const CategoriesIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 5h7v6H4zM13 5h7v6h-7zM4 13h7v6H4zM13 13h7v6h-7z" /></svg>
);

export const BrandsIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M12 3l2.6 5.6 6.1.8-4.5 4.2 1.1 6-5.3-3-5.3 3 1.1-6L3.3 9.4l6.1-.8z" /></svg>
);

export const InventoryIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 7h16v13H4z" /><path d="M4 11h16M9 7V4h6v3" /></svg>
);

export const LayoutIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 4h16v6H4zM4 14h9v6H4zM16 14h4v6h-4z" /></svg>
);

export const BannerIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M3 6h18v9H3z" /><path d="M8 19h8" /></svg>
);

export const MenuIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 7h16M4 12h16M4 17h16" /></svg>
);

export const PagesIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M6 3h8l4 4v14H6z" /><path d="M9 12h6M9 16h6" /></svg>
);

export const ReportsIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 20V4" /><path d="M8 20v-7M13 20V8M18 20v-4" /></svg>
);

export const ShippingIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M3 8h11v8H3zM14 11h4l3 3v2h-7z" /><circle cx="7" cy="18" r="1.6" /><circle cx="17" cy="18" r="1.6" /></svg>
);

export const SettingsIcon = (props: IconProps) => (
  <svg {...base(props)}><circle cx="12" cy="12" r="3" /><path d="M12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1" /></svg>
);

export const UsersIcon = (props: IconProps) => (
  <svg {...base(props)}><circle cx="12" cy="8" r="3" /><path d="M6 20c0-3 2.7-5 6-5s6 2 6 5" /></svg>
);

export const ActivityIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M3 12h4l2-6 4 12 2-6h6" /></svg>
);

export const BellIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M6 9a6 6 0 1 1 12 0c0 4 1.5 5.5 1.5 5.5h-15S6 13 6 9z" /><path d="M10 18a2 2 0 0 0 4 0" /></svg>
);

export const SearchIcon = (props: IconProps) => (
  <svg {...base(props)}><circle cx="11" cy="11" r="6.5" /><path d="M16 16l4.5 4.5" /></svg>
);

export const CollapseIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M4 7h16M4 12h10M4 17h16" /><path d="M17 9l3 3-3 3" /></svg>
);

export const ChevronIcon = (props: IconProps) => (
  <svg {...base(props)}><path d="M9 6l6 6-6 6" /></svg>
);

export const UserIcon = (props: IconProps) => (
  <svg {...base(props)}><circle cx="12" cy="8" r="3.4" /><path d="M5 20c0-3.3 3.1-5.5 7-5.5s7 2.2 7 5.5" /></svg>
);
