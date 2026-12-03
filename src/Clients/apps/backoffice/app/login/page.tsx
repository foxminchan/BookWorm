"use client";

import { useEffect } from "react";

import { useRouter } from "next/navigation";

import { AuthGuard } from "@/components/auth-guard";

function AuthenticatedRedirect() {
  const router = useRouter();

  useEffect(() => {
    router.replace("/");
  }, [router]);

  return null;
}

export default function LoginPage() {
  return (
    <AuthGuard>
      <AuthenticatedRedirect />
    </AuthGuard>
  );
}
