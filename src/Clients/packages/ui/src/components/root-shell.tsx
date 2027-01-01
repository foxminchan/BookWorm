import type React from "react";

type RootShellProps = Readonly<{
  children: React.ReactNode;
  fontClassName?: string;
  lang?: string;
}>;

/**
 * Shared HTML document shell for Next.js root layouts.
 * @param props - Shell props.
 * @param props.children - Application root content rendered inside `<body>`.
 * @param props.fontClassName - Optional font variable class applied to `<html>`.
 * @param props.lang - BCP 47 document language attribute (defaults to `"en"`).
 * @returns The `<html>` and `<body>` wrapper elements.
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
