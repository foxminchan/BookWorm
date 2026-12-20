import Link from "next/link";

import { Button } from "@workspace/ui/components/button";

export default function NotFound() {
  return (
    <div className="flex min-h-dvh items-center justify-center bg-background px-4">
      <div className="space-y-6 text-center">
        <div className="space-y-2">
          <h1 className="text-6xl font-bold text-foreground tabular-nums">
            404
          </h1>
          <h2 className="text-2xl font-semibold text-balance text-foreground/80">
            Page Not Found
          </h2>
          <p className="max-w-md text-pretty text-foreground/60">
            The page you&apos;re looking for doesn&apos;t exist or has been
            moved. Let&apos;s get you back on track.
          </p>
        </div>

        <div className="flex justify-center gap-3">
          <Button
            render={<Link href="/">Go to Dashboard</Link>}
            nativeButton={false}
          />
          <Button
            render={<Link href="/books">Browse Books</Link>}
            nativeButton={false}
            variant="outline"
          />
        </div>
      </div>
    </div>
  );
}
