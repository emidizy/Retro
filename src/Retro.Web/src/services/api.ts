import { expireSession, getToken } from './session';

export interface ApiResult<T> {
  isSuccess: boolean;
  message?: string | null;
  data?: T | null;
  error?: number;
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly result: ApiResult<unknown>,
  ) {
    super(result.message ?? `The request failed with status ${status}.`);
    this.name = 'ApiError';
  }
}

export function apiBase(): string {
  return window.location.port === '3333' ? 'http://localhost:5152' : '';
}

export async function api<T>(path: string, init: RequestInit = {}, tokenOverride?: string): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body !== undefined && !(init.body instanceof FormData) && !headers.has('content-type')) {
    headers.set('content-type', 'application/json');
  }

  const token = tokenOverride ?? getToken();
  if (token) {
    headers.set('authorization', `Bearer ${token}`);
  }

  const response = await fetch(`${apiBase()}/api${path}`, { ...init, headers });

  if (response.status === 401) {
    handleUnauthorized(token);
  }

  const result = await readResult<T>(response);
  if (!response.ok || !result.isSuccess) {
    throw new ApiError(response.status, result);
  }

  return result.data as T;
}

export async function apiText(path: string, tokenOverride?: string): Promise<string> {
  const headers = new Headers();
  const token = tokenOverride ?? getToken();
  if (token) {
    headers.set('authorization', `Bearer ${token}`);
  }

  const response = await fetch(`${apiBase()}/api${path}`, { headers });
  if (response.status === 401) {
    handleUnauthorized(token);
  }

  if (!response.ok) {
    const result = await readResult<unknown>(response);
    throw new ApiError(response.status, result);
  }

  return response.text();
}

function handleUnauthorized(requestToken: string | null): void {
  const currentToken = getToken();
  if (requestToken && currentToken && requestToken === currentToken) {
    expireSession();
  }
}

async function readResult<T>(response: Response): Promise<ApiResult<T>> {
  try {
    return (await response.json()) as ApiResult<T>;
  } catch {
    return { isSuccess: false, message: `The request failed with status ${response.status}.` };
  }
}
