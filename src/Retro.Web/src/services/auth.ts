import { api } from './api';
import type { AuthConfig, AuthResponse } from '../models/identity';
import { startSession } from './session';

export function getAuthConfig(): Promise<AuthConfig> {
  return api<AuthConfig>('/auth/config');
}

export async function signInWithGoogle(idToken: string): Promise<AuthResponse> {
  const result = await api<AuthResponse>('/auth/google', {
    method: 'POST',
    body: JSON.stringify({ idToken }),
  });
  startSession({ token: result.token, user: result.user, expiresAt: result.expiresAt });
  return result;
}

export async function devSignIn(email: string, displayName: string): Promise<AuthResponse> {
  const result = await api<AuthResponse>('/auth/dev', {
    method: 'POST',
    body: JSON.stringify({ email, displayName }),
  });
  startSession({ token: result.token, user: result.user, expiresAt: result.expiresAt });
  return result;
}

export const closeAccount = () => api<boolean>('/me/close', { method: 'POST' });
