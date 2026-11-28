"use client";

import { useEffect, useState } from "react";

import { ArrowUp } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

export function BackToTop() {
  const [isVisible, setIsVisible] = useState(false);

  useEffect(() => {
    const toggleVisibility = () => {
      setIsVisible(window.scrollY > 300);
    };

    window.addEventListener("scroll", toggleVisibility, { passive: true });
    return () => window.removeEventListener("scroll", toggleVisibility);
  }, []);

  const scrollToTop = () => {
    window.scrollTo({
      top: 0,
      behavior: "smooth",
    });
  };

  if (!isVisible) return null;

  return (
    <Button
      onClick={scrollToTop}
      className="border-primary group fixed right-6 bottom-24 z-40 hidden size-12 items-center justify-center rounded-full border-2 bg-transparent shadow-xl transition-transform duration-200 hover:scale-110 motion-reduce:transition-none md:flex"
      aria-label="Scroll to top of page"
      title="Back to top"
      type="button"
    >
      <ArrowUp
        className="text-primary size-5 transition-colors duration-200 group-hover:text-white motion-reduce:transition-none"
        aria-hidden="true"
      />
      <span className="sr-only">Scroll to top</span>
    </Button>
  );
}
