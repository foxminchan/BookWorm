"use client";

import { useEffect, useRef } from "react";

import { useRouter } from "next/navigation";

import { Form, Field as FormischField, reset, useForm } from "@formisch/react";
import { Search } from "lucide-react";
import * as v from "valibot";

import { Button } from "@workspace/ui/components/button";
import { Field } from "@workspace/ui/components/field";
import { Input } from "@workspace/ui/components/input";
import { Label } from "@workspace/ui/components/label";

import { useDelayedToggle } from "../hooks/useDelayedToggle";

const searchFormSchema = v.object({
  search: v.string(),
});

type SearchFormValues = v.InferOutput<typeof searchFormSchema>;

export type HeaderSearchProps = {
  /**
   * When true, submits search with a full browser navigation (`location.assign`)
   * instead of `router.push` so searches from child microfrontend zones (e.g. `commerce`)
   * reach the default `storefront` `/shop` route cleanly.
   */
  readonly hardNavigate?: boolean;
};

function shouldUseHardNavigate(hardNavigate?: boolean): boolean {
  if (hardNavigate !== undefined) {
    return hardNavigate;
  }

  const currentApp = process.env.NEXT_PUBLIC_MFE_CURRENT_APPLICATION;
  return Boolean(currentApp && currentApp !== "storefront");
}

function navigateToShopSearch(
  query: string,
  router: ReturnType<typeof useRouter>,
  hardNavigate?: boolean,
): void {
  const targetUrl = `/shop?search=${encodeURIComponent(query)}`;
  if (shouldUseHardNavigate(hardNavigate) && globalThis.window !== undefined) {
    globalThis.location.assign(targetUrl);
    return;
  }

  router.push(targetUrl);
}

export function HeaderSearch({ hardNavigate }: Readonly<HeaderSearchProps>) {
  const router = useRouter();
  const { isOpen, close, toggle, handleMouseEnter, handleMouseLeave } =
    useDelayedToggle({ closeDelay: 150 });
  const containerRef = useRef<HTMLDivElement>(null);
  const searchInputRef = useRef<HTMLInputElement>(null);
  const form = useForm({
    schema: searchFormSchema,
    initialInput: { search: "" },
  });

  useEffect(() => {
    const container = containerRef.current;
    if (!container) {
      return;
    }

    container.addEventListener("mouseenter", handleMouseEnter);
    container.addEventListener("mouseleave", handleMouseLeave);
    return () => {
      container.removeEventListener("mouseenter", handleMouseEnter);
      container.removeEventListener("mouseleave", handleMouseLeave);
    };
  }, [handleMouseEnter, handleMouseLeave]);

  useEffect(() => {
    if (!isOpen) {
      return;
    }

    searchInputRef.current?.focus();

    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        close();
      }
    };
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [isOpen, close]);

  const handleSearch = (data: SearchFormValues) => {
    if (data.search.trim()) {
      navigateToShopSearch(data.search, router, hardNavigate);
      close();
      reset(form);
    }
  };

  return (
    <div ref={containerRef} className="relative" role="search">
      <Button
        type="button"
        variant="ghost"
        size="icon"
        className="size-9 rounded-full"
        onClick={toggle}
        aria-label="Search books"
        aria-expanded={isOpen}
        aria-haspopup="true"
      >
        <Search
          className="text-foreground/60 size-4 md:size-5"
          aria-hidden="true"
        />
      </Button>
      {isOpen && (
        <div className="bg-background border-foreground/10 animate-in fade-in slide-in-from-top-2 absolute top-full right-0 mt-2 w-48 rounded-lg border p-2 shadow-lg duration-200 md:w-64">
          <Form of={form} onSubmit={handleSearch}>
            <FormischField of={form} path={["search"]}>
              {(field) => {
                const { ref: fieldRef, ...fieldProps } = field.props;
                return (
                  <Field>
                    <Label htmlFor="header-search-input" className="sr-only">
                      Search books
                    </Label>
                    <Input
                      {...fieldProps}
                      id="header-search-input"
                      ref={(node) => {
                        fieldRef(node);
                        searchInputRef.current = node;
                      }}
                      value={field.input ?? ""}
                      placeholder="Search books..."
                      aria-label="Search books"
                      className="border-foreground/20 focus:border-primary placeholder:text-foreground/40 border-x-0 border-t-0 border-b bg-transparent px-3 py-2 text-sm"
                    />
                  </Field>
                );
              }}
            </FormischField>
          </Form>
        </div>
      )}
    </div>
  );
}

export function MobileSearch({ hardNavigate }: Readonly<HeaderSearchProps>) {
  const router = useRouter();
  const form = useForm({
    schema: searchFormSchema,
    initialInput: { search: "" },
  });

  const handleSearch = (data: SearchFormValues) => {
    if (data.search.trim()) {
      navigateToShopSearch(data.search, router, hardNavigate);
      reset(form);
    }
  };

  return (
    <Form
      of={form}
      onSubmit={handleSearch}
      className="hover:bg-secondary focus-within:ring-ring relative flex w-full items-center rounded-full p-2 transition-colors focus-within:ring-2 focus-within:ring-offset-2"
      role="search"
      aria-label="Search books"
    >
      <Label htmlFor="mobile-search-input" className="sr-only">
        Search books
      </Label>
      <Search
        className="text-foreground/60 pointer-events-none size-4 shrink-0"
        aria-hidden="true"
      />
      <FormischField of={form} path={["search"]}>
        {(field) => (
          <Field className="flex-1">
            <Input
              {...field.props}
              id="mobile-search-input"
              value={field.input ?? ""}
              placeholder="Search books..."
              className="w-full border-0 bg-transparent py-1 pl-2 text-sm outline-none focus-visible:ring-0"
            />
          </Field>
        )}
      </FormischField>
    </Form>
  );
}
