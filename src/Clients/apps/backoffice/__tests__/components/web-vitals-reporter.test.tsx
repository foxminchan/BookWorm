import { render } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { WebVitalsReporter } from "@/components/web-vitals-reporter";

const mockUseReportWebVitals = vi.hoisted(() => vi.fn());
const mockSendWebVital = vi.hoisted(() => vi.fn());

vi.mock("next/web-vitals", () => ({
  useReportWebVitals: mockUseReportWebVitals,
}));

vi.mock("@workspace/ui/lib/web-vitals", () => ({
  sendWebVital: mockSendWebVital,
}));

describe("WebVitalsReporter", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("renders nothing and forwards reported web vitals to backoffice endpoint", () => {
    const { container } = render(<WebVitalsReporter />);

    expect(container.firstChild).toBeNull();
    expect(mockUseReportWebVitals).toHaveBeenCalledOnce();

    const callback = mockUseReportWebVitals.mock.calls[0]?.[0] as
      | ((metric: { name: string; value: number }) => void)
      | undefined;
    const metric = { name: "LCP", value: 1234 };
    callback?.(metric);

    expect(mockSendWebVital).toHaveBeenCalledWith(
      metric,
      "/backoffice/api/vitals",
    );
  });
});
