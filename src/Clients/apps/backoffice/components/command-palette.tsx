"use client";

import { useEffect, useState } from "react";

import { useRouter } from "next/navigation";

import { LogOut, Moon, Plus, Search, Sun } from "lucide-react";
import { useTheme } from "next-themes";

import { Button } from "@workspace/ui/components/button";
import {
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
  CommandShortcut,
} from "@workspace/ui/components/command";

import { BACKOFFICE_NAV_GROUPS } from "@/config/nav-config";
import { useLogout } from "@/hooks/useLogout";

/**
 * Global Cmd+K / Ctrl+K command palette for Backoffice navigation and quick actions.
 * @returns The command palette dialog element.
 */
export function CommandPalette() {
  const [open, setOpen] = useState(false);
  const router = useRouter();
  const { theme, setTheme } = useTheme();
  const { logout } = useLogout();

  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") {
        e.preventDefault();
        setOpen((prev) => !prev);
      }
    };

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, []);

  const runCommand = (action: () => void) => {
    setOpen(false);
    action();
  };

  return (
    <>
      <Button
        type="button"
        variant="outline"
        size="sm"
        onClick={() => setOpen(true)}
        className="hidden h-9 w-56 justify-between px-3 text-sm text-muted-foreground sm:inline-flex"
        aria-label="Open command palette"
      >
        <span className="inline-flex items-center gap-2">
          <Search className="h-4 w-4" aria-hidden="true" />
          <span>Quick jump...</span>
        </span>
        <kbd className="pointer-events-none inline-flex h-5 items-center gap-0.5 rounded border bg-muted px-1.5 font-mono text-[10px] font-medium text-muted-foreground select-none">
          ⌘K
        </kbd>
      </Button>

      <CommandDialog
        open={open}
        onOpenChange={setOpen}
        title="Backoffice Command Palette"
        description="Jump to a page or run a quick action."
      >
        <CommandInput placeholder="Type a command or search..." />
        <CommandList>
          <CommandEmpty>No matching commands found.</CommandEmpty>
          {BACKOFFICE_NAV_GROUPS.map((group) => (
            <CommandGroup
              key={group.title ?? "Overview"}
              heading={group.title ?? "General"}
            >
              {group.items.map((item) => (
                <CommandItem
                  key={item.href}
                  value={`${group.title ?? ""} ${item.label}`}
                  onSelect={() => runCommand(() => router.push(item.href))}
                >
                  <item.icon aria-hidden="true" />
                  <span>{item.label}</span>
                </CommandItem>
              ))}
            </CommandGroup>
          ))}
          <CommandSeparator />
          <CommandGroup heading="Actions">
            <CommandItem
              value="Add New Book"
              onSelect={() => runCommand(() => router.push("/books/new"))}
            >
              <Plus aria-hidden="true" />
              <span>Add New Book</span>
              <CommandShortcut>Create</CommandShortcut>
            </CommandItem>
            <CommandItem
              value="Toggle Theme"
              onSelect={() =>
                runCommand(() => setTheme(theme === "dark" ? "light" : "dark"))
              }
            >
              {theme === "dark" ? (
                <Sun aria-hidden="true" />
              ) : (
                <Moon aria-hidden="true" />
              )}
              <span>Switch to {theme === "dark" ? "light" : "dark"} mode</span>
            </CommandItem>
            <CommandItem
              value="Log out"
              onSelect={() => runCommand(() => logout())}
            >
              <LogOut aria-hidden="true" />
              <span>Log out</span>
            </CommandItem>
          </CommandGroup>
        </CommandList>
      </CommandDialog>
    </>
  );
}
