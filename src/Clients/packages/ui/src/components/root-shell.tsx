import type React from "react";

type RootShellProps = Readonly<{
  children: React.ReactNode;
  fontClassName?: string;
  lang?: string;
}>;

/**
 * Shared HTML document shell for Next.js root layouts.
 */
export function RootShell({
  children,
  fontClassName,
  lang = "en",
}: RootShellProps) {
  return (
    <html lang={lang} className={fontClassName} suppressHydrationWarning>
      <body className="font-sans antialiased">{children}</body>
    </html>
  );
}
