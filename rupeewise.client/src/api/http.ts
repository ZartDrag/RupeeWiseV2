import axios from "axios";

const stateChanging = new Set(["post", "put", "patch", "delete"]);

let accessDenied = false;
const deniedListeners = new Set<() => void>();

export function isAccessDenied() {
  return accessDenied;
}

export function clearAccessDenied() {
  accessDenied = false;
}

export function subscribeAccessDenied(listener: () => void) {
  deniedListeners.add(listener);
  return () => {
    deniedListeners.delete(listener);
  };
}

function markAccessDenied() {
  accessDenied = true;
  deniedListeners.forEach((listener) => listener());
}

export function loginRedirect() {
  const returnUrl = window.location.pathname + window.location.search;
  window.location.assign("/bff/login?returnUrl=" + encodeURIComponent(returnUrl));
}

export const http = axios.create({
  withCredentials: true,
});

http.interceptors.request.use((config) => {
  const method = (config.method ?? "get").toLowerCase();
  if (stateChanging.has(method)) {
    config.headers.set("X-CSRF", "1");
  }
  return config;
});

http.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (axios.isAxiosError(error)) {
      if (error.response?.status === 401) {
        loginRedirect();
      } else if (error.response?.status === 403) {
        markAccessDenied();
      }
    }
    return Promise.reject(error);
  },
);

export function errorMessage(error: unknown) {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as { error?: string; title?: string } | undefined;
    if (typeof data?.error === "string" && data.error.length > 0) {
      return data.error;
    }
    if (typeof data?.title === "string" && data.title.length > 0) {
      return data.title;
    }
    if (error.response?.status === 409) {
      return "The balance was updated by another request.";
    }
  }
  return "Something went wrong";
}
