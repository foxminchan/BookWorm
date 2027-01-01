"use client";

import {
  useMutation,
  type UseMutationOptions,
  type UseMutationResult,
} from "@tanstack/react-query";

/**
 * Executes `useMutation` while composing internal lifecycle callbacks
 * (such as cache invalidation) with any caller-supplied overrides.
 * @param baseOptions - Base mutation options defining the mutation function and internal callbacks.
 * @param overrides - Optional caller overrides whose lifecycle callbacks run after `baseOptions`.
 * @returns The TanStack Query `UseMutationResult`.
 */
export function useMutationFromOptions<
  TData = unknown,
  TError = Error,
  TVariables = void,
  TOnMutateResult = unknown,
>(
  baseOptions: UseMutationOptions<TData, TError, TVariables, TOnMutateResult>,
  overrides?: UseMutationOptions<TData, TError, TVariables, TOnMutateResult>,
): UseMutationResult<TData, TError, TVariables, TOnMutateResult> {
  return useMutation({
    ...baseOptions,
    ...overrides,
    onSuccess:
      baseOptions.onSuccess || overrides?.onSuccess
        ? async (data, variables, onMutateResult, context) => {
            await baseOptions.onSuccess?.(
              data,
              variables,
              onMutateResult,
              context,
            );
            await overrides?.onSuccess?.(
              data,
              variables,
              onMutateResult,
              context,
            );
          }
        : undefined,
    onError:
      baseOptions.onError || overrides?.onError
        ? async (error, variables, onMutateResult, context) => {
            await baseOptions.onError?.(
              error,
              variables,
              onMutateResult,
              context,
            );
            await overrides?.onError?.(
              error,
              variables,
              onMutateResult,
              context,
            );
          }
        : undefined,
    onSettled:
      baseOptions.onSettled || overrides?.onSettled
        ? async (data, error, variables, onMutateResult, context) => {
            await baseOptions.onSettled?.(
              data,
              error,
              variables,
              onMutateResult,
              context,
            );
            await overrides?.onSettled?.(
              data,
              error,
              variables,
              onMutateResult,
              context,
            );
          }
        : undefined,
  });
}
