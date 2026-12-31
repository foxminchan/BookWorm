"use client";

import { useRouter } from "next/navigation";

import { Field as FormischField, Form, reset, useForm } from "@formisch/react";
import { Search } from "lucide-react";

import { Field } from "@workspace/ui/components/field";
import { Input } from "@workspace/ui/components/input";
import { Label } from "@workspace/ui/components/label";

import type { HeaderSearchProps } from "./header-search";
import {
  navigateToUrl,
  searchFormSchema,
  type SearchFormValues,
} from "./header-search-utils";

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
