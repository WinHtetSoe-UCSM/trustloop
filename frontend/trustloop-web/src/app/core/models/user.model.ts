export interface User {
  id: string;
  name: string;
  email: string;
  profileImage?: string | null;
  bio?: string | null;
  location?: string | null;
  createdAt?: string;
  isVerified?: boolean;
  trustScore?: number;
  isSuspended?: boolean;
  roles?: string[];
}
