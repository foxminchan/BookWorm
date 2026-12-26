import type { useRouter } from "next/navigation";

import * as v from "valibot";

export const searchFormSchema = v.object({
  search: v.string(),
});

export type SearchFormValues = v.InferOutput<typeof searchFormSchema>;

export function shouldUseHardNavigate(hardNavigate?: boolean): boolean {
  if (hardNavigate !== undefined) {
    return hardNavigate;
  }

  const currentApp = process.env.NEXT_PUBLIC_MFE_CURRENT_APPLICATION;
  return Boolean(currentApp && currentApp !== "storefront");
}

export function navigateToUrl(
  targetUrl: string,
  router: ReturnType<typeof useRouter>,
  hardNavigate?: boolean,
): void {
  if (shouldUseHardNavigate(hardNavigate) && globalThis.window !== undefined) {
    globalThis.location.assign(targetUrl);
    return;
  }

  router.push(targetUrl);
}
