/**
 * Renders a `<script type="application/ld+json">` tag with `<` escaped as `\u003c`
 * to prevent script-tag breakout.
 * @param props - Component props.
 * @param props.data - JSON-LD structured data object to serialize.
 * @param props.nonce - Optional CSP nonce applied to the script element.
 * @returns The JSON-LD `<script>` element.
 */
export function JsonLd({
  data,
  nonce,
}: Readonly<{ data: object; nonce?: string }>) {
  const jsonString = JSON.stringify(data).replaceAll("<", String.raw`\u003c`);

  return (
    <script type="application/ld+json" nonce={nonce} suppressHydrationWarning>
      {jsonString}
    </script>
  );
}
