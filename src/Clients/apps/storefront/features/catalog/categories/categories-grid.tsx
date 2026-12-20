"use client";

import { CategoryCardSkeleton } from "@/components/loading-skeleton";

import CategoryCard from "./category-card";

type Category = {
  id: string;
  name: string | null;
};

type CategoriesGridProps = {
  categories: Category[];
  isLoading: boolean;
};

export default function CategoriesGrid({
  categories,
  isLoading,
}: Readonly<CategoriesGridProps>) {
  if (isLoading) {
    return (
      <div className="grid grid-cols-1 gap-px border border-border/40 bg-border/40 md:grid-cols-2">
        {Array.from({ length: 8 }, () => crypto.randomUUID()).map((id) => (
          <CategoryCardSkeleton key={id} />
        ))}
      </div>
    );
  }

  return (
    <div className="grid grid-cols-1 gap-px border border-border/40 bg-border/40 md:grid-cols-2">
      {categories.map((category) => (
        <CategoryCard
          key={category.id}
          id={category.id}
          name={category.name || "Unknown Category"}
        />
      ))}
    </div>
  );
}
