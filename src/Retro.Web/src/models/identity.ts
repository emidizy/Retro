export interface UserProfile {
  email: string;
  displayName: string;
  profileImageUrl?: string | null;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: UserProfile;
}

export interface AuthConfig {
  googleClientId?: string | null;
  devLoginEnabled: boolean;
  supportEmail?: string | null;
  accountRetentionDays?: number | null;
}
