import Link from "next/link";

import { ArrowRight } from "lucide-react";

type PublisherCardProps = {
  id: string;
  name: string;
};

export default function PublisherCard({
  id,
  name,
}: Readonly<PublisherCardProps>) {
  return (
    <Link
      href={`/shop?publisher=${id}`}
      prefetch={true}
      className="group relative flex aspect-square flex-col justify-between overflow-hidden rounded-lg border border-border/40 bg-linear-to-br from-secondary/10 to-secondary/5 p-8 transition-all duration-500 hover:border-primary/40 hover:shadow-lg"
    >
      <div className="absolute inset-0 bg-linear-to-br from-primary/5 to-transparent opacity-0 transition-opacity duration-500 group-hover:opacity-100" />

      <div className="relative z-10">
        <div className="mb-4 inline-block rounded-full border border-primary/20 bg-primary/10 px-3 py-1">
          <span className="font-mono text-xs tracking-widest text-primary uppercase">
            Publisher
          </span>
        </div>
      </div>

      <div className="relative z-10 space-y-4">
        <h2 className="font-serif text-2xl font-medium transition-transform duration-500 group-hover:translate-x-1 md:text-3xl">
          {name}
        </h2>

        <div className="inline-flex items-center gap-2 text-sm text-muted-foreground transition-colors group-hover:text-primary">
          <span>Explore</span>
          <ArrowRight className="size-4 transition-transform duration-500 group-hover:translate-x-2" />
        </div>
      </div>
    </Link>
  );
}
