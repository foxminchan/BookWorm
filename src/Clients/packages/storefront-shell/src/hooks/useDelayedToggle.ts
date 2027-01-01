import { useCallback, useEffect, useRef, useState } from "react";

type UseDelayedToggleOptions = {
  /** Delay in ms before closing on mouse leave. Defaults to 150. */
  readonly closeDelay?: number;
};

type UseDelayedToggleReturn = {
  readonly isOpen: boolean;
  readonly open: () => void;
  readonly close: () => void;
  readonly toggle: () => void;
  readonly handleMouseEnter: () => void;
  readonly handleMouseLeave: () => void;
};

/**
 * Manages a boolean toggle with a delayed close on mouse leave, suited for
 * hover-based dropdowns that need a grace period before closing.
 * @param options - Optional toggle configuration.
 * @param options.closeDelay - Delay in ms before closing after mouse leave (defaults to `150`).
 * @returns Toggle state (`isOpen`) and handlers (`open`, `close`, `toggle`, `handleMouseEnter`, `handleMouseLeave`).
 */
export function useDelayedToggle({
  closeDelay = 150,
}: UseDelayedToggleOptions = {}): UseDelayedToggleReturn {
  const [isOpen, setIsOpen] = useState(false);
  const timeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const clearPendingClose = useCallback(() => {
    if (timeoutRef.current) {
      clearTimeout(timeoutRef.current);
      timeoutRef.current = null;
    }
  }, []);

  const open = useCallback(() => {
    clearPendingClose();
    setIsOpen(true);
  }, [clearPendingClose]);

  const close = useCallback(() => {
    clearPendingClose();
    setIsOpen(false);
  }, [clearPendingClose]);

  const toggle = useCallback(() => {
    setIsOpen((prev) => !prev);
  }, []);

  const handleMouseEnter = useCallback(() => {
    clearPendingClose();
    setIsOpen(true);
  }, [clearPendingClose]);

  const handleMouseLeave = useCallback(() => {
    timeoutRef.current = setTimeout(() => {
      setIsOpen(false);
    }, closeDelay);
  }, [closeDelay]);

  useEffect(() => {
    return clearPendingClose;
  }, [clearPendingClose]);

  return { isOpen, open, close, toggle, handleMouseEnter, handleMouseLeave };
}
