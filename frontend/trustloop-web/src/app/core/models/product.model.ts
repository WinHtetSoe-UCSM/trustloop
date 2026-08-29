import { CategorySummary } from './category.model';

/** Matches C# ProductCondition */
export enum ProductCondition {
  New = 0,
  LikeNew = 1,
  Good = 2,
  Fair = 3,
  Poor = 4,
}

/** Matches C# ProductStatus */
export enum ProductStatus {
  Active = 0,
  Reserved = 1,
  Sold = 2,
  Hidden = 3,
}

export interface SellerSummary {
  id: string;
  name: string;
  profileImage?: string | null;
  trustScore: number;
  isVerified: boolean;
}

export interface ProductImage {
  id: string;
  imageUrl: string;
  isPrimary: boolean;
  displayOrder: number;
}

export interface ProductListItem {
  id: string;
  title: string;
  price: number;
  primaryImage?: string | null;
  condition: ProductCondition;
  status: ProductStatus;
  location?: string | null;
  categoryName: string;
  sellerName: string;
  trustScore: number;
  createdAt: string;
  isFavorite: boolean;
}

export interface ProductDetail {
  id: string;
  title: string;
  description: string;
  price: number;
  condition: ProductCondition;
  brand?: string | null;
  model?: string | null;
  location?: string | null;
  status: ProductStatus;
  viewCount: number;
  trustScore: number;
  createdAt: string;
  updatedAt: string;
  seller: SellerSummary;
  category: CategorySummary;
  images: ProductImage[];
  isFavorite: boolean;
  isOwner: boolean;
}

export interface CreateProductRequest {
  categoryId: string;
  title: string;
  description: string;
  price: number;
  condition: ProductCondition;
  brand?: string | null;
  model?: string | null;
  location: string;
}

export interface UpdateProductRequest {
  categoryId: string;
  title: string;
  description: string;
  price: number;
  condition: ProductCondition;
  brand?: string | null;
  model?: string | null;
  location: string;
  status?: ProductStatus | null;
  primaryImageId?: string | null;
}

export type ProductSort = 'newest' | 'price_asc' | 'price_desc' | 'most_viewed' | 'relevance';

export interface ProductQueryParams {
  search?: string;
  categoryId?: string;
  location?: string;
  minPrice?: number;
  maxPrice?: number;
  condition?: ProductCondition;
  sort?: ProductSort | string;
  page?: number;
  pageSize?: number;
  sellerId?: string;
  includeInactive?: boolean;
}

export const PRODUCT_CONDITION_LABELS: Record<ProductCondition, string> = {
  [ProductCondition.New]: 'New',
  [ProductCondition.LikeNew]: 'Like New',
  [ProductCondition.Good]: 'Good',
  [ProductCondition.Fair]: 'Fair',
  [ProductCondition.Poor]: 'Poor',
};

export const PRODUCT_STATUS_LABELS: Record<ProductStatus, string> = {
  [ProductStatus.Active]: 'Active',
  [ProductStatus.Reserved]: 'Reserved',
  [ProductStatus.Sold]: 'Sold',
  [ProductStatus.Hidden]: 'Hidden',
};

export const MYANMAR_LOCATIONS = [
  'Yangon',
  'Mandalay',
  'Naypyidaw',
  'Mawlamyine',
  'Taunggyi',
  'Bago',
] as const;
