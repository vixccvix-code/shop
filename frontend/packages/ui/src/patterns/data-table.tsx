'use client';

import { useId, type ReactNode } from 'react';
import { cn } from '../lib/cn';
import { Checkbox } from '../primitives/checkbox';
import { Skeleton } from '../primitives/skeleton';

export type SortDirection = 'asc' | 'desc';

export type DataTableColumn<Row> = {
  key: string;
  header: string;
  render: (row: Row) => ReactNode;
  sortable?: boolean;
  /** Extra classes for the cell, for column widths and alignment. */
  className?: string;
};

export type DataTablePagination = {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
  onPageSizeChange?: (pageSize: number) => void;
  pageSizeOptions?: number[];
};

export type DataTableProps<Row> = {
  columns: DataTableColumn<Row>[];
  rows: Row[];
  getRowId: (row: Row) => string;
  /** T106: the loading state is skeleton rows, not a spinner, so the layout does not jump. */
  loading?: boolean;
  skeletonRows?: number;
  /** T106: the empty state says what is missing and, when it can, offers the next step. */
  emptyTitle?: string;
  emptyDescription?: string;
  emptyAction?: ReactNode;
  /** T106: selection is optional; when the handler is absent the checkbox column is not rendered. */
  selectedIds?: string[];
  onSelectionChange?: (ids: string[]) => void;
  sortKey?: string;
  sortDirection?: SortDirection;
  onSortChange?: (key: string, direction: SortDirection) => void;
  pagination?: DataTablePagination;
  /** Rows can carry their own row-level actions; they render in a trailing cell. */
  rowActions?: (row: Row) => ReactNode;
  rowActionsHeader?: string;
  caption?: string;
  className?: string;
};

/**
 * T106: the table every admin list uses. It owns the four things every list was going to
 * re-implement — sorting, selection, pagination and the loading/empty states — and leaves what a
 * cell contains to the caller.
 */
export function DataTable<Row>({
  columns,
  rows,
  getRowId,
  loading = false,
  skeletonRows = 5,
  emptyTitle = 'لا يوجد شيء هنا بعد',
  emptyDescription,
  emptyAction,
  selectedIds,
  onSelectionChange,
  sortKey,
  sortDirection = 'asc',
  onSortChange,
  pagination,
  rowActions,
  rowActionsHeader,
  caption,
  className
}: DataTableProps<Row>) {
  const selectable = Boolean(onSelectionChange);
  const selected = new Set(selectedIds ?? []);
  const pageIds = rows.map(getRowId);
  const allOnPageSelected = pageIds.length > 0 && pageIds.every((id) => selected.has(id));
  const someOnPageSelected = pageIds.some((id) => selected.has(id)) && !allOnPageSelected;
  const headingId = useId();

  const toggleAll = () => {
    if (!onSelectionChange) {
      return;
    }

    onSelectionChange(
      allOnPageSelected
        ? (selectedIds ?? []).filter((id) => !pageIds.includes(id))
        : Array.from(new Set([...(selectedIds ?? []), ...pageIds]))
    );
  };

  const toggleRow = (id: string) => {
    if (!onSelectionChange) {
      return;
    }

    const next = new Set(selectedIds ?? []);

    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
    }

    onSelectionChange(Array.from(next));
  };

  const sortIndicator = (key: string) => {
    if (sortKey !== key) {
      return <span aria-hidden="true" className="text-content-muted">↕</span>;
    }

    return <span aria-hidden="true">{sortDirection === 'asc' ? '↑' : '↓'}</span>;
  };

  const totalPages = pagination ? Math.max(1, Math.ceil(pagination.total / pagination.pageSize)) : 1;

  return (
    <div className={cn('flex flex-col gap-3', className)}>
      <div className="overflow-x-auto rounded-lg border border-border bg-surface">
        <table className="w-full border-collapse text-right text-sm" aria-labelledby={caption ? headingId : undefined}>
          {caption ? (
            <caption id={headingId} className="sr-only">
              {caption}
            </caption>
          ) : null}

          <thead>
            <tr className="border-b border-border bg-page">
              {selectable ? (
                <th scope="col" className="w-12 px-3 py-2">
                  <Checkbox
                    ariaLabel="تحديد كل الصفوف في هذه الصفحة"
                    checked={allOnPageSelected}
                    indeterminate={someOnPageSelected}
                    onCheckedChange={toggleAll}
                  />
                </th>
              ) : null}

              {columns.map((column) => (
                <th
                  key={column.key}
                  scope="col"
                  className={cn('whitespace-nowrap px-3 py-2 font-medium text-content-secondary', column.className)}
                  aria-sort={sortKey === column.key ? (sortDirection === 'asc' ? 'ascending' : 'descending') : undefined}
                >
                  {column.sortable && onSortChange ? (
                    <button
                      type="button"
                      onClick={() => onSortChange(column.key, sortKey === column.key && sortDirection === 'asc' ? 'desc' : 'asc')}
                      className="inline-flex items-center gap-1 hover:text-content-primary"
                    >
                      {column.header}
                      {sortIndicator(column.key)}
                    </button>
                  ) : (
                    column.header
                  )}
                </th>
              ))}

              {rowActions ? (
                <th scope="col" className="w-16 px-3 py-2 font-medium text-content-secondary">
                  {rowActionsHeader ?? ''}
                </th>
              ) : null}
            </tr>
          </thead>

          <tbody>
            {loading
              ? Array.from({ length: skeletonRows }).map((_, rowIndex) => (
                  <tr key={`skeleton-${rowIndex}`} className="border-b border-border last:border-0">
                    {selectable ? (
                      <td className="px-3 py-3">
                        <Skeleton className="h-4 w-4" />
                      </td>
                    ) : null}
                    {columns.map((column) => (
                      <td key={column.key} className="px-3 py-3">
                        <Skeleton className="h-4 w-full max-w-[160px]" />
                      </td>
                    ))}
                    {rowActions ? (
                      <td className="px-3 py-3">
                        <Skeleton className="h-4 w-8" />
                      </td>
                    ) : null}
                  </tr>
                ))
              : rows.map((row) => {
                  const id = getRowId(row);
                  const isSelected = selected.has(id);

                  return (
                    <tr
                      key={id}
                      className={cn('border-b border-border last:border-0', isSelected && 'bg-brand-50/40')}
                    >
                      {selectable ? (
                        <td className="px-3 py-3">
                          <Checkbox
                            ariaLabel={`تحديد الصف ${id}`}
                            checked={isSelected}
                            onCheckedChange={() => toggleRow(id)}
                          />
                        </td>
                      ) : null}

                      {columns.map((column) => (
                        <td key={column.key} className={cn('px-3 py-3 text-content-primary', column.className)}>
                          {column.render(row)}
                        </td>
                      ))}

                      {rowActions ? <td className="px-3 py-3">{rowActions(row)}</td> : null}
                    </tr>
                  );
                })}
          </tbody>
        </table>

        {!loading && rows.length === 0 ? (
          <div className="flex flex-col items-center gap-2 px-4 py-12 text-center">
            <p className="text-base font-medium text-content-primary">{emptyTitle}</p>
            {emptyDescription ? <p className="text-sm text-content-secondary">{emptyDescription}</p> : null}
            {emptyAction}
          </div>
        ) : null}
      </div>

      {pagination ? (
        <div className="flex flex-wrap items-center justify-between gap-3 text-sm text-content-secondary">
          <span>
            صفحة {pagination.page} من {totalPages} · {pagination.total} سجل
          </span>

          <div className="flex items-center gap-2">
            {pagination.onPageSizeChange ? (
              <label className="flex items-center gap-1">
                <span>لكل صفحة</span>
                <select
                  value={pagination.pageSize}
                  onChange={(event) => pagination.onPageSizeChange?.(Number(event.target.value))}
                  className="rounded-sm border border-border bg-surface px-2 py-1 text-content-primary"
                >
                  {(pagination.pageSizeOptions ?? [10, 20, 50, 100]).map((size) => (
                    <option key={size} value={size}>
                      {size}
                    </option>
                  ))}
                </select>
              </label>
            ) : null}

            <button
              type="button"
              onClick={() => pagination.onPageChange(pagination.page - 1)}
              disabled={pagination.page <= 1}
              className="rounded-sm border border-border px-2 py-1 disabled:opacity-50"
            >
              السابق
            </button>
            <button
              type="button"
              onClick={() => pagination.onPageChange(pagination.page + 1)}
              disabled={pagination.page >= totalPages}
              className="rounded-sm border border-border px-2 py-1 disabled:opacity-50"
            >
              التالي
            </button>
          </div>
        </div>
      ) : null}
    </div>
  );
}
