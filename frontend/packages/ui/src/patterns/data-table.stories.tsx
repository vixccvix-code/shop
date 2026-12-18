import type { Meta, StoryObj } from '@storybook/react-vite';
import { useState } from 'react';
import { Badge } from '../primitives/badge';
import { DataTable, type DataTableColumn } from './data-table';

type Row = { id: string; name: string; price: string; stock: number; status: 'published' | 'draft' };

const rows: Row[] = [
  { id: '1', name: 'تي شيرت قطن', price: '44.85 ج.م', stock: 12, status: 'published' },
  { id: '2', name: 'بنطلون جينز', price: '250.00 ج.م', stock: 0, status: 'draft' },
  { id: '3', name: 'جاكيت شتوي', price: '899.00 ج.م', stock: 3, status: 'published' }
];

const columns: DataTableColumn<Row>[] = [
  { key: 'name', header: 'المنتج', render: (row) => row.name, sortable: true },
  { key: 'price', header: 'السعر', render: (row) => row.price, sortable: true },
  { key: 'stock', header: 'المخزون', render: (row) => row.stock },
  {
    key: 'status',
    header: 'الحالة',
    render: (row) => (
      <Badge variant={row.status === 'published' ? 'success' : 'neutral'}>
        {row.status === 'published' ? 'منشور' : 'مسودة'}
      </Badge>
    )
  }
];

// The component is generic, so the story file keeps a plain Meta and renders each case itself
// rather than letting Storybook infer the row type as unknown.
const meta = {
  title: 'Patterns/DataTable',
  parameters: { layout: 'padded' }
} satisfies Meta;

export default meta;
type Story = StoryObj<typeof meta>;

export const WithSelectionAndPaging: Story = {
  render: () => {
    const [selected, setSelected] = useState<string[]>(['2']);
    const [page, setPage] = useState(1);

    return (
      <DataTable
        columns={columns}
        rows={rows}
        getRowId={(row) => row.id}
        selectedIds={selected}
        onSelectionChange={setSelected}
        sortKey="price"
        sortDirection="asc"
        onSortChange={() => undefined}
        pagination={{ page, pageSize: 10, total: 42, onPageChange: setPage }}
        rowActions={() => <span className="text-content-muted">⋯</span>}
      />
    );
  }
};

export const Loading: Story = {
  render: () => (
    <DataTable columns={columns} rows={[]} getRowId={(row) => row.id} loading skeletonRows={4} />
  )
};

export const Empty: Story = {
  render: () => (
    <DataTable
      columns={columns}
      rows={[]}
      getRowId={(row) => row.id}
      emptyTitle="لا توجد منتجات بعد"
      emptyDescription="أضف أول منتج ليظهر هنا."
    />
  )
};
