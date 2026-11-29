import type { Metadata } from "next";

import { createMetadata } from "@workspace/seo/metadata";

import { AuthGuard } from "@/components/auth-guard";
import { APP_CONFIG } from "@/config/app-config";

export const metadata: Metadata = createMetadata({
  title: "Sign In",
  description: "Sign in to the BookWorm administration backoffice.",
  appName: APP_CONFIG.name,
  noIndex: true,
});

export default function LoginPage() {
  return <AuthGuard>{null}</AuthGuard>;
}
