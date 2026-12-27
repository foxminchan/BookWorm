import { beforeEach, describe, expect, it, vi } from "vitest";

import { AUTH } from "@workspace/utils/constants";

import { getAccessToken } from "@/lib/server-auth";

const { getSessionMock, listUserAccountsMock, getAccessTokenMock } = vi.hoisted(
  () => ({
    getSessionMock: vi.fn(),
    listUserAccountsMock: vi.fn(),
    getAccessTokenMock: vi.fn(),
  }),
);

vi.mock("@/lib/auth", () => ({
  auth: {
    api: {
      getSession: getSessionMock,
      listUserAccounts: listUserAccountsMock,
      getAccessToken: getAccessTokenMock,
    },
  },
}));

describe("getAccessToken", () => {
  const headers = new Headers({ cookie: "better-auth.session=abc" });

  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("should return null when there is no session", async () => {
    getSessionMock.mockResolvedValueOnce(null);

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(getSessionMock).toHaveBeenCalledWith({ headers });
    expect(listUserAccountsMock).not.toHaveBeenCalled();
    expect(getAccessTokenMock).not.toHaveBeenCalled();
  });

  it("should return null when the session has no user", async () => {
    getSessionMock.mockResolvedValueOnce({ user: null });

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(listUserAccountsMock).not.toHaveBeenCalled();
    expect(getAccessTokenMock).not.toHaveBeenCalled();
  });

  it("should return null when no matching provider account exists", async () => {
    getSessionMock.mockResolvedValueOnce({ user: { id: "user-1" } });
    listUserAccountsMock.mockResolvedValueOnce([
      { id: "acc-other", providerId: "github" },
    ]);

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(listUserAccountsMock).toHaveBeenCalledWith({ headers });
    expect(getAccessTokenMock).not.toHaveBeenCalled();
  });

  it("should return null when accounts list is nullish", async () => {
    getSessionMock.mockResolvedValueOnce({ user: { id: "user-1" } });
    listUserAccountsMock.mockResolvedValueOnce(null);

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(getAccessTokenMock).not.toHaveBeenCalled();
  });

  it("should return null when token response has no accessToken", async () => {
    getSessionMock.mockResolvedValueOnce({ user: { id: "user-1" } });
    listUserAccountsMock.mockResolvedValueOnce([
      { id: "acc-entra", providerId: AUTH.PROVIDER },
    ]);
    getAccessTokenMock.mockResolvedValueOnce({});

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(getAccessTokenMock).toHaveBeenCalledWith({
      body: { accountId: "acc-entra" },
      headers,
    });
  });

  it("should return the access token for the matching provider account", async () => {
    getSessionMock.mockResolvedValueOnce({ user: { id: "user-1" } });
    listUserAccountsMock.mockResolvedValueOnce([
      { id: "acc-other", providerId: "github" },
      { id: "acc-entra", providerId: AUTH.PROVIDER },
    ]);
    getAccessTokenMock.mockResolvedValueOnce({
      accessToken: "entra-access-token",
    });

    await expect(getAccessToken(headers)).resolves.toBe("entra-access-token");
    expect(getAccessTokenMock).toHaveBeenCalledWith({
      body: { accountId: "acc-entra" },
      headers,
    });
  });

  it("should log the error and return null when auth api throws", async () => {
    const error = new Error("session expired");
    const consoleErrorSpy = vi
      .spyOn(console, "error")
      .mockImplementation(() => {});
    getSessionMock.mockRejectedValueOnce(error);

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(consoleErrorSpy).toHaveBeenCalledWith(
      "Failed to resolve access token for chat:",
      {
        stage: "getSession",
        errorName: "Error",
        errorMessage: "session expired",
      },
    );

    consoleErrorSpy.mockRestore();
  });

  it("should log UnknownError and stringified value when auth api throws a non-Error", async () => {
    const consoleErrorSpy = vi
      .spyOn(console, "error")
      .mockImplementation(() => {});
    getSessionMock.mockRejectedValueOnce("unexpected failure");

    await expect(getAccessToken(headers)).resolves.toBeNull();
    expect(consoleErrorSpy).toHaveBeenCalledWith(
      "Failed to resolve access token for chat:",
      {
        stage: "getSession",
        errorName: "UnknownError",
        errorMessage: "unexpected failure",
      },
    );

    consoleErrorSpy.mockRestore();
  });
});
