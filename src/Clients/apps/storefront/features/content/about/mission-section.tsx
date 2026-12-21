import Image from "next/image";
import Link from "next/link";

import { Button } from "@workspace/ui/components/button";

export default function MissionSection() {
  return (
    <section className="bg-secondary py-24">
      <div className="container mx-auto px-4">
        <div className="grid grid-cols-1 items-center gap-16 lg:grid-cols-2">
          <div className="space-y-8">
            <div>
              <h2 className="mb-6 font-serif text-4xl leading-tight font-medium md:text-5xl">
                Curated for Readers, by Readers
              </h2>
              <p className="mb-4 text-lg leading-relaxed text-muted-foreground">
                BookWorm started with a clear goal: build a bookshop where
                readers can browse a curated collection of titles across every
                genre. We handpick every book on our shelves.
              </p>
              <p className="text-lg leading-relaxed text-muted-foreground">
                From debut authors to literary classics, and from practical
                guides to fiction, we celebrate the diverse world of books and
                how reading changes lives.
              </p>
            </div>
            <Button
              render={<Link href="/shop">Explore Our Collection</Link>}
              nativeButton={false}
              size="lg"
              className="w-fit rounded-full px-8"
            />
          </div>
          <div className="aspect-square overflow-hidden rounded-2xl shadow-lg">
            <Image
              src="/cozy-library-reader.png"
              alt="Reader enjoying a book"
              width={600}
              height={600}
              className="h-full w-full object-cover"
            />
          </div>
        </div>
      </div>
    </section>
  );
}
