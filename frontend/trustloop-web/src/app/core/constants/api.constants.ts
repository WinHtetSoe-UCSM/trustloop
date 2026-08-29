export const API_PATHS = {
  auth: {
    login: '/auth/login',
    register: '/auth/register',
    me: '/auth/me',
  },
  products: {
    list: '/products',
    mine: '/products/mine',
    byId: (id: string) => `/products/${id}`,
    images: (productId: string) => `/products/${productId}/images`,
    image: (productId: string, imageId: string) => `/products/${productId}/images/${imageId}`,
    setPrimary: (productId: string, imageId: string) =>
      `/products/${productId}/images/${imageId}/primary`,
    reviews: (id: string) => `/products/${id}/reviews`,
    offerHistory: (id: string) => `/products/${id}/offers/history`,
  },
  categories: {
    list: '/categories',
    byId: (id: string) => `/categories/${id}`,
  },
  favorites: {
    list: '/favorites',
    byProduct: (productId: string) => `/favorites/${productId}`,
    status: (productId: string) => `/favorites/${productId}/status`,
  },
  offers: {
    list: '/offers',
    mine: '/offers/mine',
    received: '/offers/received',
    byId: (id: string) => `/offers/${id}`,
    accept: (id: string) => `/offers/${id}/accept`,
    reject: (id: string) => `/offers/${id}/reject`,
    counter: (id: string) => `/offers/${id}/counter`,
    cancel: (id: string) => `/offers/${id}/cancel`,
  },
  conversations: {
    list: '/conversations',
    byId: (id: string) => `/conversations/${id}`,
    messages: (id: string) => `/conversations/${id}/messages`,
    read: (id: string) => `/conversations/${id}/read`,
  },
  transactions: {
    mine: '/transactions/mine',
    byId: (id: string) => `/transactions/${id}`,
    confirm: (id: string) => `/transactions/${id}/confirm`,
    complete: (id: string) => `/transactions/${id}/complete`,
    cancel: (id: string) => `/transactions/${id}/cancel`,
  },
  reviews: {
    create: '/reviews',
  },
  notifications: {
    list: '/notifications',
    read: (id: string) => `/notifications/${id}/read`,
    readAll: '/notifications/read-all',
  },
  reports: {
    create: '/reports',
    mine: '/reports/mine',
  },
  users: {
    profile: (id: string) => `/users/${id}/profile`,
    reviews: (id: string) => `/users/${id}/reviews`,
  },
} as const;
