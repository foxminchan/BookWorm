"use client";

import { Link } from "@vercel/microfrontends/next/client";
import { User } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

import { useSession } from "../../auth-client";
import {
  STOREFRONT_ACCOUNT_AUTH_NAV,
  STOREFRONT_ACCOUNT_GUEST_NAV,
} from "../../config/nav-config";
import { useDelayedToggle } from "../../hooks/useDelayedToggle";
import { useLogout } from "../../hooks/useLogout";

type HeaderAccountMenuProps = {
  readonly isAccountActive: boolean;
};

export function HeaderAccountMenu({ isAccountActive }: HeaderAccountMenuProps) {
  const { data: session } = useSession();
  const { logout } = useLogout();
  const { isOpen, close, toggle, handleMouseEnter, handleMouseLeave } =
    useDelayedToggle({ closeDelay: 200 });

  const handleLogout = async () => {
    close();
    await logout();
  };

  return (
    <nav
      className="relative"
      aria-label="Account"
      onMouseEnter={handleMouseEnter}
      onMouseLeave={handleMouseLeave}
    >
      <Button
        type="button"
        variant="ghost"
        size="icon"
        className={`size-9 rounded-full ${
          isAccountActive ? "bg-secondary" : ""
        }`}
        onClick={toggle}
        onKeyDown={(e) => {
          if (e.key === "Escape" && isOpen) {
            close();
          }
        }}
        aria-label="Account menu"
        aria-expanded={isOpen}
        aria-haspopup="true"
      >
        <User className="size-4 md:size-5" />
        <span className="sr-only">Account</span>
      </Button>

      {isOpen && (
        <div
          className="absolute right-0 mt-2 w-40 animate-in rounded-lg border border-foreground/10 bg-background py-2 text-sm shadow-lg duration-200 fade-in slide-in-from-top-2 md:w-48"
          role="menu"
          aria-label="Account menu"
        >
          {session?.user ? (
            <>
              {STOREFRONT_ACCOUNT_AUTH_NAV.map((item) => (
                <Link
                  key={item.href}
                  href={item.href}
                  className="block px-4 py-2 transition-colors hover:bg-secondary"
                  role="menuitem"
                >
                  {item.label}
                </Link>
              ))}
              <Button
                variant="ghost"
                onClick={handleLogout}
                className="h-auto w-full justify-start px-4 py-2 font-normal text-primary"
                role="menuitem"
              >
                Logout
              </Button>
            </>
          ) : (
            STOREFRONT_ACCOUNT_GUEST_NAV.map((item) => (
              <Link
                key={item.href}
                href={item.href}
                className="block px-4 py-2 transition-colors hover:bg-secondary"
                role="menuitem"
              >
                {item.label}
              </Link>
            ))
          )}
        </div>
      )}
    </nav>
  );
}
