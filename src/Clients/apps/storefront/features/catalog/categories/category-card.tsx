"use client";

import Link from "next/link";

import { ArrowRight } from "lucide-react";

type CategoryCardProps = {
  id: string;
  name: string;
};

export default function CategoryCard({
  id,
  name,
}: Readonly<CategoryCardProps>) {
  return (
    <Link
      href={`/shop?category=${id}`}
      prefetch={true}
      className="group relative flex items-center justify-between bg-background p-8 transition-all duration-300 hover:bg-secondary/20 md:p-12"
    >
      <div className="flex flex-col gap-1">
        <span className="font-mono text-xs tracking-widest text-muted-foreground uppercase">
          Genre
        </span>
        <h2 className="font-serif text-3xl font-medium transition-transform duration-500 group-hover:translate-x-2 md:text-4xl">
          {name}
        </h2>
      </div>

      <div className="relative flex size-12 items-center justify-center rounded-full border border-border transition-all duration-500 group-hover:border-primary group-hover:bg-primary">
        <ArrowRight className="size-5 transition-all group-hover:translate-x-1 group-hover:text-primary-foreground" />
      </div>
    </Link>
  );
}
