export interface UserProfile {
  objectId: string;
  tenantId: string;
  name: string | null;
  isAuthenticated: boolean;
}