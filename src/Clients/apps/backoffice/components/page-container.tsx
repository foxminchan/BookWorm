import type React from "react";

import { PageHeader } from "@/components/page-header";

type BreadcrumbItem = {
  label: string;
  href?: string;
  isActive?: boolean;
};

type PageContainerProps = Readonly<{
  title: string;
  description?: string;
  breadcrumbs: BreadcrumbItem[];
  action?: React.ReactNode;
  children: React.ReactNode;
}>;

/**
 * Page wrapper combining breadcrumbs, header, action slot, and content spacing.
 * @param props - Container props.
 * @param props.title - Main page heading displayed in `PageHeader`.
 * @param props.description - Optional subtitle shown below the heading.
 * @param props.breadcrumbs - Ordered breadcrumb entries for navigation context.
 * @param props.action - Optional header action element rendered on the right.
 * @param props.children - Main page body content.
 * @returns The wrapped page layout element.
 */
export function PageContainer({
  title,
  description,
  breadcrumbs,
  action,
  children,
}: PageContainerProps) {
  return (
    <div className="space-y-6">
      <PageHeader
        title={title}
        description={description}
        breadcrumbs={breadcrumbs}
        action={action}
      />
      {children}
    </div>
  );
}
