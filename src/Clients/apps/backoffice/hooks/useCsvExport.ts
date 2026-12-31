"use client";

import { useCallback, useState } from "react";

import {
  apiClient,
  getProblemDetailsMessage,
} from "@workspace/api-client/client";
import { toast } from "@workspace/ui/components/sonner";

type UseCsvExportOptions = Readonly<{
  endpoint: string;
  fileName: string;
}>;

/**
 * Streams an authenticated CSV report from a backend export endpoint and triggers a browser file download.
 * @param options - Export endpoint path and download filename.
 * @param options.endpoint - Backend CSV export endpoint path.
 * @param options.fileName - Suggested filename for the downloaded CSV file.
 * @returns The `exportCsv` trigger function and `isExporting` loading flag.
 */
export function useCsvExport({ endpoint, fileName }: UseCsvExportOptions) {
  const [isExporting, setIsExporting] = useState(false);

  const exportCsv = useCallback(
    async (searchParams?: URLSearchParams) => {
      if (isExporting) {
        return;
      }

      setIsExporting(true);
      try {
        const response = await apiClient.getKyInstance().get(endpoint, {
          searchParams:
            searchParams && searchParams.size > 0 ? searchParams : undefined,
          headers: {
            Accept: "text/csv, application/problem+json",
          },
          retry: 0,
        });
        const blob = await response.blob();
        const url = URL.createObjectURL(blob);

        try {
          const anchor = document.createElement("a");
          anchor.href = url;
          anchor.download = fileName;
          anchor.click();
        } finally {
          window.setTimeout(() => URL.revokeObjectURL(url), 1_000);
        }
      } catch (error) {
        const message = await getProblemDetailsMessage(
          error,
          `Failed to export ${fileName}`,
        );
        toast.error(message);
      } finally {
        setIsExporting(false);
      }
    },
    [endpoint, fileName, isExporting],
  );

  return { exportCsv, isExporting } as const;
}
