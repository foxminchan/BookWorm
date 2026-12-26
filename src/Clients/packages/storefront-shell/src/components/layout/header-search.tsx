"use client";

import { useEffect, useState } from "react";

import { useRouter } from "next/navigation";

import { Field as FormischField, Form, reset, useForm } from "@formisch/react";
import { ArrowRight, BookOpen, Compass, Search } from "lucide-react";
import * as v from "valibot";

import useBooks from "@workspace/api-hooks/catalog/books/useBooks";
import { Button } from "@workspace/ui/components/button";
import {
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
} from "@workspace/ui/components/command";
import { Field } from "@workspace/ui/components/field";
import { Input } from "@workspace/ui/components/input";
import { Label } from "@workspace/ui/components/label";
import { useDebounceCallback } from "@workspace/ui/hooks/useDebounceCallback";
import { formatPrice } from "@workspace/utils/format";

import { STOREFRONT_HEADER_NAV } from "../../config/nav-config";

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

function navigateToUrl(
  targetUrl: string,
  router: ReturnType<typeof useRouter>,
  hardNavigate?: boolean,
): void {
  if (shouldUseHardNavigate(hardNavigate) && globalThis.window !== undefined) {
    globalThis.location.assign(targetUrl);
    return;
  }

  router.push(targetUrl);
}

export function HeaderSearch({ hardNavigate }: Readonly<HeaderSearchProps>) {
  const router = useRouter();
  const [isOpen, setIsOpen] = useState(false);
  const [inputValue, setInputValue] = useState("");
  const [debouncedQuery, setDebouncedQuery] = useState("");

  const updateDebouncedQuery = useDebounceCallback(
    (value: string) => {
      setDebouncedQuery(value.trim());
    },
    250,
    { leading: false, trailing: true },
  );

  const trimmedQuery = debouncedQuery.trim();
  const { data: booksData, isLoading } = useBooks(
    {
      search: trimmedQuery || undefined,
      pageIndex: 1,
      pageSize: 5,
    },
    { enabled: isOpen && trimmedQuery.length >= 2 },
  );

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setIsOpen((prev) => !prev);
      }
    };
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, []);

  const handleOpenChange = (open: boolean) => {
    setIsOpen(open);
    if (!open) {
      setInputValue("");
      setDebouncedQuery("");
    }
  };

  const navigateAndClose = (targetUrl: string) => {
    handleOpenChange(false);
    navigateToUrl(targetUrl, router, hardNavigate);
  };

  const books = booksData?.items ?? [];

  return (
    <>
      <Button
        type="button"
        variant="ghost"
        size="sm"
        className="h-9 gap-2 rounded-full px-2.5 text-foreground/70 hover:text-foreground md:border md:px-3"
        onClick={() => setIsOpen(true)}
        aria-label="Search books"
        aria-expanded={isOpen}
        aria-haspopup="dialog"
      >
        <Search className="size-4" aria-hidden="true" />
        <span className="hidden text-xs md:inline">Search books...</span>
        <kbd className="pointer-events-none hidden h-5 items-center rounded border bg-muted px-1.5 font-mono text-[10px] font-medium text-muted-foreground select-none lg:inline-flex">
          ⌘K
        </kbd>
      </Button>

      <CommandDialog
        open={isOpen}
        onOpenChange={handleOpenChange}
        title="Search BookWorm"
        description="Search for books or jump to a section."
      >
        <CommandInput
          data-testid="header-search-input"
          placeholder="Search books by title, author, or keyword..."
          value={inputValue}
          onValueChange={(value) => {
            setInputValue(value);
            updateDebouncedQuery(value);
          }}
        />
        <CommandList>
          <CommandEmpty>
            {isLoading ? "Searching books..." : "No matching books found."}
          </CommandEmpty>

          {inputValue.trim().length > 0 && (
            <CommandGroup heading="Shop Search">
              <CommandItem
                value={`search-all-${inputValue}`}
                onSelect={() =>
                  navigateAndClose(
                    `/shop?search=${encodeURIComponent(inputValue.trim())}`,
                  )
                }
              >
                <ArrowRight aria-hidden="true" />
                <span>
                  Search all books for &ldquo;{inputValue.trim()}&rdquo;
                </span>
              </CommandItem>
            </CommandGroup>
          )}

          {trimmedQuery.length >= 2 && books.length > 0 && (
            <CommandGroup heading="Books">
              {books.map((book) => (
                <CommandItem
                  key={book.id}
                  value={`${book.name ?? ""} ${book.id}`}
                  onSelect={() => navigateAndClose(`/shop/${book.id}`)}
                >
                  <BookOpen aria-hidden="true" />
                  <span className="flex-1 truncate">{book.name}</span>
                  {typeof book.price === "number" && (
                    <span className="text-xs text-muted-foreground tabular-nums">
                      {formatPrice(book.priceSale ?? book.price)}
                    </span>
                  )}
                </CommandItem>
              ))}
            </CommandGroup>
          )}

          <CommandSeparator />
          <CommandGroup heading="Explore">
            {STOREFRONT_HEADER_NAV.map((link) => (
              <CommandItem
                key={link.href}
                value={link.label}
                onSelect={() => navigateAndClose(link.href)}
              >
                <Compass aria-hidden="true" />
                <span>{link.label}</span>
              </CommandItem>
            ))}
          </CommandGroup>
        </CommandList>
      </CommandDialog>
    </>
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
      navigateToUrl(
        `/shop?search=${encodeURIComponent(data.search.trim())}`,
        router,
        hardNavigate,
      );
      reset(form);
    }
  };

  return (
    <Form
      of={form}
      onSubmit={handleSearch}
      className="relative flex w-full items-center rounded-full p-2 transition-colors focus-within:ring-2 focus-within:ring-ring focus-within:ring-offset-2 hover:bg-secondary"
      role="search"
      aria-label="Search books"
    >
      <Label htmlFor="mobile-search-input" className="sr-only">
        Search books
      </Label>
      <Search className="pointer-events-none size-4 shrink-0 text-foreground/60" />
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
