export interface Category {
  id: string;
  name: string;
  slug: string;
  icon?: string | null;
  productCount: number;
}

export interface CategorySummary {
  id: string;
  name: string;
  slug: string;
  icon?: string | null;
}
